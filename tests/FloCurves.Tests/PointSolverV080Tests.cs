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
    }

    [Fact]
    public void OnlyAddsEndpointsForExactCoordinateMatches()
    {
        var roots = BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, -1e-10d);
        Assert.DoesNotContain(0d, roots);
        Assert.Contains(0d, BezierAlgorithms.SolveBasisForT(0d, 0d, 0d, 1d, 0d));
    }
}
