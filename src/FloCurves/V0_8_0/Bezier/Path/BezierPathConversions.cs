using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Generic conversions for any path implementation at the 0.8.0 baseline.</summary>
public static class BezierPathConversions
{
    public static IEnumerable<TCurve> ToCurves<TPoint, TCurve>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate<TPoint>
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
    {
        var start = path.StartPoint;
        foreach (var segment in path.GetSegments())
        {
            yield return TCurve.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
            start = segment.EndPoint;
        }
    }

    internal static TBounds BoundingBox<TPoint, TBounds>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate<TPoint>
        where TBounds : IBoundingBox<TBounds, TPoint>
        => AggregateBounds<TPoint, TBounds>(path, fast: false);

    internal static TBounds FastBoundingBox<TPoint, TBounds>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate<TPoint>
        where TBounds : IBoundingBox<TBounds, TPoint>
        => AggregateBounds<TPoint, TBounds>(path, fast: true);

    private static TBounds AggregateBounds<TPoint, TBounds>(IBezierPath<TPoint> path, bool fast)
        where TPoint : struct, ICoordinate<TPoint>
        where TBounds : IBoundingBox<TBounds, TPoint>
    {
        using var curves = ToCurves<TPoint, Curve<TPoint>>(path).GetEnumerator();
        if (!curves.MoveNext())
            return TBounds.FromMinMax(TPoint.Origin, TPoint.Origin);

        var bounds = fast ? curves.Current.FastBoundingBox<TBounds>() : curves.Current.BoundingBox<TBounds>();
        while (curves.MoveNext())
        {
            var next = fast ? curves.Current.FastBoundingBox<TBounds>() : curves.Current.BoundingBox<TBounds>();
            bounds = bounds.UnionBounds(next);
        }
        return bounds;
    }
}
