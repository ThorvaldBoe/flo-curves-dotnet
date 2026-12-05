using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class PointSolverV080Tests
{
    [Fact]
    public void SolvesMonotonicAndNonMonotonicScalarFixtures()
    {
        Assert.InRange(Math.Abs(BezierAlgorithms.SolveBasisForT(0d, 0.33d, 0.66d, 1d, 0.5d)[0] - 0.5d), 0d, 0.01d);
        var fixtures = new[] { (0d, 0.33d, 0.66d, 1d), (2d, 3d, 4d, 5d), (2d, -1d, 5d, 3d) };
        foreach (var (w1, w2, w3, w4) in fixtures)
        for (var index = 0; index <= 16; index++)
        {
            var point = w1 + index / 16d * (w4 - w1);
            foreach (var t in BezierAlgorithms.SolveBasisForT(w1, w2, w3, w4, point))
                Assert.InRange(Math.Abs(BezierAlgorithms.Basis(t, w1, w2, w3, w4) - point), 0d, 0.01d);
        }
    }

    [Fact]
    public void FindsParametersForCurvePointsAndRejectsDistantPoints()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 100d), (new Coord2(90d, 30d), new Coord2(40d, 140d)), new Coord2(220d, 220d));
        foreach (var expected in new[] { 0d, 0.1d, 0.2d, 0.3333d, 0.5d, 0.9d, 1d })
        {
            var solved = curve.TForPoint(curve.PointAtPos(expected));
            Assert.NotNull(solved);
            Assert.InRange(Math.Abs(solved!.Value - expected), 0d, 0.001d);
        }
        Assert.Null(curve.TForPoint(new Coord2(45d, 23d)));

        var firstLine = Curve<Coord2>.FromPoints(new(1d, 5d), (new(5d / 3d, 13d / 3d), new(7d / 3d, 11d / 3d)), new(3d, 3d));
        var secondLine = Curve<Coord2>.FromPoints(new(5d, 1d), (new(13d / 3d, 5d / 3d), new(11d / 3d, 7d / 3d)), new(3d, 3d));
        Assert.InRange(Math.Abs(firstLine.TForPoint(new(3d, 3d))!.Value - 1d), 0d, 0.01d);
        Assert.InRange(Math.Abs(secondLine.TForPoint(new(3d, 3d))!.Value - 1d), 0d, 0.01d);
    }

    [Fact]
    public void SolvesForThePinnedNearStartRoundedFragmentPoint()
    {
        var fragment = Curve<Coord2>.FromPoints(new(503.12144515225805, 515.6925644864517),
            (new(521.5881487814031, 608.5309529306364), new(540.0548524105482, 701.369341374821)),
            new(558.5270966048384, 794.2355841209692));
        var remaining = Curve<Coord2>.FromPoints(new(522.6328735351563, 613.7830200195313),
            (new(544.3945922851563, 609.47509765625), new(565.159912109375, 598.8888549804688)),
            new(582.0244140625, 582.0244140625));

        var parameter = fragment.TForPoint(remaining.StartPoint);
        Assert.NotNull(parameter);
        Assert.True(fragment.PointAtPos(parameter!.Value).DistanceTo(remaining.StartPoint) < 0.02d);
    }

    [Fact]
    public void OnlyAddsEndpointsForExactCoordinateMatches()
    {
        var roots = BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, -1e-10d);
        Assert.DoesNotContain(0d, roots);
        Assert.Contains(0d, BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, 0d));
    }
}
