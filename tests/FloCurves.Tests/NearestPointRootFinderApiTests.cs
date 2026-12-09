using BezierAlgorithms080 = FloCurves.V0_8_0.Bezier.BezierAlgorithms;
using Coord2_080 = FloCurves.Coord2;

namespace FloCurves.Tests;

public class NearestPointRootFinderApiTests
{
    [Fact]
    public void Version080RootFinderEntryPointMatchesDefaultNearestPoint()
    {
        var curve = FloCurves.V0_8_0.Bezier.Curve<Coord2_080>.FromPoints(
            new Coord2_080(0d, 0d), (new Coord2_080(1d, 3d), new Coord2_080(4d, -2d)), new Coord2_080(6d, 1d));
        var point = new Coord2_080(2d, 1d);

        Assert.Equal(BezierAlgorithms080.NearestPointOnCurve(curve, point),
            BezierAlgorithms080.NearestPointOnCurveBezierRootFinder(curve, point));
    }

    [Fact]
    public void RootFinderHandlesAnInteriorTripleStationaryPoint()
    {
        var curve = FloCurves.V0_8_0.Bezier.Curve<Coord2_080>.FromPoints(
            new Coord2_080(0.25d, 0d), (new Coord2_080(-1d / 12d, 0d), new Coord2_080(-1d / 12d, 0d)),
            new Coord2_080(0.25d, 0d));
        var query = new Coord2_080(0d, 0d);

        var t = BezierAlgorithms080.NearestPointOnCurveBezierRootFinder(curve, query);

        Assert.Equal(0.5d, t, precision: 12);
        Assert.Equal(new Coord2_080(0d, 0d), curve.PointAtPos(t));
    }
}
