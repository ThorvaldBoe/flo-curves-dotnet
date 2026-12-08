using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;
using Coord1 = FloCurves.Supplemental.V0_8_0.Geometry.Coord1;

namespace FloCurves.Tests;

public class BoundsTests
{
    [Fact]
    public void BoundsForPointsFindsComponentwiseExtremaAndEmptyUsesOrigin()
    {
        var bounds = Bounds<Coord2>.FromPoints(new[]
        {
            new Coord2(30d, 30d), new Coord2(60d, 40d), new Coord2(45d, 70d), new Coord2(10d, 35d)
        });
        Assert.Equal(new Coord2(10d, 30d), bounds.Min);
        Assert.Equal(new Coord2(60d, 70d), bounds.Max);
        Assert.Equal(Bounds<Coord2>.Empty, Bounds<Coord2>.FromPoints(Array.Empty<Coord2>()));
    }

    [Fact]
    public void CornerConstructionAndOverlapAreInclusive()
    {
        var first = Bounds<Coord2>.FromCorners(new(30d, 30d), new(60d, 40d));
        var reversed = Bounds<Coord2>.FromCorners(new(60d, 40d), new(30d, 30d));
        var touching = Bounds<Coord2>.FromCorners(new(20d, 25d), new(30d, 30d));
        var separate = Bounds<Coord2>.FromCorners(new(61d, 41d), new(70d, 50d));
        Assert.Equal(first, reversed);
        Assert.True(first.Overlaps(touching));
        Assert.False(first.Overlaps(separate));
        Assert.True(first.Overlaps(first));
    }

    [Fact]
    public void UnionUsesTheFullCoordinateDimension()
    {
        var oneA = Bounds<Coord1>.FromMinMax(new(1d), new(3d));
        var oneB = Bounds<Coord1>.FromMinMax(new(2d), new(5d));
        Assert.Equal(new Bounds<Coord1>(new(1d), new(5d)), oneA.UnionBounds(oneB));

        var threeA = Bounds<Coord3>.FromMinMax(new(1d, 4d, 2d), new(3d, 5d, 7d));
        var threeB = Bounds<Coord3>.FromMinMax(new(0d, 3d, 6d), new(4d, 8d, 9d));
        Assert.Equal(new Bounds<Coord3>(new(0d, 3d, 2d), new(4d, 8d, 9d)), threeA.UnionBounds(threeB));
        Assert.True(threeA.Overlaps(threeB));
    }

    [Fact]
    public void EmptyBoundsUnionReturnsTheNonemptyInput()
    {
        var bounds = Bounds<Coord2>.FromMinMax(new(3d, 4d), new(8d, 10d));
        Assert.Equal(bounds, Bounds<Coord2>.Empty.UnionBounds(bounds));
        Assert.Equal(bounds, bounds.UnionBounds(Bounds<Coord2>.Empty));
    }
}
