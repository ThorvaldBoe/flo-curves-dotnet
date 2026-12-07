using FloCurves.Geometry;

namespace FloCurves.Tests;

public class BoundsOperationsTests
{
    [Fact]
    public void AxisAlignedTransformReboundsAllFourCorners()
    {
        var source = new Bounds<Coord2>(new Coord2(1d, 2d), new Coord2(3d, 5d));

        var transformed = BoundsOperations.TransformBoundingBoxAxisAligned(source, point => new Coord2(-point.Y, point.X));

        Assert.Equal(new Coord2(-5d, 1d), transformed.Min);
        Assert.Equal(new Coord2(-2d, 3d), transformed.Max);
    }

    [Fact]
    public void AxisAlignedTransformPreservesRustFloatMinBehaviorForNanCorners()
    {
        var source = new Bounds<Coord2>(new Coord2(0d, 0d), new Coord2(1d, 1d));

        var transformed = BoundsOperations.TransformBoundingBoxAxisAligned(source,
            point => point == new Coord2(0d, 0d) ? new Coord2(double.NaN, double.NaN) : point);

        Assert.Equal(new Coord2(0d, 0d), transformed.Min);
        Assert.Equal(new Coord2(1d, 1d), transformed.Max);
    }
}
