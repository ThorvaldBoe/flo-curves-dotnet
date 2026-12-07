using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveIntersectionRootFixturesV031Tests
{
    private static Curve<Coord2> SensitiveCurve()
        => Curve<Coord2>.FromPoints(new(0.5857864376269051d, 0.5857864376269049d),
            (new(0.488017920077567d, 0.683554955176243d), new(0.40248767198507907d, 0.7889273585090868d)),
            new(0.3291956933494412d, 0.899999999999999d));

    private static Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
    {
        var delta = end - start;
        return Curve<Coord2>.FromPoints(start,
            (start + delta * (1d / 3d), start + delta * (2d / 3d)), end);
    }

    [Theory]
    [InlineData(0.3853378796624052d, 0.7560017173290998d, 0.385337879662404d, 1.0999999999999999d)]
    [InlineData(0.3854378796624052d, 0.7560017173290998d, 0.385337879662404d, 1.0999999999999999d)]
    [InlineData(0.395337879662404d, 0.7560017173290998d, 0.395337879662404d, 1.0999999999999999d)]
    [InlineData(0.7560017173290998d, 0.8192109187049827d, 1.0999999999999999d, 0.8192109187049827d)]
    [InlineData(0.38541950989400653d, 0.7560017173290998d, 0.38541950989400653d, 1.0999999999999999d)]
    public void PinnedNearVerticalAndHorizontalRaysFindOneCurveHit(double x1, double y1, double x2, double y2)
        => Assert.Single(BezierAlgorithms.CurveIntersectsRay(SensitiveCurve(), (new Coord2(x1, y1), new Coord2(x2, y2))));

    [Fact]
    public void ClippingRayVersionFindsThePinnedSensitiveCurveHit()
    {
        var x = 0.3853378796624052d;
        var hits = BezierAlgorithms.CurveIntersectsCurveClip(SensitiveCurve(), LineCurve(new(x, 0d), new(x, 10d)), 0.01d);
        Assert.Single(hits);
    }

    [Theory]
    [InlineData(-0.000000000000000040410628481035d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    [InlineData(-0d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    [InlineData(-0.0000000002d, 0.0126298310280606d, -0.100896606408756d, 0.0689539597036461d)]
    public void BernsteinSolverRetainsPinnedNearRootForSmallCubicCoefficient(double a, double b, double c, double d)
    {
        const double expectedRoot = 0.754710877053d;
        Assert.True(Math.Abs(((a * expectedRoot + b) * expectedRoot + c) * expectedRoot + d) < 0.001d);

        var roots = BezierAlgorithms.SolveBasisForT(d, d + c / 3d,
            d + (2d * c / 3d) + b / 3d, d + c + b + a, 0d);
        Assert.Contains(roots, root => Math.Abs(root - expectedRoot) < 0.01d);
    }
}
