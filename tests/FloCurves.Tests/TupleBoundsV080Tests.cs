using FloCurves;
using TupleBoundsV080 = FloCurves.V0_8_0.Geometry.TupleBounds<FloCurves.Coord2>;

namespace FloCurves.Tests;

public class TupleBoundsV080Tests
{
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
