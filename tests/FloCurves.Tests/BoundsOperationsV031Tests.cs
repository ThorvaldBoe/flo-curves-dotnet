using FloCurves.Geometry;
using BezierAlgorithmsV031 = FloCurves.V0_3_1.Bezier.BezierAlgorithms;
using BoundsOperationsV031 = FloCurves.V0_3_1.Geometry.BoundsOperations;

namespace FloCurves.Tests;

public class BoundsOperationsV031Tests
{
    [Fact]
    public void CubicBoundingBoxPreservesCallerSelectedBoundingBoxType()
    {
        var start = new Coord2(0d, 0d);
        var control1 = new Coord2(0d, 10d);
        var control2 = new Coord2(10d, 10d);
        var end = new Coord2(10d, 0d);

        var tuple = BezierAlgorithmsV031.BoundingBox4(start, control1, control2, end);
        var custom = BezierAlgorithmsV031.BoundingBox4<CustomBounds<Coord2>, Coord2>(
            start, control1, control2, end);

        Assert.Equal(tuple.Min, custom.Min);
        Assert.Equal(tuple.Max, custom.Max);
    }

    [Fact]
    public void AxisAlignedTransformPreservesCustomBoundingBoxType()
    {
        var source = new CustomBounds<Coord2>(new(1d, 2d), new(3d, 5d));

        var transformed = BoundsOperationsV031.TransformBoundingBoxAxisAligned<CustomBounds<Coord2>, Coord2>(
            source, point => new Coord2(-point.Y, point.X));

        Assert.Equal(new CustomBounds<Coord2>(new(-5d, 1d), new(-2d, 3d)), transformed);
    }

    [Fact]
    public void AxisAlignedTransformSupportsTupleBoundingBoxes()
    {
        var source = (new Coord2(3d, 5d), new Coord2(1d, 2d));

        var transformed = BoundsOperationsV031.TransformBoundingBoxAxisAligned(source,
            (Coord2 point) => new Coord2(-point.Y, point.X));

        Assert.Equal((new Coord2(-5d, 1d), new Coord2(-2d, 3d)), transformed);
    }

    private readonly record struct CustomBounds<TPoint>(TPoint Min, TPoint Max)
        : IBoundingBox<CustomBounds<TPoint>, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        public static CustomBounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);
    }
}
