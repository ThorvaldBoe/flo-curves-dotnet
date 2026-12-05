using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

public sealed partial class GraphPath<TPoint, TLabel>
    where TPoint : ICoordinate2D<TPoint>
    where TLabel : struct
{
    private const double CollisionCloseDistance = 0.01d;
    private const double SmallParameterDistance = 0.000001d;

    private readonly record struct Collision(GraphEdgeRef First, GraphEdgeRef Second, double FirstT, double SecondT);
    private readonly record struct CollisionPoint(Collision Collision, int PointIndex);

    /// <summary>Combines two graphs and splits their edges at crossings, preserving the 0.3.1 search order.</summary>
    public GraphPath<TPoint, TLabel> Collide(GraphPath<TPoint, TLabel> collidePath, double accuracy)
        => CollideOrMerge(collidePath, accuracy).Graph;

    /// <summary>Combines two graphs and reports whether collision detection found a crossing or joined nearby points.</summary>
    public GraphPathCollisionResult<TPoint, TLabel> CollideOrMerge(GraphPath<TPoint, TLabel> collidePath, double accuracy)
    {
        ArgumentNullException.ThrowIfNull(collidePath);
        var firstPointCount = points.Count;
        var graph = Merge(collidePath);
        var hadCollisions = graph.DetectCollisions(0, firstPointCount, firstPointCount, graph.points.Count, accuracy);
        return new GraphPathCollisionResult<TPoint, TLabel>(graph, hadCollisions);
    }

    /// <summary>Finds and splits intersections between edges in this graph, including a curve's self-intersections.</summary>
    public void SelfCollide(double accuracy)
        => DetectCollisions(0, points.Count, 0, points.Count, accuracy);

    private bool DetectCollisions(int fromStart, int fromEnd, int toStart, int toEnd, double accuracy)
    {
        if (!(accuracy > 0d) || !double.IsFinite(accuracy)) throw new ArgumentOutOfRangeException(nameof(accuracy));
        if (toStart < fromStart)
            return DetectCollisions(toStart, toEnd, fromStart, fromEnd, accuracy);

        var collisions = FindCollisions(fromStart, fromEnd, toStart, toEnd, accuracy);
        if (collisions.Count == 0)
        {
            var combined = CombineOverlappingPoints(accuracy);
            RemoveAllVeryShortEdges();
            return combined;
        }

        var collisionPoints = CreateCollisionPoints(collisions);
        SplitCollidedEdges(collisionPoints);
        RecalculateReverseConnections();
        CombineOverlappingPoints(accuracy);
        RemoveAllVeryShortEdges();
        return true;
    }

    private List<Collision> FindCollisions(int fromStart, int fromEnd, int toStart, int toEnd, double accuracy)
    {
        var collisions = new List<Collision>();
        for (var sourcePoint = fromStart; sourcePoint < fromEnd; sourcePoint++)
        {
            var targetStart = Math.Max(toStart, sourcePoint);
            for (var sourceEdge = 0; sourceEdge < points[sourcePoint].ForwardEdges.Count; sourceEdge++)
            {
                var sourceRef = new GraphEdgeRef(sourcePoint, sourceEdge);
                var sourceGraphEdge = GetEdge(sourceRef);
                var sourceBounds = sourceGraphEdge.FastBoundingBox();
                var sourceCurve = sourceGraphEdge.ToCurve();

                for (var targetPoint = targetStart; targetPoint < toEnd; targetPoint++)
                for (var targetEdge = 0; targetEdge < points[targetPoint].ForwardEdges.Count; targetEdge++)
                {
                    if (sourcePoint == targetPoint)
                    {
                        if (sourceEdge == targetEdge)
                        {
                            if (BezierAlgorithms.FindSelfIntersectionPoint(sourceCurve, accuracy) is { } loop
                                && !(loop.FirstT <= 0d && loop.SecondT >= 1d)
                                && !(loop.FirstT >= 1d && loop.SecondT <= 0d))
                                collisions.Add(new Collision(sourceRef, sourceRef, loop.FirstT, loop.SecondT));
                            continue;
                        }
                        if (sourceEdge > targetEdge) continue;
                    }

                    var targetRef = new GraphEdgeRef(targetPoint, targetEdge);
                    var targetGraphEdge = GetEdge(targetRef);
                    var targetBounds = targetGraphEdge.FastBoundingBox();
                    if (!BoundsOverlap(sourceBounds, targetBounds)) continue;

                    var targetCurve = targetGraphEdge.ToCurve();
                    var hits = BezierAlgorithms.CurveIntersectsCurveClip(sourceCurve, targetCurve, accuracy).ToList();
                    RemoveAndRoundCloseCollisions(hits, sourceCurve, targetCurve);
                    foreach (var (sourceT, targetT) in hits)
                    {
                        // The 0.3.1 implementation defers endpoint intersections to the following edge pair.
                        if (sourceT >= 1d || targetT >= 1d || (sourceT <= 0d && targetT <= 0d)) continue;
                        collisions.Add(new Collision(sourceRef, targetRef, sourceT, targetT));
                    }
                }
            }
        }
        return collisions;
    }

    private static bool BoundsOverlap((TPoint Min, TPoint Max) first, (TPoint Min, TPoint Max) second)
        => first.Min.X <= second.Max.X && first.Max.X >= second.Min.X
            && first.Min.Y <= second.Max.Y && first.Max.Y >= second.Min.Y;

    private static void RemoveAndRoundCloseCollisions(List<(double FirstT, double SecondT)> hits,
        Curve<TPoint> source, Curve<TPoint> target)
    {
        if (hits.Count == 0) return;
        var positions = hits.Select(hit => source.PointAtPos(hit.FirstT)).ToList();
        var index = 0;
        while (index + 1 < hits.Count)
        {
            if (positions[index].IsNearTo(positions[index + 1], CollisionCloseDistance)
                && Math.Abs(hits[index].FirstT - hits[index + 1].FirstT) < SmallParameterDistance
                && Math.Abs(hits[index].SecondT - hits[index + 1].SecondT) < SmallParameterDistance)
            {
                hits.RemoveRange(index, 2);
                positions.RemoveRange(index, 2);
            }
            else index++;
        }

        for (var hitIndex = 0; hitIndex < hits.Count; hitIndex++)
        {
            var hit = hits[hitIndex];
            var position = positions[hitIndex];
            if (hit.FirstT > 0d && hit.FirstT < 1d)
            {
                if (source.StartPoint.IsNearTo(position, CollisionCloseDistance) && hit.FirstT < SmallParameterDistance)
                    hit.FirstT = 0d;
                if (source.EndPoint.IsNearTo(position, CollisionCloseDistance) && hit.FirstT > 1d - SmallParameterDistance)
                    hit.FirstT = 1d;
            }
            if (hit.SecondT > 0d && hit.SecondT < 1d && hit.SecondT < SmallParameterDistance)
            {
                if (target.StartPoint.IsNearTo(position, CollisionCloseDistance)) hit.SecondT = 0d;
                if (target.EndPoint.IsNearTo(position, CollisionCloseDistance) && hit.SecondT > 1d - SmallParameterDistance)
                    hit.SecondT = 1d;
            }
            hits[hitIndex] = hit;
        }
    }

    private List<CollisionPoint> CreateCollisionPoints(IEnumerable<Collision> collisions)
    {
        var result = new List<CollisionPoint>();
        foreach (var collision in collisions)
        {
            var point = collision.FirstT <= 0d ? collision.First.StartIndex
                : collision.SecondT <= 0d ? collision.Second.StartIndex
                : points.Count;
            if (point == points.Count)
            {
                var edge = GetEdge(collision.First);
                points.Add(new Node(edge.PointAtPos(collision.FirstT)));
            }
            result.Add(new CollisionPoint(collision, point));
        }
        return result;
    }

    private void SplitCollidedEdges(List<CollisionPoint> collisions)
    {
        List<(double T, int EndPoint)>[]?[] byPoint = new List<(double T, int EndPoint)>[]?[points.Count];
        foreach (var collisionPoint in collisions)
        {
            Add(collisionPoint.Collision.First, collisionPoint.Collision.FirstT, collisionPoint.PointIndex);
            Add(collisionPoint.Collision.Second, collisionPoint.Collision.SecondT, collisionPoint.PointIndex);
        }

        for (var pointIndex = 0; pointIndex < byPoint.Length; pointIndex++)
        {
            var edgeSplits = byPoint[pointIndex];
            if (edgeSplits is null) continue;
            for (var edgeIndex = 0; edgeIndex < edgeSplits.Length; edgeIndex++)
            {
                var splits = edgeSplits[edgeIndex];
                if (splits.Count == 0) continue;
                var edge = points[pointIndex].ForwardEdges[edgeIndex];
                var kind = edge.Kind;
                var label = edge.Label;
                var originalEnd = edge.EndIndex;
                var originalFollowing = edge.FollowingEdgeIndex;
                var remaining = Curve<TPoint>.FromPoints(points[pointIndex].Position,
                    (edge.Control1, edge.Control2), points[originalEnd].Position);
                var remainingT = 1d;
                var lastPoint = pointIndex;
                (int Point, int Edge)? previous = null;
                var found = false;

                splits.Sort((a, b) => a.T.CompareTo(b.T));
                foreach (var (t, endPoint) in splits.Where(split => split.T > 0d))
                {
                    var localT = (t - (1d - remainingT)) / remainingT;
                    var (left, right) = remaining.Subdivide(localT);
                    var controls = left.ControlPoints;
                    if (!found)
                    {
                        edge.Control1 = controls.Control1;
                        edge.Control2 = controls.Control2;
                        edge.EndIndex = endPoint;
                        edge.FollowingEdgeIndex = points[endPoint].ForwardEdges.Count;
                        previous = (pointIndex, edgeIndex);
                    }
                    else
                    {
                        var newEdgeIndex = points[lastPoint].ForwardEdges.Count;
                        points[lastPoint].ForwardEdges.Add(new EdgeData(controls.Control1, controls.Control2,
                            endPoint, label, 0) { Kind = kind });
                        if (previous is { } previousEdge)
                            points[previousEdge.Point].ForwardEdges[previousEdge.Edge].FollowingEdgeIndex = newEdgeIndex;
                        previous = (lastPoint, newEdgeIndex);
                    }
                    remainingT = 1d - t;
                    remaining = right;
                    lastPoint = endPoint;
                    found = true;
                }

                if (!found) continue;
                var finalControls = remaining.ControlPoints;
                var finalEdgeIndex = points[lastPoint].ForwardEdges.Count;
                points[lastPoint].ForwardEdges.Add(new EdgeData(finalControls.Control1, finalControls.Control2,
                    originalEnd, label, originalFollowing) { Kind = kind });
                if (previous is { } finalPrevious)
                    points[finalPrevious.Point].ForwardEdges[finalPrevious.Edge].FollowingEdgeIndex = finalEdgeIndex;
            }
        }

        void Add(GraphEdgeRef edge, double t, int endPoint)
        {
            if (byPoint[edge.StartIndex] is null)
            {
                byPoint[edge.StartIndex] = Enumerable.Range(0, points[edge.StartIndex].ForwardEdges.Count)
                    .Select(_ => new List<(double T, int EndPoint)>()).ToArray();
            }
            byPoint[edge.StartIndex]![edge.EdgeIndex].Add((t, endPoint));
        }
    }

    private bool CombineOverlappingPoints(double accuracy)
    {
        // The pinned implementation first snaps endpoints on an existing edge when they
        // are within the Euclidean accuracy radius, then buckets all points on the grid.
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        foreach (var edge in points[pointIndex].ForwardEdges)
        {
            if (edge.EndIndex == pointIndex) continue;
            if (points[pointIndex].Position.IsNearTo(points[edge.EndIndex].Position, accuracy))
                points[edge.EndIndex].Position = points[pointIndex].Position;
        }

        var buckets = new Dictionary<(long X, long Y), List<int>>();
        for (var index = 0; index < points.Count; index++)
        {
            var position = points[index].Position;
            var key = ((long)Math.Round(position.X / accuracy, MidpointRounding.AwayFromZero),
                (long)Math.Round(position.Y / accuracy, MidpointRounding.AwayFromZero));
            if (!buckets.TryGetValue(key, out var group)) buckets.Add(key, group = new List<int>());
            group.Add(index);
        }

        var remap = new Dictionary<int, (int Point, int EdgeOffset)>();
        foreach (var (key, group) in buckets)
        {
            if (group.Count < 2) continue;
            var root = group[0];
            points[root].Position = TPoint.FromComponents([key.X * accuracy, key.Y * accuracy]);
            foreach (var source in group.Skip(1))
            {
                var edgeOffset = points[root].ForwardEdges.Count;
                remap[source] = (root, edgeOffset);
                points[root].ForwardEdges.AddRange(points[source].ForwardEdges);
                points[root].ConnectedFrom.AddRange(points[source].ConnectedFrom);
                points[source].ForwardEdges.Clear();
                points[source].ConnectedFrom.Clear();
            }
        }
        if (remap.Count == 0) return false;

        foreach (var point in points)
        {
            foreach (var edge in point.ForwardEdges)
            {
                if (remap.TryGetValue(edge.EndIndex, out var mapped))
                {
                    edge.EndIndex = mapped.Point;
                    edge.FollowingEdgeIndex += mapped.EdgeOffset;
                }
            }
        }
        RecalculateReverseConnections();
        return true;
    }

    private void RemoveAllVeryShortEdges()
    {
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        {
            var edgeIndex = 0;
            while (edgeIndex < points[pointIndex].ForwardEdges.Count)
            {
                var edge = points[pointIndex].ForwardEdges[edgeIndex];
                var point = points[pointIndex].Position;
                if (edge.EndIndex != pointIndex || !point.IsNearTo(edge.Control1, CollisionCloseDistance)
                    || !edge.Control1.IsNearTo(edge.Control2, CollisionCloseDistance)
                    || !edge.Control2.IsNearTo(points[edge.EndIndex].Position, CollisionCloseDistance))
                {
                    edgeIndex++;
                    continue;
                }

                var previous = points[pointIndex].ConnectedFrom
                    .SelectMany(source => points[source].ForwardEdges.Select((candidate, index) => (source, candidate, index)))
                    .FirstOrDefault(item => item.candidate.EndIndex == pointIndex && item.candidate.FollowingEdgeIndex == edgeIndex);
                if (previous.candidate is null || (previous.source == pointIndex && previous.index == edgeIndex))
                {
                    edgeIndex++;
                    continue;
                }
                previous.candidate.EndIndex = edge.EndIndex;
                previous.candidate.FollowingEdgeIndex = edge.FollowingEdgeIndex;
                foreach (var source in points[pointIndex].ConnectedFrom.ToArray())
                    foreach (var incoming in points[source].ForwardEdges)
                        if (incoming.EndIndex == pointIndex && incoming.FollowingEdgeIndex > edgeIndex)
                            incoming.FollowingEdgeIndex--;
                points[pointIndex].ForwardEdges.RemoveAt(edgeIndex);
                RecalculateReverseConnections();
            }
        }
    }
}

/// <summary>Result of the pinned 0.3.1 collide-or-merge operation.</summary>
public sealed record GraphPathCollisionResult<TPoint, TLabel>(GraphPath<TPoint, TLabel> Graph, bool HadCollisions)
    where TPoint : ICoordinate2D<TPoint>
    where TLabel : struct;
