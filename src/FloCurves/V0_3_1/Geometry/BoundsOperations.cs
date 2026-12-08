using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Geometry;

/// <summary>Geometry operations exposed by flo_curves 0.3.1.</summary>
public static class BoundsOperations
{
    /// <summary>Transforms all four corners and returns the smallest axis-aligned bounds containing them.</summary>
    public static Bounds<TPoint> TransformBoundingBoxAxisAligned<TPoint>(Bounds<TPoint> source,
        Func<TPoint, TPoint> transformPoint) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TransformBoundingBoxAxisAligned<Bounds<TPoint>, TPoint>(source, transformPoint);

    /// <summary>Transforms any supported axis-aligned bounding-box type, preserving its concrete type.</summary>
    public static TBounds TransformBoundingBoxAxisAligned<TBounds, TPoint>(TBounds source,
        Func<TPoint, TPoint> transformPoint)
        where TBounds : IBoundingBox<TBounds, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FloCurves.Geometry.BoundsOperations.TransformBoundingBoxAxisAligned<TBounds, TPoint>(source, transformPoint);

    /// <summary>Transforms a pair of points interpreted as minimum and maximum bounds.</summary>
    public static (TPoint Min, TPoint Max) TransformBoundingBoxAxisAligned<TPoint>(
        (TPoint First, TPoint Second) source, Func<TPoint, TPoint> transformPoint)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var bounds = Bounds<TPoint>.FromMinMax(TPoint.FromSmallestComponents(source.First, source.Second),
            TPoint.FromBiggestComponents(source.First, source.Second));
        var transformed = TransformBoundingBoxAxisAligned<Bounds<TPoint>, TPoint>(bounds, transformPoint);
        return (transformed.Min, transformed.Max);
    }
}
