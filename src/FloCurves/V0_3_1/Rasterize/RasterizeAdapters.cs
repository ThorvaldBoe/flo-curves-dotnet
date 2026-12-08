using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

internal static class RasterizeAdapters
{
    internal static FloCurves.V0_8_0.Bezier.Path.BezierPath<TPoint> ToV080Path<TPoint>(
        FloCurves.V0_3_1.Bezier.Path.IBezierPath<TPoint> path)
        where TPoint : struct, FloCurves.Geometry.ICoordinate<TPoint>
        => FloCurves.V0_8_0.Bezier.Path.BezierPath<TPoint>.FromPoints(path.StartPoint,
            path.GetSegments().Select(segment => new FloCurves.V0_8_0.Bezier.Path.PathSegment<TPoint>(
                segment.Control1, segment.Control2, segment.EndPoint)));

    internal static FloCurves.V0_8_0.Vectorize.ContourSize ToV080(Vectorize.ContourSize size)
        => new(checked((nuint)size.Width), checked((nuint)size.Height));

    internal static Vectorize.ContourSize FromV080(FloCurves.V0_8_0.Vectorize.ContourSize size)
        => new(checked((int)size.Width), checked((int)size.Height));

    internal static FloCurves.V0_8_0.Vectorize.ContourPosition ToV080(Vectorize.ContourPosition position)
        => new(checked((nuint)position.X), checked((nuint)position.Y));

    internal static Vectorize.ContourPosition FromV080(FloCurves.V0_8_0.Vectorize.ContourPosition position)
        => new(checked((int)position.X), checked((int)position.Y));

    internal static IReadOnlyList<Vectorize.ContourEdge> FromV080(IEnumerable<FloCurves.V0_8_0.Vectorize.ContourEdge> edges)
        => edges.Select(edge => new Vectorize.ContourEdge(checked((int)edge.Value))).ToArray();

    internal static IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> ToV080(
        IEnumerable<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> intervals)
        => intervals.Select(interval => new FloCurves.V0_8_0.Geometry.Interval1D(interval.Start, interval.End)).ToArray();

    internal static IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> FromV080(
        IEnumerable<FloCurves.V0_8_0.Geometry.Interval1D> intervals)
        => intervals.Select(interval => new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(interval.Start, interval.End)).ToArray();

    internal static IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> FromV080(
        IEnumerable<FloCurves.V0_8_0.Geometry.IndexRange1D> intervals)
        => intervals.Select(interval => new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(
            (double)interval.Start, (double)interval.End)).ToArray();
}
