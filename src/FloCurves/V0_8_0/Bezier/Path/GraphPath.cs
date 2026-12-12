using FloCurves.Geometry;
using FloCurves.V0_8_0.Line;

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
public readonly record struct GraphEdgeRef
{
    internal int StartIndex { get; init; }
    internal int EdgeIndex { get; init; }
    internal bool IsReversed { get; init; }

    internal GraphEdgeRef(int startIndex, int edgeIndex, bool isReversed = false)
        => (StartIndex, EdgeIndex, IsReversed) = (startIndex, edgeIndex, isReversed);

    public GraphEdgeRef Reversed() => this with { IsReversed = !IsReversed };
}

/// <summary>
/// A directed graph of cubic Bézier edges, including the 0.8.0 construction, traversal,
/// collision, merge, exterior extraction, and edge-classification operations.
/// </summary>
public sealed partial class GraphPath<TPoint, TLabel> : IGeo<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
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
        public (TPoint Min, TPoint Max)? CachedBounds { get; set; }
    }

    public GraphPath() { }

    /// <summary>Creates a graph path from a 0.8.0 Bézier path, normalizing its winding to clockwise.</summary>
    public static GraphPath<TPoint, TLabel> FromPath<TPath>(TPath path, TLabel label)
        where TPath : IBezierPath<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var source = BezierPath<TPoint>.FromPath(path);
        if (source.ToPathDirection() == PathDirection.Anticlockwise) source = source.Reversed();

        var graph = new GraphPath<TPoint, TLabel> { nextPathIndex = 1 };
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
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind, CachedBounds = edge.CachedBounds });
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

    /// <summary>Finds and orders graph intersections for any compatible line implementation.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions<TLine>(TLine ray)
        where TLine : ILine<TLine, TPoint>
        => GraphPathRayCollisions.Find(this, ray.Points.Start, ray.Points.End, ray.PosForPoint);

    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions(
        (TPoint Start, TPoint End) ray)
        => GraphPathRayCollisions.Find(this, ray.Start, ray.End);
    private GraphPathCollisionResult<TPoint, TLabel> CollideCore(GraphPath<TPoint, TLabel> collidePath, double accuracy)
    {
        ArgumentNullException.ThrowIfNull(collidePath);


        var firstPointCount = points.Count;
        var merged = Merge(collidePath);
        var collisions = new List<CollisionEvent>();
        var firstEdges = CreateEdgeCandidates(merged.AllEdgeRefs().Where(edge => edge.StartIndex < firstPointCount), merged);
        var secondEdges = CreateEdgeCandidates(collidePath.AllEdgeRefs().Select(edge => edge with { StartIndex = edge.StartIndex + firstPointCount }), merged);

        foreach (var (firstCandidate, secondCandidate) in SweepAgainst(firstEdges, secondEdges))
        {
            var firstRef = firstCandidate.Edge;
            var secondRef = secondCandidate.Edge;
            var firstCurve = firstCandidate.Curve;
            var secondCurve = secondCandidate.Curve;
            var curveHits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(firstCurve, secondCurve, accuracy).ToList();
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
        var combinedNearbyPoints = merged.CombineOverlappingPoints(accuracy);
        merged.RemoveAllVeryShortEdges();
        return new GraphPathCollisionResult<TPoint, TLabel>(merged, collisions.Count > 0 || combinedNearbyPoints);
    }

    /// <summary>Finds and splits crossings between edges in this graph, then joins nearby graph points.</summary>
    public void SelfCollide(double accuracy)
    {
        var edges = CreateEdgeCandidates(AllEdgeRefs());
        var collisions = new List<CollisionEvent>();

        foreach (var (firstCandidate, secondCandidate) in SweepSelf(edges))
        {
            var firstCurve = firstCandidate.Curve;
            var secondCurve = secondCandidate.Curve;
            var hits = FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(firstCurve, secondCurve, accuracy).ToList();
            RemoveAndRoundCloseCollisions(hits, firstCurve, secondCurve);
            foreach (var (hitFirstT, hitSecondT) in hits)
            {
                // Rust self-collision ignores hits at either edge end: those shared
                // endpoint collisions are handled by the adjacent pair instead.
                if (hitFirstT >= 1d || hitSecondT >= 1d
                    || (hitFirstT <= 0d && hitSecondT <= 0d)) continue;
                var firstRef = firstCandidate.Edge;
                var secondRef = secondCandidate.Edge;
                var firstT = hitFirstT;
                var secondT = hitSecondT;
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
        var remappedPositions = new TPoint[points.Count];
        var hasRemappedPosition = new bool[points.Count];
        var orderedPoints = Enumerable.Range(0, points.Count)
            .Select(index => (Index: index, Position: positions[index]))
            .OrderBy(point => point.Position.X,
                Comparer<double>.Create(FloCurves.Internal.RustFloatMath.PartialCompareOrEqual))
            .ToArray();
        var combined = false;
        var maxDistanceSquared = accuracy * accuracy;
        var nearbyPointPairs = FloCurves.V0_8_0.Geometry.SweepOperations.SweepSelf(orderedPoints,
                point => new Bounds<TPoint>(
                    PointWithXY(point.Position.X - 1d, point.Position.Y - 1d, double.NegativeInfinity),
                    PointWithXY(point.Position.X + 1d, point.Position.Y + 1d, double.PositiveInfinity)))
            .Where(pair => PlanarDistanceSquared(pair.First.Position, pair.Second.Position) < maxDistanceSquared)
            .Select(pair => (pair.First.Index, pair.Second.Index));

        foreach (var (firstOriginal, secondOriginal) in nearbyPointPairs)
        {
            var firstRoot = roots[firstOriginal];
            var secondRoot = roots[secondOriginal];
            var firstMoved = hasRemappedPosition[firstOriginal];
            var secondMoved = hasRemappedPosition[secondOriginal];
            var firstPos = firstMoved ? remappedPositions[firstOriginal] : positions[firstRoot];
            var secondPos = secondMoved ? remappedPositions[secondOriginal] : positions[secondRoot];
            if ((firstMoved || secondMoved) && !PointIsNear(firstPos, secondPos, maxDistanceSquared)) continue;

            var root = Math.Min(firstRoot, secondRoot);
            var other = Math.Max(firstRoot, secondRoot);
            var average = TPoint.FromComponents([(firstPos.X + secondPos.X) / 2d, (firstPos.Y + secondPos.Y) / 2d]);

            // Keep each original slot's latest pairwise snap position. Rust uses these per-slot
            // positions when a later sweep pair joins two slots that already share one root.
            roots[firstOriginal] = root;
            roots[secondOriginal] = root;
            remappedPositions[firstOriginal] = average;
            remappedPositions[secondOriginal] = average;
            hasRemappedPosition[firstOriginal] = true;
            hasRemappedPosition[secondOriginal] = true;

            for (var index = 0; index < roots.Length; index++)
                if (roots[index] == other || roots[index] == firstRoot || roots[index] == secondRoot)
                    roots[index] = root;
            combined = true;
        }
        if (!combined) return false;

        var offsets = new int[points.Count];
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            if (!hasRemappedPosition[pointIndex]) continue;
            points[pointIndex].Position = remappedPositions[pointIndex];

            var target = roots[pointIndex];
            if (target == pointIndex) continue;
            offsets[pointIndex] = points[target].ForwardEdges.Count;
            points[target].ForwardEdges.AddRange(points[pointIndex].ForwardEdges);
            points[pointIndex].ForwardEdges.Clear();
        }
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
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
        return PointDistanceSquared(first, second) <= maxDistanceSquared;
    }

    private static double PointDistanceSquared(TPoint first, TPoint second)
    {
        var offset = first - second;
        return offset.Dot(offset);
    }

    private static double PlanarDistanceSquared(TPoint first, TPoint second)
    {
        var dx = second.X - first.X;
        var dy = second.Y - first.Y;
        return dx * dx + dy * dy;
    }

    private static TPoint PointWithXY(double x, double y, double otherComponents)
    {
        var componentCount = checked((int)TPoint.ComponentCount);
        var components = new double[componentCount];
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
            components[checked((int)index)] = index switch { 0 => x, 1 => y, _ => otherComponents };
        return TPoint.FromComponents(components);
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
                // Preserve Rust 0.8.0 incremental reverse links; rebuilding can change short-edge ray classification.
                var stillConnected = false;
                foreach (var source in points[pointIndex].ConnectedFrom.ToArray())
                {
                    foreach (var incoming in points[source].ForwardEdges)
                    {
                        if (incoming.EndIndex != pointIndex) continue;
                        if (incoming.FollowingEdgeIndex == edgeIndex)
                            throw new InvalidOperationException("Removed short edge is still referenced as a following edge.");
                        if (incoming.FollowingEdgeIndex > edgeIndex) incoming.FollowingEdgeIndex--;
                        stillConnected = true;
                    }
                }
                if (!stillConnected)
                    points[pointIndex].ConnectedFrom.RemoveAll(source => source == pointIndex);
            }
        }
    }

    private readonly record struct CollisionEvent(GraphEdgeRef FirstEdge, GraphEdgeRef SecondEdge, double FirstT, double SecondT, int PointIndex);

    private sealed record EdgeCandidate(GraphEdgeRef Edge, Curve<TPoint> Curve, TPoint Min, TPoint Max);

    private EdgeCandidate[] CreateEdgeCandidates(IEnumerable<GraphEdgeRef> refs, GraphPath<TPoint, TLabel>? source = null)
    {
        var graph = source ?? this;
        return refs.Select(edgeRef =>
        {
            var edge = graph.GetEdge(edgeRef);
            var controls = edge.ControlPoints;
            var edgeData = graph.GetEdgeData(edgeRef);
            TPoint min;
            TPoint max;
            if (edgeData.CachedBounds is { } cachedBounds)
            {
                (min, max) = cachedBounds;
            }
            else
            {
                min = TPoint.FromSmallestComponents(edge.StartPoint, edge.EndPoint);
                min = TPoint.FromSmallestComponents(min, controls.Control1);
                min = TPoint.FromSmallestComponents(min, controls.Control2);
                max = TPoint.FromBiggestComponents(edge.StartPoint, edge.EndPoint);
                max = TPoint.FromBiggestComponents(max, controls.Control1);
                max = TPoint.FromBiggestComponents(max, controls.Control2);
                edgeData.CachedBounds = (min, max);
            }
            return new EdgeCandidate(edgeRef, edge.ToCurve(), min, max);
        }).OrderBy(candidate => candidate.Min.X,
            Comparer<double>.Create(FloCurves.Internal.RustFloatMath.PartialCompareOrEqual)).ToArray();
    }

    private static IEnumerable<(EdgeCandidate First, EdgeCandidate Second)> SweepAgainst(
        IReadOnlyList<EdgeCandidate> source, IReadOnlyList<EdgeCandidate> target)
        => FloCurves.V0_8_0.Geometry.SweepOperations.SweepAgainst(source, target,
            candidate => new Bounds<TPoint>(candidate.Min, candidate.Max));

    private static IEnumerable<(EdgeCandidate First, EdgeCandidate Second)> SweepSelf(IReadOnlyList<EdgeCandidate> edges)
        => FloCurves.V0_8_0.Geometry.SweepOperations.SweepSelf(edges,
            candidate => new Bounds<TPoint>(candidate.Min, candidate.Max));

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
            var remainingT = 1d;
            var currentPoint = edgeRef.StartIndex;
            (int Point, int Edge)? previousSegment = null;

            foreach (var split in edgeSplits.Where(item => item.T > 0d && item.T < 1d).OrderBy(item => item.T))
            {
                // Keep the pinned Rust operation order: it derives the consumed parameter
                // from the remaining fraction rather than subtracting the previous T directly.
                var localT = (split.T - (1d - remainingT)) / remainingT;
                var (left, right) = remaining.Subdivide(localT);
                var controls = left.ControlPoints;
                var newEdge = new EdgeData(controls.Control1, controls.Control2, split.PointIndex,
                    originalLabel, 0) { Kind = originalKind };
                int newEdgeIndex;
                if (previousSegment is null)
                {
                    edgeData.CachedBounds = null;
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
                remainingT = 1d - split.T;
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
            edgeSplits.Add((t, point));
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

    public nuint NumPoints => (nuint)points.Count;

    public TPoint PointPosition(nuint pointIndex) => points[checked((int)pointIndex)].Position;

    public IReadOnlyList<GraphEdgeRef> AllEdgeRefs()
    {
        var result = new List<GraphEdgeRef>();
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
            for (var edgeIndex = 0; edgeIndex < points[pointIndex].ForwardEdges.Count; edgeIndex++)
                result.Add(new(pointIndex, edgeIndex));
        return result;
    }

    public IEnumerable<GraphEdge<TPoint, TLabel>> AllEdges() => AllEdgeRefs().Select(GetEdge);

    public IReadOnlyList<GraphEdgeRef> EdgeRefsForPoint(nuint pointIndex)
    {
        var index = checked((int)pointIndex);
        return Enumerable.Range(0, points[index].ForwardEdges.Count).Select(edgeIndex => new GraphEdgeRef(index, edgeIndex)).ToArray();
    }

    public IEnumerable<GraphEdge<TPoint, TLabel>> EdgesForPoint(nuint pointIndex)
        => EdgeRefsForPoint(pointIndex).Select(GetEdge);

    public IEnumerable<GraphEdge<TPoint, TLabel>> ReverseEdgesForPoint(nuint pointIndex)
    {
        var index = checked((int)pointIndex);
        foreach (var connectedFrom in points[index].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[connectedFrom].ForwardEdges.Count; edgeIndex++)
                if (points[connectedFrom].ForwardEdges[edgeIndex].EndIndex == index)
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

    /// <summary>Matches the pinned Rust implementation, which leaves graph points and controls unchanged.</summary>
    public void Round(double accuracy)
    {
        // The pinned Rust GraphPath::round calls Coordinate::round but discards
        // each returned value, so it does not change points or edge controls.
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
        var start = edge.StartPointIndexInt;
        var end = edge.EndPointIndexInt;
        return !EdgesForPoint((nuint)end).Concat(ReverseEdgesForPoint((nuint)end))
            .Where(next => next.EndPointIndexInt != start)
            .Any(next => next.Kind == GraphPathEdgeKind.Exterior);
    }

    private bool HealEdgeWithGap(int pointIndex, int edgeIndex, int maxDepth)
    {
        var endPointIndex = GetEdge(new GraphEdgeRef(pointIndex, edgeIndex)).EndPointIndexInt;
        var previousByPoint = new GraphEdgeRef?[points.Count];
        var currentLayer = new List<(int FromPoint, int Point)> { (pointIndex, endPointIndex) };
        var targetPoint = -1;
        for (var depth = 0; depth < maxDepth && targetPoint < 0; depth++)
        {
            var nextLayer = new List<(int FromPoint, int Point)>();
            foreach (var (fromPoint, currentPoint) in currentLayer)
            {
                foreach (var edge in EdgesForPoint((nuint)currentPoint))
                {
                    var nextPoint = edge.EndPointIndexInt;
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
                    nextLayer.Add((edge.StartPointIndexInt, nextPoint));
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
            cursor = GetEdge(previousEdge).StartPointIndexInt;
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

    /// <summary>Creates a structural copy of this graph path, including its nodes and edge data.</summary>
    public GraphPath<TPoint, TLabel> Clone()
        => Clone(static label => label);

    /// <summary>Creates a structural graph copy and applies the supplied clone operation to every edge label.</summary>
    public GraphPath<TPoint, TLabel> Clone(Func<TLabel, TLabel> cloneLabel)
    {
        ArgumentNullException.ThrowIfNull(cloneLabel);
        var clone = new GraphPath<TPoint, TLabel> { nextPathIndex = nextPathIndex };
        foreach (var sourcePoint in points)
        {
            var point = new Node(sourcePoint.Position);
            point.ConnectedFrom.AddRange(sourcePoint.ConnectedFrom);
            foreach (var edge in sourcePoint.ForwardEdges)
                point.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex,
                    cloneLabel(edge.Label), edge.FollowingEdgeIndex) { Kind = edge.Kind, CachedBounds = edge.CachedBounds });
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
        var points = path.GetSegments().Select(segment => segment.EndPoint).ToArray();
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
public sealed class GraphEdge<TPoint, TLabel> : FloCurves.V0_8_0.Geometry.IHasBoundingBox<TPoint>,
    FloCurves.V0_8_0.Bezier.IBezierCurve<GraphEdge<TPoint, TLabel>, TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly GraphPath<TPoint, TLabel> graph;
    internal GraphEdgeRef EdgeRef { get; }
    internal GraphEdge(GraphPath<TPoint, TLabel> graph, GraphEdgeRef edgeRef) => (this.graph, EdgeRef) = (graph, edgeRef);
    public static explicit operator GraphEdgeRef(GraphEdge<TPoint, TLabel> edge) => edge.EdgeRef;
    public GraphEdge<TPoint, TLabel> Clone() => new(graph, EdgeRef);
    private GraphPath<TPoint, TLabel>.EdgeData EdgeData => graph.GetEdgeData(EdgeRef);
    public bool IsReversed => EdgeRef.IsReversed;
    public GraphPathEdgeKind Kind => EdgeData.Kind;
    public TLabel Label => EdgeData.Label;
    internal int StartPointIndexInt => EdgeRef.IsReversed ? EdgeData.EndIndex : EdgeRef.StartIndex;
    internal int EndPointIndexInt => EdgeRef.IsReversed ? EdgeRef.StartIndex : EdgeData.EndIndex;
    public nuint StartPointIndex => (nuint)StartPointIndexInt;
    public nuint EndPointIndex => (nuint)EndPointIndexInt;
    public TPoint StartPoint => graph.GetPoint(StartPointIndexInt);
    public TPoint EndPoint => graph.GetPoint(EndPointIndexInt);
    public (TPoint Control1, TPoint Control2) ControlPoints => EdgeRef.IsReversed
        ? (EdgeData.Control2, EdgeData.Control1) : (EdgeData.Control1, EdgeData.Control2);
    public (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints()
        => (StartPoint, ControlPoints, EndPoint);
    internal Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);

    public double? TForPoint(TPoint point)
        => FloCurves.Internal.BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2,
            EndPoint, point, PointAtPos, 0.05d, false);

    public Curve<TPoint> Reverse() => ToCurve().Reverse();

    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t) => ToCurve().Subdivide(t);

    public CurveSection<TPoint> Section(double tMin, double tMax) => new(ToCurve(), tMin, tMax);

    public (TPoint Min, TPoint Max) BoundingBox()
    {
        var controls = ControlPoints;
        return FloCurves.Internal.CubicBezierGeometry.BoundingBox4(StartPoint, controls.Control1, controls.Control2, EndPoint);
    }

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public IReadOnlyList<double> SearchWithBounds(double maxError, Func<TPoint, TPoint, bool> match)
        => Bezier.BezierAlgorithms.SearchBounds4(maxError, StartPoint, ControlPoints.Control1, ControlPoints.Control2,
            EndPoint, match);

    public IReadOnlyList<double> FindExtremities()
        => FloCurves.Internal.CubicBezierGeometry.FindExtremities(StartPoint, ControlPoints.Control1,
            ControlPoints.Control2, EndPoint);

    public Bounds<TPoint> FastBoundingBox()
    {
        var controls = ControlPoints;
        var min = TPoint.FromSmallestComponents(StartPoint, EndPoint);
        min = TPoint.FromSmallestComponents(min, controls.Control1);
        min = TPoint.FromSmallestComponents(min, controls.Control2);
        var max = TPoint.FromBiggestComponents(StartPoint, EndPoint);
        max = TPoint.FromBiggestComponents(max, controls.Control1);
        max = TPoint.FromBiggestComponents(max, controls.Control2);
        return Bounds<TPoint>.FromMinMax(min, max);
    }

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = FastBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public double CurveLength(double maxError) => ToCurve().CurveLength(maxError);
    public double EstimateLength() => ToCurve().EstimateLength();
    public double EstimateLength(double maxError) => ToCurve().EstimateLength(maxError);

    public Bounds<TPoint> GetBoundingBox() => GetBoundingBox<Bounds<TPoint>>();

    public TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => FastBoundingBox<TBounds>();

    public TPoint PointAtPos(double t)
    {
        var controls = ControlPoints;
        return FloCurves.V0_8_0.Bezier.BezierAlgorithms.Basis(t, StartPoint, controls.Control1, controls.Control2, EndPoint);
    }
}

/// <summary>The merged graph produced by <see cref="GraphPath{TPoint,TLabel}.CollideOrMerge"/>.</summary>
public sealed class GraphPathCollisionResult<TPoint, TLabel>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    public GraphPath<TPoint, TLabel> Graph { get; }
    public bool HadCollisions { get; }

    public GraphPathCollisionResult(GraphPath<TPoint, TLabel> graph, bool hadCollisions)
        => (Graph, HadCollisions) = (graph, hadCollisions);

    /// <summary>Copies the collision result and its owned graph.</summary>
    public GraphPathCollisionResult<TPoint, TLabel> Clone() => new(Graph.Clone(), HadCollisions);

    /// <summary>Clones the result graph using a caller-provided operation for reference-type labels.</summary>
    public GraphPathCollisionResult<TPoint, TLabel> Clone(Func<TLabel, TLabel> cloneLabel)
        => new(Graph.Clone(cloneLabel), HadCollisions);
}
