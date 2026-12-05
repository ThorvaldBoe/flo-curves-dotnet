using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Classification assigned to an edge in a graph path.</summary>
public enum GraphPathEdgeKind
{
    Uncategorised,
    Visited,
    Exterior,
    Interior
}

/// <summary>A stable reference to a directed edge in a <see cref="GraphPath{TPoint,TLabel}"/>.</summary>
public readonly record struct GraphEdgeRef(int StartIndex, int EdgeIndex, bool IsReversed = false)
{
    public GraphEdgeRef Reversed() => this with { IsReversed = !IsReversed };
}

/// <summary>
/// A directed graph of cubic Bézier edges. This initial surface mirrors the 0.8.0
/// constructor and traversal APIs; collision, merge, and edge-classification algorithms
/// are added as separate parity work.
/// </summary>
public sealed class GraphPath<TPoint, TLabel> where TPoint : ICoordinate2D<TPoint>
{
    private const double CloseDistance = 0.01d;
    private readonly List<Node> points = new();
    private int nextPathIndex;

    private sealed class Node(TPoint position)
    {
        public TPoint Position { get; set; } = position;
        public List<EdgeData> ForwardEdges { get; } = new();
        public List<int> ConnectedFrom { get; } = new();
    }

    internal sealed class EdgeData(TPoint control1, TPoint control2, int endIndex, TLabel label, int followingEdgeIndex)
    {
        public TPoint Control1 { get; set; } = control1;
        public TPoint Control2 { get; set; } = control2;
        public int EndIndex { get; set; } = endIndex;
        public TLabel Label { get; set; } = label;
        public int FollowingEdgeIndex { get; set; } = followingEdgeIndex;
        public GraphPathEdgeKind Kind { get; set; } = GraphPathEdgeKind.Uncategorised;
    }

    public GraphPath() { }

    /// <summary>Creates a graph path from a 0.8.0 Bézier path, normalizing its winding to clockwise.</summary>
    public static GraphPath<TPoint, TLabel> FromPath<TPath>(TPath path, TLabel label)
        where TPath : IBezierPath<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var source = BezierPath<TPoint>.FromPath(path);
        if (!IsClockwise(source)) source = source.Reversed();

        var graph = new GraphPath<TPoint, TLabel>();
        var startPoint = source.StartPoint;
        graph.points.Add(new Node(startPoint));
        var lastPoint = startPoint;
        var lastIndex = 0;

        foreach (var segment in source.Segments)
        {
            if (segment.EndPoint.IsNearTo(lastPoint, CloseDistance)
                && segment.Control1.IsNearTo(lastPoint, CloseDistance)
                && segment.Control2.IsNearTo(segment.Control1, CloseDistance))
                continue;

            var nextIndex = graph.points.Count;
            graph.points.Add(new Node(segment.EndPoint));
            graph.points[lastIndex].ForwardEdges.Add(new EdgeData(segment.Control1, segment.Control2, nextIndex, label, 0));
            lastIndex = nextIndex;
            lastPoint = segment.EndPoint;
        }

        if (lastIndex > 0)
        {
            if (startPoint.DistanceTo(graph.points[lastIndex].Position) < CloseDistance)
            {
                graph.points.RemoveAt(lastIndex);
                graph.points[lastIndex - 1].ForwardEdges[0].EndIndex = 0;
            }
            else
            {
                var closeVector = graph.points[lastIndex].Position - startPoint;
                graph.points[lastIndex].ForwardEdges.Add(new EdgeData(
                    startPoint + closeVector * 0.33d, startPoint + closeVector * 0.66d, 0, label, 0));
            }
        }
        else
        {
            graph.points.Clear();
        }

        graph.RecalculateReverseConnections();
        return graph;
    }

    /// <summary>Merges paths by appending their graph points and edges without detecting intersections.</summary>
    public GraphPath<TPoint, TLabel> Merge(GraphPath<TPoint, TLabel> mergePath)
    {
        ArgumentNullException.ThrowIfNull(mergePath);
        var result = Clone();
        var offset = result.points.Count;
        foreach (var sourcePoint in mergePath.points)
        {
            var point = new Node(sourcePoint.Position);
            point.ConnectedFrom.AddRange(sourcePoint.ConnectedFrom.Select(index => index + offset));
            foreach (var edge in sourcePoint.ForwardEdges)
                point.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex + offset,
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind });
            result.points.Add(point);
        }
        result.nextPathIndex += mergePath.nextPathIndex;
        return result;
    }

    /// <summary>Merges a sequence of paths without testing for intersections.</summary>
    public static GraphPath<TPoint, TLabel> FromMergedPaths(IEnumerable<(IBezierPath<TPoint> Path, TLabel Label)> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var result = new GraphPath<TPoint, TLabel>();
        foreach (var (path, label) in paths)
            result = result.Merge(FromPath(path, label));
        return result;
    }

    /// <summary>Finds crossings between two graphs and splits the affected edges at each crossing.</summary>
    public GraphPath<TPoint, TLabel> Collide(GraphPath<TPoint, TLabel> collidePath, double accuracy)
        => CollideCore(collidePath, accuracy).Graph;

    /// <summary>Merges two graphs and reports whether their edges crossed.</summary>
    public GraphPathCollisionResult<TPoint, TLabel> CollideOrMerge(GraphPath<TPoint, TLabel> collidePath, double accuracy)
        => CollideCore(collidePath, accuracy);

    /// <summary>Finds and orders intersections between an infinite line and this graph.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions(TPoint rayStart, TPoint rayEnd)
        => GraphPathRayCollisions.Find(this, rayStart, rayEnd);

    private GraphPathCollisionResult<TPoint, TLabel> CollideCore(GraphPath<TPoint, TLabel> collidePath, double accuracy)
    {
        ArgumentNullException.ThrowIfNull(collidePath);
        if (!(accuracy > 0d) || !double.IsFinite(accuracy)) throw new ArgumentOutOfRangeException(nameof(accuracy));

        var firstPointCount = points.Count;
        var merged = Merge(collidePath);
        var collisions = new List<CollisionEvent>();
        var firstEdges = CreateEdgeCandidates(merged.AllEdgeRefs().Where(edge => edge.StartIndex < firstPointCount));
        var secondEdges = CreateEdgeCandidates(collidePath.AllEdgeRefs().Select(edge => edge with { StartIndex = edge.StartIndex + firstPointCount }), merged);

        foreach (var (firstCandidate, secondCandidate) in SweepAgainst(firstEdges, secondEdges))
        {
            var firstRef = firstCandidate.Edge;
            var secondRef = secondCandidate.Edge;
            var firstCurve = firstCandidate.Curve;
            var secondCurve = secondCandidate.Curve;
            var curveHits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(firstCurve, secondCurve, accuracy)
                .OrderBy(hit => hit.FirstT).ThenBy(hit => hit.SecondT).ToList();
            RemoveAndRoundCloseCollisions(curveHits, firstCurve, secondCurve);
            foreach (var (firstT, secondT) in curveHits)
            {
                if (firstT <= 0d && secondT <= 0d) continue;
                var firstEdge = firstRef;
                var secondEdge = secondRef;
                var t1 = firstT;
                var t2 = secondT;
                if (t1 >= 1d) { firstEdge = merged.FollowingEdgeRef(firstEdge); t1 = 0d; }
                if (t2 >= 1d) { secondEdge = merged.FollowingEdgeRef(secondEdge); t2 = 0d; }

                var pointIndex = t1 <= 0d ? firstEdge.StartIndex
                    : t2 <= 0d ? secondEdge.StartIndex
                    : merged.points.Count;
                if (pointIndex == merged.points.Count)
                    merged.points.Add(new Node(firstCurve.PointAtPos(firstT)));
                collisions.Add(new CollisionEvent(firstEdge, secondEdge, t1, t2, pointIndex));
            }
        }

        if (collisions.Count > 0) merged.SplitEdgesAt(collisions);
        merged.CombineOverlappingPoints(accuracy);
        merged.RemoveAllVeryShortEdges();
        return new GraphPathCollisionResult<TPoint, TLabel>(merged, collisions.Count > 0);
    }

    /// <summary>Finds and splits crossings between edges in this graph, then joins nearby graph points.</summary>
    public void SelfCollide(double accuracy)
    {
        if (!(accuracy > 0d) || !double.IsFinite(accuracy)) throw new ArgumentOutOfRangeException(nameof(accuracy));
        var edges = CreateEdgeCandidates(AllEdgeRefs());
        var collisions = new List<CollisionEvent>();

        foreach (var (firstCandidate, secondCandidate) in SweepSelf(edges))
        {
            var firstRef = firstCandidate.Edge;
            var secondRef = secondCandidate.Edge;
            var firstCurve = firstCandidate.Curve;
            var secondCurve = secondCandidate.Curve;
            var hits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(firstCurve, secondCurve, accuracy)
                .OrderBy(hit => hit.FirstT).ThenBy(hit => hit.SecondT).ToList();
            RemoveAndRoundCloseCollisions(hits, firstCurve, secondCurve);
            foreach (var (firstT, secondT) in hits)
            {
                // At the end of either curve the same vertex is represented by its following edge.
                // The adjacent edge pair will report it at t=0, so discard end-point reports here.
                if (firstT >= 1d || secondT >= 1d || (firstT <= 0d && secondT <= 0d)) continue;
                var pointIndex = firstT <= 0d ? firstRef.StartIndex
                    : secondT <= 0d ? secondRef.StartIndex
                    : points.Count;
                if (pointIndex == points.Count) points.Add(new Node(firstCurve.PointAtPos(firstT)));
                collisions.Add(new CollisionEvent(firstRef, secondRef, firstT, secondT, pointIndex));
            }
        }

        foreach (var edgeCandidate in edges)
        {
            var firstCurve = edgeCandidate.Curve;
            if (FloCurves.V0_8_0.Bezier.BezierAlgorithms.FindSelfIntersectionPoint(firstCurve, accuracy) is { } loop
                && !(loop.FirstT <= 0d && loop.SecondT >= 1d) && !(loop.FirstT >= 1d && loop.SecondT <= 0d))
            {
                var pointIndex = points.Count;
                points.Add(new Node(firstCurve.PointAtPos(loop.FirstT)));
                collisions.Add(new CollisionEvent(edgeCandidate.Edge, edgeCandidate.Edge, loop.FirstT, loop.SecondT, pointIndex));
            }
        }

        if (collisions.Count > 0) SplitEdgesAt(collisions);
        CombineOverlappingPoints(accuracy);
        RemoveAllVeryShortEdges();
    }

    /// <summary>Snaps connected nearby endpoints and joins graph nodes closer than the supplied accuracy.</summary>
    public bool CombineOverlappingPoints(double accuracy)
    {
        if (!(accuracy > 0d) || !double.IsFinite(accuracy)) throw new ArgumentOutOfRangeException(nameof(accuracy));
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            foreach (var edge in points[pointIndex].ForwardEdges)
            {
                if (edge.EndIndex != pointIndex && points[pointIndex].Position.IsNearTo(points[edge.EndIndex].Position, accuracy))
                    points[edge.EndIndex].Position = points[pointIndex].Position;
            }
        }

        var roots = Enumerable.Range(0, points.Count).ToArray();
        var positions = points.Select(point => point.Position).ToArray();
        var moved = new bool[points.Count];
        var order = Enumerable.Range(0, points.Count).OrderBy(index => positions[index].X).ToArray();
        var combined = false;
        var maxDistanceSquared = accuracy * accuracy;
        for (var orderIndex = 0; orderIndex < order.Length; orderIndex++)
        {
            var firstOriginal = order[orderIndex];
            for (var nextIndex = orderIndex + 1; nextIndex < order.Length; nextIndex++)
            {
                var secondOriginal = order[nextIndex];
                if (positions[secondOriginal].X - positions[firstOriginal].X >= accuracy) break;
                var firstRoot = roots[firstOriginal];
                var secondRoot = roots[secondOriginal];
                if (firstRoot == secondRoot) continue;
                var firstPos = positions[firstRoot];
                var secondPos = positions[secondRoot];
                if ((moved[firstRoot] || moved[secondRoot]) && !PointIsNear(firstPos, secondPos, maxDistanceSquared)) continue;
                if (!PointIsNear(firstPos, secondPos, maxDistanceSquared)) continue;

                var root = Math.Min(firstRoot, secondRoot);
                var other = Math.Max(firstRoot, secondRoot);
                var average = TPoint.FromComponents([(firstPos.X + secondPos.X) / 2d, (firstPos.Y + secondPos.Y) / 2d]);
                positions[root] = average;
                moved[root] = true;
                for (var index = 0; index < roots.Length; index++)
                    if (roots[index] == other || roots[index] == firstRoot || roots[index] == secondRoot)
                        roots[index] = root;
                combined = true;
            }
        }

        if (!combined) return false;

        var offsets = new int[points.Count];
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            if (roots[pointIndex] == pointIndex) continue;
            var target = roots[pointIndex];
            points[pointIndex].Position = positions[target];
            offsets[pointIndex] = points[target].ForwardEdges.Count;
            points[target].ForwardEdges.AddRange(points[pointIndex].ForwardEdges);
            points[pointIndex].ForwardEdges.Clear();
        }
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            points[pointIndex].Position = positions[roots[pointIndex]];
            foreach (var edge in points[pointIndex].ForwardEdges)
            {
                var oldEnd = edge.EndIndex;
                var newEnd = roots[oldEnd];
                if (newEnd != oldEnd)
                {
                    edge.EndIndex = newEnd;
                    edge.FollowingEdgeIndex += offsets[oldEnd];
                }
            }
        }
        RecalculateReverseConnections();
        return true;
    }

    private static bool PointIsNear(TPoint first, TPoint second, double maxDistanceSquared)
    {
        var offset = first - second;
        return offset.Dot(offset) <= maxDistanceSquared;
    }

    private bool EdgeIsVeryShort(int pointIndex, int edgeIndex)
    {
        var edge = points[pointIndex].ForwardEdges[edgeIndex];
        if (pointIndex != edge.EndIndex) return false;
        var start = points[pointIndex].Position;
        return start.IsNearTo(edge.Control1, 0.01d) && edge.Control1.IsNearTo(edge.Control2, 0.01d)
            && edge.Control2.IsNearTo(points[edge.EndIndex].Position, 0.01d);
    }

    private void RemoveAllVeryShortEdges()
    {
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            var edgeIndex = 0;
            while (edgeIndex < points[pointIndex].ForwardEdges.Count)
            {
                if (!EdgeIsVeryShort(pointIndex, edgeIndex)) { edgeIndex++; continue; }
                var edge = points[pointIndex].ForwardEdges[edgeIndex];
                var previous = points[pointIndex].ConnectedFrom
                    .SelectMany(source => points[source].ForwardEdges.Select((candidate, candidateIndex) => (source, candidate, candidateIndex)))
                    .FirstOrDefault(item => item.candidate.EndIndex == pointIndex && item.candidate.FollowingEdgeIndex == edgeIndex);
                if (previous.candidate is null || (previous.source == pointIndex && previous.candidateIndex == edgeIndex))
                { edgeIndex++; continue; }

                previous.candidate.EndIndex = edge.EndIndex;
                previous.candidate.FollowingEdgeIndex = edge.FollowingEdgeIndex;
                points[pointIndex].ForwardEdges.RemoveAt(edgeIndex);
                foreach (var source in points[pointIndex].ConnectedFrom)
                    foreach (var incoming in points[source].ForwardEdges)
                        if (incoming.EndIndex == pointIndex && incoming.FollowingEdgeIndex > edgeIndex)
                            incoming.FollowingEdgeIndex--;
                RecalculateReverseConnections();
            }
        }
    }

    private readonly record struct CollisionEvent(GraphEdgeRef FirstEdge, GraphEdgeRef SecondEdge, double FirstT, double SecondT, int PointIndex);

    private sealed record EdgeCandidate(GraphEdgeRef Edge, Curve<TPoint> Curve, TPoint Min, TPoint Max, int OriginalOrder);

    private EdgeCandidate[] CreateEdgeCandidates(IEnumerable<GraphEdgeRef> refs, GraphPath<TPoint, TLabel>? source = null)
    {
        var graph = source ?? this;
        return refs.Select((edgeRef, order) =>
        {
            var edge = graph.GetEdge(edgeRef);
            var controls = edge.ControlPoints;
            var min = TPoint.FromSmallestComponents(edge.StartPoint, edge.EndPoint);
            min = TPoint.FromSmallestComponents(min, controls.Control1);
            min = TPoint.FromSmallestComponents(min, controls.Control2);
            var max = TPoint.FromBiggestComponents(edge.StartPoint, edge.EndPoint);
            max = TPoint.FromBiggestComponents(max, controls.Control1);
            max = TPoint.FromBiggestComponents(max, controls.Control2);
            return new EdgeCandidate(edgeRef, edge.ToCurve(), min, max, order);
        }).OrderBy(candidate => candidate.Min.X).ThenBy(candidate => candidate.OriginalOrder).ToArray();
    }

    private static IEnumerable<(EdgeCandidate First, EdgeCandidate Second)> SweepAgainst(
        IReadOnlyList<EdgeCandidate> source, IReadOnlyList<EdgeCandidate> target)
    {
        var active = new List<EdgeCandidate>();
        var nextSource = 0;
        foreach (var targetEdge in target)
        {
            while (active.Count > 0 && active[^1].Max.X < targetEdge.Min.X) active.RemoveAt(active.Count - 1);
            while (nextSource < source.Count && source[nextSource].Min.X <= targetEdge.Max.X)
                InsertByDescendingMaxX(active, source[nextSource++]);

            // Rust stores active items in descending max-X order, pushes matches to
            // a stack, then pops them. Iterating from the end preserves that order.
            for (var index = active.Count - 1; index >= 0; index--)
            {
                var sourceEdge = active[index];
                if (sourceEdge.Min.X <= targetEdge.Max.X && sourceEdge.Min.Y <= targetEdge.Max.Y && sourceEdge.Max.Y >= targetEdge.Min.Y)
                    yield return (sourceEdge, targetEdge);
            }
        }
    }

    private static IEnumerable<(EdgeCandidate First, EdgeCandidate Second)> SweepSelf(IReadOnlyList<EdgeCandidate> edges)
    {
        var active = new List<EdgeCandidate>();
        for (var secondIndex = 0; secondIndex < edges.Count; secondIndex++)
        {
            var second = edges[secondIndex];
            while (active.Count > 0 && active[^1].Max.X < second.Min.X) active.RemoveAt(active.Count - 1);
            for (var index = active.Count - 1; index >= 0; index--)
            {
                var first = active[index];
                if (first.Min.Y <= second.Max.Y && first.Max.Y >= second.Min.Y)
                    yield return (first, second);
            }
            InsertByDescendingMaxX(active, second);
        }
    }

    private static void InsertByDescendingMaxX(List<EdgeCandidate> active, EdgeCandidate candidate)
    {
        var index = 0;
        while (index < active.Count && (active[index].Max.X > candidate.Max.X
            || (active[index].Max.X == candidate.Max.X && active[index].OriginalOrder < candidate.OriginalOrder)))
            index++;
        active.Insert(index, candidate);
    }

    private void SplitEdgesAt(IReadOnlyList<CollisionEvent> collisions)
    {
        var splits = new Dictionary<GraphEdgeRef, List<(double T, int PointIndex)>>();
        foreach (var collision in collisions)
        {
            Add(collision.FirstEdge, collision.FirstT, collision.PointIndex);
            Add(collision.SecondEdge, collision.SecondT, collision.PointIndex);
        }

        foreach (var (edgeRef, edgeSplits) in splits.OrderBy(item => item.Key.StartIndex).ThenBy(item => item.Key.EdgeIndex))
        {
            var edgeData = points[edgeRef.StartIndex].ForwardEdges[edgeRef.EdgeIndex];
            var originalEnd = edgeData.EndIndex;
            var originalFollowing = edgeData.FollowingEdgeIndex;
            var originalLabel = edgeData.Label;
            var originalKind = edgeData.Kind;
            var remaining = Curve<TPoint>.FromPoints(points[edgeRef.StartIndex].Position,
                (edgeData.Control1, edgeData.Control2), points[originalEnd].Position);
            var previousT = 0d;
            var currentPoint = edgeRef.StartIndex;
            (int Point, int Edge)? previousSegment = null;

            foreach (var split in edgeSplits.Where(item => item.T > 0d && item.T < 1d).OrderBy(item => item.T))
            {
                var localT = (split.T - previousT) / (1d - previousT);
                var (left, right) = remaining.Subdivide(localT);
                var controls = left.ControlPoints;
                var newEdge = new EdgeData(controls.Control1, controls.Control2, split.PointIndex,
                    originalLabel, 0) { Kind = originalKind };
                int newEdgeIndex;
                if (previousSegment is null)
                {
                    edgeData.Control1 = controls.Control1;
                    edgeData.Control2 = controls.Control2;
                    edgeData.EndIndex = split.PointIndex;
                    newEdgeIndex = edgeRef.EdgeIndex;
                }
                else
                {
                    newEdgeIndex = points[currentPoint].ForwardEdges.Count;
                    points[currentPoint].ForwardEdges.Add(newEdge);
                    points[previousSegment.Value.Point].ForwardEdges[previousSegment.Value.Edge].FollowingEdgeIndex = newEdgeIndex;
                }

                previousSegment = (currentPoint, newEdgeIndex);
                currentPoint = split.PointIndex;
                remaining = right;
                previousT = split.T;
            }

            if (previousSegment is { } previous)
            {
                var controls = remaining.ControlPoints;
                var finalEdge = new EdgeData(controls.Control1, controls.Control2, originalEnd,
                    originalLabel, originalFollowing) { Kind = originalKind };
                var finalEdgeIndex = points[currentPoint].ForwardEdges.Count;
                points[currentPoint].ForwardEdges.Add(finalEdge);
                points[previous.Point].ForwardEdges[previous.Edge].FollowingEdgeIndex = finalEdgeIndex;
            }
            else
            {
                edgeData.FollowingEdgeIndex = originalFollowing;
            }
        }

        RecalculateReverseConnections();

        void Add(GraphEdgeRef edge, double t, int point)
        {
            if (edge.IsReversed) throw new InvalidOperationException("Collision subdivision expects forward edge references.");
            if (!splits.TryGetValue(edge, out var edgeSplits)) splits.Add(edge, edgeSplits = new());
            if (!edgeSplits.Any(existing => Math.Abs(existing.T - t) < 1e-9d)) edgeSplits.Add((t, point));
        }
    }

    private static void RemoveAndRoundCloseCollisions(List<(double FirstT, double SecondT)> hits,
        Curve<TPoint> first, Curve<TPoint> second)
    {
        if (hits.Count == 0) return;
        var positions = hits.Select(hit => first.PointAtPos(hit.FirstT)).ToList();
        var index = 0;
        while (index + 1 < hits.Count)
        {
            if (positions[index].IsNearTo(positions[index + 1], 0.01d)
                && Math.Abs(hits[index].FirstT - hits[index + 1].FirstT) < 0.000001d
                && Math.Abs(hits[index].SecondT - hits[index + 1].SecondT) < 0.000001d)
            {
                hits.RemoveRange(index, 2);
                positions.RemoveRange(index, 2);
            }
            else index++;
        }

        for (var hitIndex = 0; hitIndex < hits.Count; hitIndex++)
        {
            var hit = hits[hitIndex];
            var point = positions[hitIndex];
            if (hit.FirstT > 0d && hit.FirstT < 1d)
            {
                if (first.StartPoint.IsNearTo(point, 0.01d) && hit.FirstT < 0.000001d) hit.FirstT = 0d;
                if (first.EndPoint.IsNearTo(point, 0.01d) && hit.FirstT > 1d - 0.000001d) hit.FirstT = 1d;
            }
            if (hit.SecondT > 0d && hit.SecondT < 1d && hit.SecondT < 0.000001d)
            {
                if (second.StartPoint.IsNearTo(point, 0.01d)) hit.SecondT = 0d;
                if (second.EndPoint.IsNearTo(point, 0.01d) && hit.SecondT > 1d - 0.000001d) hit.SecondT = 1d;
            }
            hits[hitIndex] = hit;
        }
    }

    public int NumPoints => points.Count;

    public TPoint PointPosition(int pointIndex) => points[pointIndex].Position;

    public IReadOnlyList<GraphEdgeRef> AllEdgeRefs()
    {
        var result = new List<GraphEdgeRef>();
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
            for (var edgeIndex = 0; edgeIndex < points[pointIndex].ForwardEdges.Count; edgeIndex++)
                result.Add(new(pointIndex, edgeIndex));
        return result;
    }

    public IEnumerable<GraphEdge<TPoint, TLabel>> AllEdges() => AllEdgeRefs().Select(GetEdge);

    public IReadOnlyList<GraphEdgeRef> EdgeRefsForPoint(int pointIndex)
        => Enumerable.Range(0, points[pointIndex].ForwardEdges.Count).Select(edgeIndex => new GraphEdgeRef(pointIndex, edgeIndex)).ToArray();

    public IEnumerable<GraphEdge<TPoint, TLabel>> EdgesForPoint(int pointIndex)
        => EdgeRefsForPoint(pointIndex).Select(GetEdge);

    public IEnumerable<GraphEdge<TPoint, TLabel>> ReverseEdgesForPoint(int pointIndex)
    {
        foreach (var connectedFrom in points[pointIndex].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[connectedFrom].ForwardEdges.Count; edgeIndex++)
                if (points[connectedFrom].ForwardEdges[edgeIndex].EndIndex == pointIndex)
                    yield return GetEdge(new GraphEdgeRef(connectedFrom, edgeIndex, true));
    }

    public GraphEdge<TPoint, TLabel> GetEdge(GraphEdgeRef edge)
    {
        Validate(edge);
        return new GraphEdge<TPoint, TLabel>(this, edge);
    }

    public GraphPathEdgeKind EdgeKind(GraphEdgeRef edge) => GetEdgeData(edge).Kind;

    public TLabel EdgeLabel(GraphEdgeRef edge) => GetEdgeData(edge).Label;

    public void SetEdgeKind(GraphEdgeRef edge, GraphPathEdgeKind kind) => GetEdgeData(edge).Kind = kind;

    public void SetEdgeLabel(GraphEdgeRef edge, TLabel label) => GetEdgeData(edge).Label = label;

    public void ResetEdgeKinds()
    {
        foreach (var point in points)
            foreach (var edge in point.ForwardEdges)
                edge.Kind = GraphPathEdgeKind.Uncategorised;
    }

    /// <summary>Rounds graph points and controls to the supplied accuracy grid.</summary>
    public void Round(double accuracy)
    {
        if (!(accuracy > 0d) || !double.IsFinite(accuracy)) throw new ArgumentOutOfRangeException(nameof(accuracy));
        foreach (var point in points)
        {
            point.Position = CoordinateOperations.Round(point.Position, accuracy);
            foreach (var edge in point.ForwardEdges)
            {
                edge.Control1 = CoordinateOperations.Round(edge.Control1, accuracy);
                edge.Control2 = CoordinateOperations.Round(edge.Control2, accuracy);
            }
        }
    }

    /// <summary>Attempts to bridge gaps between exterior edge runs through short interior routes.</summary>
    public bool HealExteriorGaps()
    {
        var allHealed = true;
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        for (var edgeIndex = 0; edgeIndex < points[pointIndex].ForwardEdges.Count; edgeIndex++)
        {
            var edgeRef = new GraphEdgeRef(pointIndex, edgeIndex);
            if (EdgeHasGap(edgeRef) && !HealEdgeWithGap(pointIndex, edgeIndex, 3)) allHealed = false;
        }
        return allHealed;
    }

    private bool EdgeHasGap(GraphEdgeRef edgeRef)
    {
        if (EdgeKind(edgeRef) != GraphPathEdgeKind.Exterior) return false;
        var edge = GetEdge(edgeRef);
        var start = edge.StartPointIndex;
        var end = edge.EndPointIndex;
        return !EdgesForPoint(end).Concat(ReverseEdgesForPoint(end))
            .Where(next => next.EndPointIndex != start)
            .Any(next => next.Kind == GraphPathEdgeKind.Exterior);
    }

    private bool HealEdgeWithGap(int pointIndex, int edgeIndex, int maxDepth)
    {
        var endPointIndex = GetEdge(new GraphEdgeRef(pointIndex, edgeIndex)).EndPointIndex;
        var previousByPoint = new GraphEdgeRef?[points.Count];
        var currentLayer = new List<(int FromPoint, int Point)> { (pointIndex, endPointIndex) };
        var targetPoint = -1;
        for (var depth = 0; depth < maxDepth && targetPoint < 0; depth++)
        {
            var nextLayer = new List<(int FromPoint, int Point)>();
            foreach (var (fromPoint, currentPoint) in currentLayer)
            {
                foreach (var edge in EdgesForPoint(currentPoint))
                {
                    var nextPoint = edge.EndPointIndex;
                    if (nextPoint == fromPoint || previousByPoint[nextPoint] is not null) continue;
                    var edgeRef = edge.EdgeRef;
                    var reversed = edgeRef.Reversed();
                    if (edge.Kind == GraphPathEdgeKind.Exterior && !EdgeHasGap(reversed)) continue;
                    previousByPoint[nextPoint] = edgeRef;
                    if (edge.Kind == GraphPathEdgeKind.Exterior)
                    {
                        targetPoint = nextPoint;
                        break;
                    }
                    nextLayer.Add((edge.StartPointIndex, nextPoint));
                }
                if (targetPoint >= 0) break;
            }
            currentLayer = nextLayer;
        }

        if (targetPoint < 0) return false;
        var cursor = targetPoint;
        while (cursor != endPointIndex)
        {
            if (previousByPoint[cursor] is not { } previousEdge) return false;
            SetEdgeKind(previousEdge, GraphPathEdgeKind.Exterior);
            cursor = GetEdge(previousEdge).StartPointIndex;
        }
        return true;
    }

    /// <summary>Marks a connected, non-branching run of edges in both directions from the given edge.</summary>
    public void SetEdgeKindConnected(GraphEdgeRef edge, GraphPathEdgeKind kind)
    {
        Validate(edge);
        var visited = new bool[points.Count];
        var current = edge;

        while (true)
        {
            SetEdgeKind(current, kind);
            visited[current.StartIndex] = true;
            var endIndex = GetEdgeData(current).EndIndex;
            if (points[endIndex].ForwardEdges.Count != 1) break;
            current = new GraphEdgeRef(endIndex, 0);
            if (visited[current.StartIndex]) break;
        }

        current = edge;
        while (true)
        {
            visited[current.StartIndex] = true;
            var connectedFrom = points[current.StartIndex].ConnectedFrom;
            if (connectedFrom.Count != 1) break;
            var previousPoint = connectedFrom[0];
            var previousEdges = Enumerable.Range(0, points[previousPoint].ForwardEdges.Count)
                .Where(index => points[previousPoint].ForwardEdges[index].EndIndex == current.StartIndex).ToArray();
            if (previousEdges.Length != 1) break;
            current = new GraphEdgeRef(previousPoint, previousEdges[0]);
            SetEdgeKind(current, kind);
            if (visited[current.StartIndex]) break;
        }
    }

    public GraphEdgeRef FollowingEdgeRef(GraphEdgeRef edge)
    {
        Validate(edge);
        if (!edge.IsReversed)
        {
            var data = points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
            return new GraphEdgeRef(data.EndIndex, data.FollowingEdgeIndex);
        }

        foreach (var connectedFrom in points[edge.StartIndex].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[connectedFrom].ForwardEdges.Count; edgeIndex++)
                if (points[connectedFrom].ForwardEdges[edgeIndex].EndIndex == edge.StartIndex)
                    return new GraphEdgeRef(connectedFrom, edgeIndex, true);
        throw new InvalidOperationException("Reverse edge could not be found.");
    }

    internal EdgeData GetEdgeData(GraphEdgeRef edge)
    {
        Validate(edge);
        return points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
    }

    internal TPoint GetPoint(int index) => points[index].Position;

    private GraphPath<TPoint, TLabel> Clone()
    {
        var clone = new GraphPath<TPoint, TLabel> { nextPathIndex = nextPathIndex };
        foreach (var sourcePoint in points)
        {
            var point = new Node(sourcePoint.Position);
            point.ConnectedFrom.AddRange(sourcePoint.ConnectedFrom);
            foreach (var edge in sourcePoint.ForwardEdges)
                point.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex,
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind });
            clone.points.Add(point);
        }
        return clone;
    }

    private void Validate(GraphEdgeRef edge)
    {
        if ((uint)edge.StartIndex >= (uint)points.Count || (uint)edge.EdgeIndex >= (uint)points[edge.StartIndex].ForwardEdges.Count)
            throw new ArgumentOutOfRangeException(nameof(edge));
    }

    private void RecalculateReverseConnections()
    {
        foreach (var point in points) point.ConnectedFrom.Clear();
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
            foreach (var edge in points[pointIndex].ForwardEdges)
                points[edge.EndIndex].ConnectedFrom.Add(pointIndex);
        foreach (var point in points)
        {
            point.ConnectedFrom.Sort();
            for (var index = point.ConnectedFrom.Count - 1; index > 0; index--)
                if (point.ConnectedFrom[index] == point.ConnectedFrom[index - 1]) point.ConnectedFrom.RemoveAt(index);
        }
    }

    private static bool IsClockwise(IBezierPath<TPoint> path)
    {
        var points = path.Segments.Select(segment => segment.EndPoint).ToArray();
        if (points.Length == 0) return true;
        var total = 0d;
        var previous = points[^1];
        foreach (var current in points)
        {
            total += (current.X - previous.X) * (current.Y + previous.Y);
            previous = current;
        }
        return total >= 0d;
    }
}

/// <summary>A view of a graph edge, including its direction and source label.</summary>
public sealed class GraphEdge<TPoint, TLabel> where TPoint : ICoordinate2D<TPoint>
{
    private readonly GraphPath<TPoint, TLabel> graph;
    public GraphEdgeRef EdgeRef { get; }
    internal GraphEdge(GraphPath<TPoint, TLabel> graph, GraphEdgeRef edgeRef) => (this.graph, EdgeRef) = (graph, edgeRef);
    private GraphPath<TPoint, TLabel>.EdgeData EdgeData => graph.GetEdgeData(EdgeRef);
    public bool IsReversed => EdgeRef.IsReversed;
    public GraphPathEdgeKind Kind => EdgeData.Kind;
    public TLabel Label => EdgeData.Label;
    public int StartPointIndex => EdgeRef.IsReversed ? EdgeData.EndIndex : EdgeRef.StartIndex;
    public int EndPointIndex => EdgeRef.IsReversed ? EdgeRef.StartIndex : EdgeData.EndIndex;
    public TPoint StartPoint => graph.GetPoint(StartPointIndex);
    public TPoint EndPoint => graph.GetPoint(EndPointIndex);
    public (TPoint Control1, TPoint Control2) ControlPoints => EdgeRef.IsReversed
        ? (EdgeData.Control2, EdgeData.Control1) : (EdgeData.Control1, EdgeData.Control2);
    public Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
    public TPoint PointAtPos(double t)
    {
        var controls = ControlPoints;
        return FloCurves.V0_8_0.Bezier.BezierAlgorithms.Basis(t, StartPoint, controls.Control1, controls.Control2, EndPoint);
    }
}

/// <summary>The merged graph produced by <see cref="GraphPath{TPoint,TLabel}.CollideOrMerge"/>.</summary>
public sealed record GraphPathCollisionResult<TPoint, TLabel>(GraphPath<TPoint, TLabel> Graph, bool HadCollisions)
    where TPoint : ICoordinate2D<TPoint>;
