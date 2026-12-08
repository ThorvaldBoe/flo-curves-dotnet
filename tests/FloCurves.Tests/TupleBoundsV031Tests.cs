using FloCurves.Geometry;
using BoundsOperationsV031 = FloCurves.V0_3_1.Geometry.BoundsOperations;
using TupleBoundsV031 = FloCurves.V0_3_1.Geometry.TupleBounds<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class TupleBoundsV031Tests
{
    [Fact]
    public void TupleBackedBoundsNormalizeCornersAndPreserveTheStoredPair()
    {
        (Coord2 First, Coord2 Second) tuple = (new(3d, 5d), new(1d, 2d));
        TupleBoundsV031 bounds = tuple;

        Assert.Equal(new Coord2(1d, 2d), bounds.Min);
        Assert.Equal(new Coord2(3d, 5d), bounds.Max);
        Assert.Equal(tuple, bounds.ToTuple());
        Assert.Equal(tuple, ((Coord2 First, Coord2 Second))bounds);
    }

    [Fact]
    public void TupleBackedBoundsSupportEmptyUnionOverlapAndPointFactories()
    {
        var bounds = TupleBoundsV031.FromPoints([new(1d, 2d), new(3d, 5d)]);
        var touching = TupleBoundsV031.FromMinMax(new(3d, 5d), new(6d, 9d));
        var separate = TupleBoundsV031.FromMinMax(new(7d, 7d), new(8d, 8d));

        Assert.Equal(new Coord2(1d, 2d), bounds.Min);
        Assert.Equal(new Coord2(3d, 5d), bounds.Max);
        Assert.True(bounds.Overlaps(touching));
        Assert.False(bounds.Overlaps(separate));
        Assert.Equal(new Coord2(6d, 9d), bounds.UnionBounds(touching).Max);
        Assert.True(TupleBoundsV031.Empty.IsEmpty);
        Assert.Equal(bounds, TupleBoundsV031.Empty.UnionBounds(bounds));
        Assert.True(TupleBoundsV031.FromPoints([]).IsEmpty);
    }

    [Fact]
    public void CurvesCanReturnTupleBackedBoundsThroughTheGenericContract()
    {
        var curve = FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(
            new(0d, 0d), (new(0d, 4d), new(4d, 4d)), new(4d, 0d));

        var bounds = curve.BoundingBox<TupleBoundsV031>();
        var transformed = BoundsOperationsV031.TransformBoundingBoxAxisAligned<TupleBoundsV031, Coord2>(
            bounds, point => new(-point.Y, point.X));

        Assert.Equal(new Coord2(0d, 0d), bounds.Min);
        Assert.Equal(new Coord2(4d, 3d), bounds.Max);
        Assert.Equal(new Coord2(-3d, 0d), transformed.Min);
        Assert.Equal(new Coord2(0d, 4d), transformed.Max);
    }
}
