using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveLineIntersectionV031Tests
{
    [Fact]
    public void FindsCrossingOfTwoLineCurves()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 0d), (new Coord2(20d / 3d, 10d / 3d), new Coord2(10d / 3d, 20d / 3d)), new Coord2(0d, 10d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(0d, 0d), new Coord2(10d, 10d)));
        Assert.Single(hits);
        Assert.InRange(hits[0].CurveT, 0d, 1d);
        Assert.InRange(hits[0].LineT, 0d, 1d);
        Assert.True(curve.PointAtPos(hits[0].CurveT).DistanceTo(new Coord2(5d, 5d)) < 0.01d);
    }

    [Fact]
    public void FindsVerticalAndHorizontalLineCrossingsAtThePinnedPoint()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 0d),
            (new Coord2(20d / 3d, 10d / 3d), new Coord2(10d / 3d, 20d / 3d)), new Coord2(0d, 10d));

        foreach (var line in new[]
        {
            (new Coord2(5d, 0d), new Coord2(5d, 10d)),
            (new Coord2(0d, 5d), new Coord2(10d, 5d))
        })
        {
            var hit = Assert.Single(BezierAlgorithms.CurveIntersectsLine(curve, line));
            Assert.InRange(hit.CurveT, 0d, 1d);
            Assert.InRange(hit.LineT, 0d, 1d);
            Assert.True(curve.PointAtPos(hit.CurveT).DistanceTo(new Coord2(5d, 5d)) < 0.01d);
        }
    }

    [Fact]
    public void RayCanHitOutsideTheFiniteLineAndRejectsADegenerateLine()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 0d), (new Coord2(20d / 3d, 10d / 3d), new Coord2(10d / 3d, 20d / 3d)), new Coord2(0d, 10d));
        var line = (new Coord2(0d, 0d), new Coord2(-10d, -10d));
        Assert.Empty(BezierAlgorithms.CurveIntersectsLine(curve, line));
        var rayHits = BezierAlgorithms.CurveIntersectsRay(curve, line);
        Assert.Single(rayHits);
        Assert.InRange(rayHits[0].CurveT, 0d, 1d);
        Assert.True(curve.PointAtPos(rayHits[0].CurveT).DistanceTo(new Coord2(5d, 5d)) < 0.01d);
        Assert.Empty(BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(4d, 4d), new Coord2(4d, 4d))));
        Assert.Empty(BezierAlgorithms.CurveIntersectsRay(curve, (new Coord2(4d, 4d), new Coord2(4d, 4d))));
    }

    [Fact]
    public void FindsThreeIntersectionsAndCollinearEndpoints()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 2d), (new Coord2(0d, 20d), new Coord2(10d, -10d)), new Coord2(10d, 8d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(0d, 6d), new Coord2(10d, 4d)));
        Assert.Equal(3, hits.Count);
        var expectedPoints = new[]
        {
            new Coord2(0.260d, 5.948d), new Coord2(5d, 5d), new Coord2(9.740d, 4.052d)
        };
        for (var index = 0; index < hits.Count; index++)
        {
            Assert.InRange(hits[index].CurveT, 0d, 1d);
            Assert.True(curve.PointAtPos(hits[index].CurveT).DistanceTo(expectedPoints[index]) < 0.01d);
        }

        var collinear = Curve<Coord2>.FromPoints(new Coord2(4d, 2d), (new Coord2(16d / 3d, 8d / 3d), new Coord2(20d / 3d, 10d / 3d)), new Coord2(8d, 4d));
        var rayHits = BezierAlgorithms.CurveIntersectsRay(collinear, (new Coord2(0d, 0d), new Coord2(2d, 1d)));
        Assert.Equal(2, rayHits.Count);
        Assert.True(rayHits[0].CurveT < 0.001d);
        Assert.True(Math.Abs(rayHits[1].CurveT - 1d) < 0.001d);
        Assert.True(rayHits[0].Point.DistanceTo(new Coord2(4d, 2d)) < 0.01d);
        Assert.True(rayHits[1].Point.DistanceTo(new Coord2(8d, 4d)) < 0.01d);
        Assert.True(collinear.PointAtPos(rayHits[0].CurveT).DistanceTo(new Coord2(4d, 2d)) < 0.01d);
        Assert.True(collinear.PointAtPos(rayHits[1].CurveT).DistanceTo(new Coord2(8d, 4d)) < 0.01d);
    }

    [Fact]
    public void ShortFiniteLineFindsOnlyItsTwoPinnedCurveIntersections()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 2d),
            (new Coord2(0d, 20d), new Coord2(10d, -10d)), new Coord2(10d, 8d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(0d, 6d), new Coord2(8d, 4.4d)));

        Assert.Equal(2, hits.Count);
        var expectedPoints = new[] { new Coord2(0.260d, 5.948d), new Coord2(5d, 5d) };
        for (var index = 0; index < hits.Count; index++)
        {
            Assert.InRange(hits[index].CurveT, 0d, 1d);
            Assert.True(curve.PointAtPos(hits[index].CurveT).DistanceTo(expectedPoints[index]) < 0.01d);
        }
    }

    [Fact]
    public void LineCurvesIntersectAtPinnedStartAndEndParameters()
    {
        static Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
        {
            var delta = end - start;
            return Curve<Coord2>.FromPoints(start,
                (start + delta * (1d / 3d), start + delta * (2d / 3d)), end);
        }

        var cases = new[]
        {
            (LineStart: new Coord2(4d, 4d), LineEnd: new Coord2(5d, 8d), CurveStart: new Coord2(4d, 4d), CurveEnd: new Coord2(8d, 5d), ExpectedT: 0d),
            (LineStart: new Coord2(5d, 8d), LineEnd: new Coord2(4d, 4d), CurveStart: new Coord2(8d, 5d), CurveEnd: new Coord2(4d, 4d), ExpectedT: 1d),
            (LineStart: new Coord2(4d, 4d), LineEnd: new Coord2(5d, 8d), CurveStart: new Coord2(8d, 5d), CurveEnd: new Coord2(4d, 4d), ExpectedT: 1d)
        };

        foreach (var fixture in cases)
        {
            var curve = LineCurve(fixture.CurveStart, fixture.CurveEnd);
            var hit = Assert.Single(BezierAlgorithms.CurveIntersectsLine(
                curve, (fixture.LineStart, fixture.LineEnd)));
            if (fixture.ExpectedT == 0d)
                Assert.True(hit.CurveT < 0.01d);
            else
                Assert.True(hit.CurveT > 0.99d);
            Assert.True(curve.PointAtPos(hit.CurveT).DistanceTo(new Coord2(4d, 4d)) < 0.01d);
        }
    }

    [Fact]
    public void CollinearRayFindsEndpointsForBacktrackingAndReversedCurves()
    {
        var ray = (new Coord2(0d, 0d), new Coord2(2d, 1d));
        var backtracking = Curve<Coord2>.FromPoints(new Coord2(4d, 2d),
            (new Coord2(2d, 1d), new Coord2(10d, 5d)), new Coord2(8d, 4d));
        var reversed = Curve<Coord2>.FromPoints(new Coord2(8d, 4d),
            (new Coord2(20d / 3d, 10d / 3d), new Coord2(16d / 3d, 8d / 3d)), new Coord2(4d, 2d));

        foreach (var (curve, first, last, absoluteFirstParameter) in new[]
        {
            (backtracking, new Coord2(4d, 2d), new Coord2(8d, 4d), false),
            (reversed, new Coord2(8d, 4d), new Coord2(4d, 2d), true)
        })
        {
            var hits = BezierAlgorithms.CurveIntersectsRay(curve, ray);
            Assert.Equal(2, hits.Count);
            if (absoluteFirstParameter)
                Assert.True(Math.Abs(hits[0].CurveT) < 0.001d);
            else
                Assert.True(hits[0].CurveT < 0.001d);
            Assert.True(Math.Abs(hits[1].CurveT - 1d) < 0.001d);
            Assert.True(hits[0].Point.DistanceTo(first) < 0.01d);
            Assert.True(hits[1].Point.DistanceTo(last) < 0.01d);
            Assert.True(curve.PointAtPos(hits[0].CurveT).DistanceTo(first) < 0.01d);
            Assert.True(curve.PointAtPos(hits[1].CurveT).DistanceTo(last) < 0.01d);
        }
    }

    [Fact]
    public void DoesNotApplyTheLarger080EndpointSlop()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0.0005d), (new Coord2(0.3d, 0.1d), new Coord2(0.7d, 0.1d)), new Coord2(1d, 0.1d));
        Assert.Empty(BezierAlgorithms.CurveIntersectsRay(curve, (new Coord2(-1d, 0d), new Coord2(2d, 0d))));
    }
}
