namespace FloCurves.Geometry;

/// <summary>Operations on axis-aligned bounds.</summary>
public static class BoundsOperations
{
    /// <summary>Transforms all four corners and returns the smallest axis-aligned bounds containing them.</summary>
    internal static TBounds TransformBoundingBoxAxisAligned<TBounds, TPoint>(TBounds source, Func<TPoint, TPoint> transformPoint)
        where TBounds : IBoundingBox<TBounds, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(transformPoint);
        var min = source.Min;
        var max = source.Max;
        var corners = new[]
        {
            transformPoint(min),
            transformPoint(TPoint.FromComponents(stackalloc double[2] { min.X, max.Y })),
            transformPoint(max),
            transformPoint(TPoint.FromComponents(stackalloc double[2] { max.X, min.Y }))
        };

        var minX = corners[0].X;
        var minY = corners[0].Y;
        var maxX = corners[0].X;
        var maxY = corners[0].Y;
        for (var index = 1; index < corners.Length; index++)
        {
            minX = FloCurves.Internal.RustFloatMath.Min(minX, corners[index].X);
            minY = FloCurves.Internal.RustFloatMath.Min(minY, corners[index].Y);
            maxX = FloCurves.Internal.RustFloatMath.Max(maxX, corners[index].X);
            maxY = FloCurves.Internal.RustFloatMath.Max(maxY, corners[index].Y);
        }

        return TBounds.FromMinMax(
            TPoint.FromComponents(stackalloc double[2] { minX, minY }),
            TPoint.FromComponents(stackalloc double[2] { maxX, maxY }));
    }

    internal static Bounds<TPoint> TransformBoundingBoxAxisAligned<TPoint>(Bounds<TPoint> source, Func<TPoint, TPoint> transformPoint)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TransformBoundingBoxAxisAligned<Bounds<TPoint>, TPoint>(source, transformPoint);
}
