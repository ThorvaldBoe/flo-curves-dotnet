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

    [Fact]
    public void V031BoundsExposeReadOnlyCornersAndFactoryOperations()
    {
        var bounds = FloCurves.V0_3_1.Geometry.Bounds<Coord2>.FromPoints(
            [new Coord2(3d, 4d), new Coord2(-1d, 8d), new Coord2(5d, 2d)]);

        Assert.Equal(new Coord2(-1d, 2d), bounds.Min);
        Assert.Equal(new Coord2(5d, 8d), bounds.Max);
        Assert.False(bounds.IsEmpty);
        Assert.True(bounds.Overlaps(FloCurves.V0_3_1.Geometry.Bounds<Coord2>.FromMinMax(new(5d, 7d), new(6d, 9d))));
        Assert.Equal(new Coord2(-2d, 2d), bounds.UnionBounds(
            FloCurves.V0_3_1.Geometry.Bounds<Coord2>.FromMinMax(new(-2d, 3d), new(1d, 9d))).Min);
        Assert.True(FloCurves.V0_3_1.Geometry.Bounds<Coord2>.Empty.IsEmpty);

        var type = typeof(FloCurves.V0_3_1.Geometry.Bounds<Coord2>);
        Assert.Null(type.GetProperty(nameof(bounds.Min))!.SetMethod);
        Assert.Null(type.GetProperty(nameof(bounds.Max))!.SetMethod);
        Assert.True(type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute), inherit: false));

        Assert.NotNull(typeof(FloCurves.Geometry.Bounds<Coord2>).GetProperty("Min")!.SetMethod);
        Assert.NotNull(typeof(FloCurves.Geometry.Bounds<Coord2>).GetProperty("Max")!.SetMethod);
    }

    [Fact]
    public void V031BoundsTransformRetainsVersionedReadOnlyType()
    {
        var source = FloCurves.V0_3_1.Geometry.Bounds<Coord2>.FromMinMax(new(1d, 2d), new(3d, 5d));

        var transformed = FloCurves.V0_3_1.Geometry.BoundsOperations.TransformBoundingBoxAxisAligned(source,
            point => new Coord2(-point.Y, point.X));

        Assert.Equal(new Coord2(-5d, 1d), transformed.Min);
        Assert.Equal(new Coord2(-2d, 3d), transformed.Max);
        Assert.IsType<FloCurves.V0_3_1.Geometry.Bounds<Coord2>>(transformed);
        Assert.Null(typeof(FloCurves.V0_3_1.Geometry.Bounds<Coord2>).GetProperty(nameof(source.Min))!.SetMethod);
    }
}
