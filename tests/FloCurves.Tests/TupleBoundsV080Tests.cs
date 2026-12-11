using FloCurves;
using TupleBoundsV080 = FloCurves.V0_8_0.Geometry.TupleBounds<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class TupleBoundsV080Tests
{
    [Fact]
    public void TupleAdapterDirectlySupportsFactoriesEmptyUnionAndOverlap()
    {
        (Coord2 First, Coord2 Second) tuple = (new(3d, 5d), new(1d, 2d));
        var fromTuple = TupleBoundsV080.FromTuple(tuple);
        var bounds = TupleBoundsV080.FromPoints([new(1d, 2d), new(3d, 5d)]);
        var touching = TupleBoundsV080.FromMinMax(new(3d, 5d), new(6d, 9d));
        var separate = TupleBoundsV080.FromMinMax(new(7d, 7d), new(8d, 8d));

        Assert.Equal(tuple, fromTuple.ToTuple());
        Assert.Equal(new Coord2(1d, 2d), fromTuple.Min);
        Assert.Equal(new Coord2(3d, 5d), fromTuple.Max);
        Assert.Equal(fromTuple.Min, bounds.Min);
        Assert.Equal(fromTuple.Max, bounds.Max);
        Assert.True(bounds.Overlaps(touching));
        Assert.False(bounds.Overlaps(separate));
        Assert.Equal(new Coord2(6d, 9d), bounds.UnionBounds(touching).Max);
        Assert.True(TupleBoundsV080.Empty.IsEmpty);
        Assert.Equal(bounds, TupleBoundsV080.Empty.UnionBounds(bounds));
        Assert.True(TupleBoundsV080.FromPoints([]).IsEmpty);
    }

    [Fact]
    public void TupleBackedBoundsCanBeSelectedForGenericCurveResults()
    {
        var curve = FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(
            new(0d, 0d), (new(0d, 4d), new(4d, 4d)), new(4d, 0d));

        var bounds = curve.BoundingBox<TupleBoundsV080>();
        (Coord2 First, Coord2 Second) tuple = bounds;

        Assert.Equal(new Coord2(0d, 0d), bounds.Min);
        Assert.Equal(new Coord2(4d, 3d), bounds.Max);
        Assert.Equal((bounds.First, bounds.Second), tuple);
    }
}
