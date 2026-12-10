using FloCurves.V0_8_0.Bezier;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class CurveFlatnessV080Tests
{
    [Fact]
    public void LineSegmentCurveHasZeroFlatness()
    {
        var start = new Coord2(100d, 100d);
        var end = new Coord2(1234d, 5678d);
        var delta = end - start;
        var curve = Curve<Coord2>.FromPoints(
            start,
            (start + delta * 0.3333d, start + delta * 0.6666d),
            end);

        Assert.True(Math.Abs(curve.Flatness()) < 1e-6d);
    }

    [Fact]
    public void CubicWithControlsOnItsEndpointLineHasZeroFlatness()
    {
        var curve = Curve<Coord2>.FromPoints(
            new Coord2(100d, 100d),
            (new Coord2(100d, 100d), new Coord2(1234d, 5678d)),
            new Coord2(1234d, 5678d));

        Assert.True(Math.Abs(curve.Flatness()) < 1e-6d);
    }
}
