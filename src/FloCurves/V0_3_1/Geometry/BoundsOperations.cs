using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Geometry;

/// <summary>Geometry operations exposed by flo_curves 0.3.1.</summary>
public static class BoundsOperations
{
    /// <summary>Transforms all four corners and returns the smallest axis-aligned bounds containing them.</summary>
    public static Bounds<TPoint> TransformBoundingBoxAxisAligned<TPoint>(Bounds<TPoint> source,
        Func<TPoint, TPoint> transformPoint) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FloCurves.Geometry.BoundsOperations.TransformBoundingBoxAxisAligned(source, transformPoint);
}
