using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>A value that may be absent, including when the wrapped type is a value type.</summary>
public readonly struct OptionalValue<T>
{
    private OptionalValue(T value) => (HasValue, Value) = (true, value);

    public bool HasValue { get; }
    public T Value { get; }

    public static OptionalValue<T> None => default;
    public static OptionalValue<T> Some(T value) => new(value);
}

/// <summary>Concave outline tracing and flood filling from flo_curves 0.8.0.</summary>
public static class PathConcaveFillAlgorithms
{
    private sealed class ConcaveHit<TItem>(TItem item, bool selfIntersection, int edgeIndex)
    {
        public TItem Item { get; } = item;
        public bool IsSelfIntersection { get; } = selfIntersection;
        public int EdgeIndex { get; } = edgeIndex;
        public static ConcaveHit<TItem> Edge(TItem item) => new(item, false, -1);
        public static ConcaveHit<TItem> Self(int index) => new(default!, true, index);
    }

    private sealed class LongEdge<TPoint>(TPoint start, TPoint end, int startIndex, int endIndex)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        public TPoint Start { get; set; } = start;
        public TPoint End { get; set; } = end;
        public int StartIndex { get; set; } = startIndex;
        public int EndIndex { get; set; } = endIndex;
        public bool RayCollided { get; set; }
    }

    /// <summary>Traces a concave outline, marking generated self-intersection hits with a null item.</summary>
    public static IReadOnlyList<RayCollision<TPoint, OptionalValue<TItem>>> TraceOutlineConcave<TPoint, TItem>(
        TPoint center, FillSettings settings, Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(castRay);
        var minEdgeLengthSquared = settings.Step * settings.Step * 16d;
        var selfIntersectionDistance = settings.Step;
        IEnumerable<RayCollision<TPoint, ConcaveHit<TItem>>> Cast(TPoint from, TPoint to)
            => castRay(from, to).Select(hit => new RayCollision<TPoint, ConcaveHit<TItem>>(
                hit.Position, ConcaveHit<TItem>.Edge(hit.What)));

        var edges = PathFillAlgorithms.TraceOutlineConvex(center, settings, Cast).ToList();
        if (edges.Count < 2) return Array.Empty<RayCollision<TPoint, OptionalValue<TItem>>>();
        var longEdges = FindLongEdges(edges, minEdgeLengthSquared);
        if (settings.MinGap is { } minGap) RemoveSmallGaps(center, edges, longEdges, minGap);

        var longEdgeIndex = 0;
        while (longEdgeIndex < longEdges.Count)
        {
            var nextEdge = longEdges[longEdgeIndex];
            if (!nextEdge.RayCollided)
            {
                var rayCenter = (nextEdge.Start + nextEdge.End) * 0.5d;
                var offset = nextEdge.Start - nextEdge.End;
                var lineAngle = Math.Atan2(offset.X, offset.Y);

                IEnumerable<RayCollision<TPoint, ConcaveHit<TItem>>> CastToEdges(TPoint from, TPoint to)
                {
                    var hits = Cast(from, to).ToList();
                    var rayLength = from.DistanceTo(to);
                    var rayDirection = (to - from) * (4d / rayLength);
                    for (var edgeIndex = 0; edgeIndex < longEdges.Count; edgeIndex++)
                    {
                        if (edgeIndex == longEdgeIndex) continue;
                        var edge = longEdges[edgeIndex];
                        if (LineOperations.TryLineRayIntersection(edge.Start, edge.End, from, to, out var intersection))
                        {
                            hits.Add(new(intersection + rayDirection * selfIntersectionDistance,
                                ConcaveHit<TItem>.Self(edgeIndex)));
                        }
                    }
                    return hits;
                }

                var newEdges = PathFillAlgorithms.TraceOutlineConvexPartial(rayCenter, settings,
                    lineAngle, lineAngle + Math.PI, CastToEdges).ToList();
                if (newEdges.Count > 2)
                {
                    newEdges.RemoveAt(0);
                    var insertAt = nextEdge.EndIndex;
                    foreach (var hit in newEdges)
                        if (hit.What.IsSelfIntersection && hit.What.EdgeIndex >= 0 && hit.What.EdgeIndex < longEdges.Count)
                            longEdges[hit.What.EdgeIndex].RayCollided = true;

                    var newLongEdges = FindLongEdges(newEdges, minEdgeLengthSquared);
                    newLongEdges.RemoveAll(edge => edge.EndIndex == 0);
                    if (settings.MinGap is { } gap) RemoveSmallGaps(center, newEdges, newLongEdges, gap);

                    var insertCount = newEdges.Count - 1;
                    edges.InsertRange(insertAt, newEdges.Take(insertCount));
                    foreach (var edge in longEdges)
                    {
                        if (edge.StartIndex >= insertAt) edge.StartIndex += insertCount;
                        if (edge.EndIndex >= insertAt) edge.EndIndex += insertCount;
                    }
                    foreach (var edge in newLongEdges)
                    {
                        edge.StartIndex += insertAt;
                        edge.EndIndex += insertAt;
                    }
                    longEdges.InsertRange(longEdgeIndex + 1, newLongEdges);
                }
            }
            longEdgeIndex++;
        }

        return edges.Select(hit => new RayCollision<TPoint, OptionalValue<TItem>>(hit.Position,
            hit.What.IsSelfIntersection ? OptionalValue<TItem>.None : OptionalValue<TItem>.Some(hit.What.Item))).ToArray();
    }

    /// <summary>Fits and removes interior overlaps from a concave ray-traced region.</summary>
    public static IReadOnlyList<BezierPath<TPoint>>? FloodFillConcave<TPoint, TItem>(TPoint center,
        FillSettings settings, Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = FloodFillConcave<BezierPath<TPoint>, TPoint, TItem>(center, settings, castRay);
        return result.HasValue ? result.Value : null;
    }

    /// <summary>Fits the traced concave outline into caller-selected path types.</summary>
    public static OptionalValue<IReadOnlyList<TPath>> FloodFillConcave<TPath, TPoint, TItem>(TPoint center,
        FillSettings settings, Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var outline = TraceOutlineConcave(center, settings, castRay);
        var curves = CurveFitting.FitCurveLoop(outline.Select(hit => hit.Position).ToArray(), settings.FitError);
        if (curves is not { Count: > 0 }) return OptionalValue<IReadOnlyList<TPath>>.None;
        var overlapPath = BezierPath<TPoint>.FromConnectedCurves(curves);
        var paths = PathBooleanOperations.PathRemoveInteriorPoints([overlapPath], 0.01d)
            .Select(path => TPath.FromPoints(path.StartPoint, path.Segments)).ToArray();
        return OptionalValue<IReadOnlyList<TPath>>.Some(paths);
    }

    private static List<LongEdge<TPoint>> FindLongEdges<TPoint, TItem>(
        IReadOnlyList<RayCollision<TPoint, TItem>> edges, double minimumLengthSquared)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = new List<LongEdge<TPoint>>();
        for (var index = 0; index < edges.Count; index++)
        {
            var previous = index == 0 ? edges.Count - 1 : index - 1;
            var start = edges[previous].Position;
            var end = edges[index].Position;
            var delta = start - end;
            if (delta.Dot(delta) >= minimumLengthSquared)
                result.Add(new(start, end, previous, index));
        }
        return result;
    }

    private static bool IsMovingOutwards<TPoint>(TPoint center, TPoint from, TPoint to)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => new Line<TPoint>(center, from).PosForPoint(to) > 1d;

    private static void RemoveSmallGaps<TPoint, TItem>(TPoint center,
        List<RayCollision<TPoint, TItem>> edges, List<LongEdge<TPoint>> longEdges, double minimumGap)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var minimumGapSquared = minimumGap * minimumGap;
        var remove = new HashSet<int>();
        for (var firstIndex = 0; firstIndex < longEdges.Count; firstIndex++)
        {
            var secondIndex = firstIndex < longEdges.Count - 1 ? firstIndex + 1 : 0;
            var first = longEdges[firstIndex];
            var second = longEdges[secondIndex];
            if (!IsMovingOutwards(center, first.Start, first.End) || IsMovingOutwards(center, second.Start, second.End)) continue;
            var gap = second.End - first.Start;
            if (!(gap.Dot(gap) <= minimumGapSquared)) continue;

            var edgeIndex = first.EndIndex;
            while (edgeIndex != second.EndIndex)
            {
                var edgeRayStart = center;
                var edgeRayEnd = edges[edgeIndex].Position;
                if (LineOperations.TryLineRayIntersection(edgeRayStart, edgeRayEnd,
                        first.Start, second.End, out var intersection))
                    edges[edgeIndex] = edges[edgeIndex] with { Position = intersection };
                edgeIndex = (edgeIndex + 1) % edges.Count;
            }
            remove.Add(firstIndex);
            remove.Add(secondIndex);
        }
        foreach (var index in remove.OrderDescending()) longEdges.RemoveAt(index);
    }
}
