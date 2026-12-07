using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveRayIntersectionFixturesV080Tests
{
    private static Curve<Coord2> SensitiveCurve()
        => Curve<Coord2>.FromPoints(new(0.5857864376269051d, 0.5857864376269049d),
            (new(0.488017920077567d, 0.683554955176243d), new(0.40248767198507907d, 0.7889273585090868d)),
            new(0.3291956933494412d, 0.899999999999999d));

    private static Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
    {
        var delta = end - start;
        return Curve<Coord2>.FromPoints(start, (start + delta * (1d / 3d), start + delta * (2d / 3d)), end);
    }

    [Theory]
    [InlineData(0.3853378796624052d, 0.7560017173290998d, 0.385337879662404d, 1.0999999999999999d)]
    [InlineData(0.3854378796624052d, 0.7560017173290998d, 0.385337879662404d, 1.0999999999999999d)]
    [InlineData(0.395337879662404d, 0.7560017173290998d, 0.395337879662404d, 1.0999999999999999d)]
    [InlineData(0.7560017173290998d, 0.8192109187049827d, 1.0999999999999999d, 0.8192109187049827d)]
    [InlineData(0.38541950989400653d, 0.7560017173290998d, 0.38541950989400653d, 1.0999999999999999d)]
    public void PinnedNearVerticalAndHorizontalRaysFindOneCurveHit(double x1, double y1, double x2, double y2)
    {
        var hits = BezierAlgorithms.CurveIntersectsRay(SensitiveCurve(), (new(x1, y1), new(x2, y2)));
        Assert.Single(hits);
    }

    [Fact]
    public void ClippingRayVersionFindsTheSamePinnedSensitiveCurveHit()
    {
        var x = 0.3853378796624052d;
        var rayCurve = LineCurve(new(x, 0d), new(x, 10d));
        var hits = BezierAlgorithms.CurveIntersectsCurveClip(SensitiveCurve(), rayCurve, 0.01d);
        Assert.Single(hits);
    }

    [Fact]
    public void CollinearRayReturnsBothEndpointsWithBacktrackingControlsAndReversedDirection()
    {
        var ray = (new Coord2(0d, 0d), new Coord2(2d, 1d));
        var backtracking = Curve<Coord2>.FromPoints(new(4d, 2d), (new(2d, 1d), new(10d, 5d)), new(8d, 4d));
        var reversed = LineCurve(new(8d, 4d), new(4d, 2d));

        AssertEndpointHits(backtracking, ray, new(4d, 2d), new(8d, 4d));
        AssertEndpointHits(reversed, ray, new(8d, 4d), new(4d, 2d));
    }

    [Fact]
    public void LineCurvesIntersectAtThePinnedStartAndEndParameters()
    {
        var cases = new[]
        {
            (LineStart: new Coord2(4d, 4d), LineEnd: new Coord2(5d, 8d), CurveStart: new Coord2(4d, 4d), CurveEnd: new Coord2(8d, 5d), ExpectedT: 0d),
            (LineStart: new Coord2(5d, 8d), LineEnd: new Coord2(4d, 4d), CurveStart: new Coord2(8d, 5d), CurveEnd: new Coord2(4d, 4d), ExpectedT: 1d),
            (LineStart: new Coord2(4d, 4d), LineEnd: new Coord2(5d, 8d), CurveStart: new Coord2(8d, 5d), CurveEnd: new Coord2(4d, 4d), ExpectedT: 1d)
        };

        foreach (var fixture in cases)
        {
            var hits = BezierAlgorithms.CurveIntersectsLine(LineCurve(fixture.CurveStart, fixture.CurveEnd),
                (fixture.LineStart, fixture.LineEnd));
            var hit = Assert.Single(hits);
            Assert.InRange(Math.Abs(hit.CurveT - fixture.ExpectedT), 0d, 0.01d);
            Assert.InRange(hit.Point.DistanceTo(new Coord2(4d, 4d)), 0d, 0.01d);
        }
    }

    private static void AssertEndpointHits(Curve<Coord2> curve, (Coord2 Start, Coord2 End) ray, Coord2 first, Coord2 last)
    {
        var hits = BezierAlgorithms.CurveIntersectsRay(curve, ray);
        Assert.Equal(2, hits.Count);
        Assert.InRange(Math.Abs(hits[0].CurveT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[1].CurveT - 1d), 0d, 0.001d);
        Assert.InRange(hits[0].Point.DistanceTo(first), 0d, 0.01d);
        Assert.InRange(hits[1].Point.DistanceTo(last), 0d, 0.01d);
    }
}
