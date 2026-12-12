using FloCurves.Geometry;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveLineIntersectionFixturesV080Tests
{
    private static Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
    {
        var delta = end - start;
        return Curve<Coord2>.FromPoints(start,
            (start + delta * (1d / 3d), start + delta * (2d / 3d)), end);
    }

    private static Curve<Coord2> CrossingLine()
        => LineCurve(new(10d, 0d), new(0d, 10d));

    [Fact]
    public void VerticalLineIntersectsPinnedStraightCurveAtCenter()
    {
        var hits = BezierAlgorithms.CurveIntersectsLine(CrossingLine(), (new(5d, 0d), new(5d, 10d)));
        var hit = Assert.Single(hits);
        Assert.True(hit.Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
    }

    [Fact]
    public void HorizontalLineIntersectsPinnedStraightCurveAtCenter()
    {
        var hits = BezierAlgorithms.CurveIntersectsLine(CrossingLine(), (new(0d, 5d), new(10d, 5d)));
        var hit = Assert.Single(hits);
        Assert.True(hit.Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
    }

    [Fact]
    public void ShortFiniteLineReturnsTheTwoPinnedCurveCrossings()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 2d), (new(0d, 20d), new(10d, -10d)), new(10d, 8d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new(0d, 6d), new(8d, 4.4d)));

        Assert.Equal(2, hits.Count);
        Assert.True(hits[0].Point.DistanceTo(new Coord2(0.260d, 5.948d)) < 0.01d);
        Assert.True(hits[1].Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
    }

    [Fact]
    public void PinnedLargeCollinearCurvesIntersectAtMatchingRayPositionsInBothOrders()
    {
        var first = Curve<Coord2>.FromPoints(new(522.6328510802869d, 613.7830260553299d),
            (new(516.1288877500185d, 581.0853943497335d), new(509.6251664511383d, 548.3889794180926d)),
            new(503.12144515225805d, 515.6925644864517d));
        var second = Curve<Coord2>.FromPoints(new(503.12144515225805d, 515.6925644864517d),
            (new(521.5936893465483d, 608.5588072325999d), new(540.0603929756934d, 701.3971956767845d)),
            new(558.5270966048384d, 794.2355841209692d));

        AssertCoincidentRayHits(first, second);
        AssertCoincidentRayHits(second, first);
    }

    [Fact]
    public void CloseToCircleIntersectionCountsStayWithinPinnedPerSegmentBounds()
    {
        var circleSegments = new Circle<Coord2>(new Coord2(2d, 2d), 2d).ToPath().ToCurves();
        Assert.Equal(4, circleSegments.Length);

        var closeToCircle = (new Coord2(0.2d, 1.1d), new Coord2(3.8d, 1.1d));
        var closeToCircleCurve = LineCurve(closeToCircle.Item1, closeToCircle.Item2);
        foreach (var segment in circleSegments)
        {
            Assert.True(BezierAlgorithms.CurveIntersectsRay(segment, closeToCircle).Count <= 1);
            Assert.True(BezierAlgorithms.CurveIntersectsCurveClip(segment, closeToCircleCurve, 0.01d).Count <= 1);
            Assert.True(BezierAlgorithms.CurveIntersectsCurveClip(closeToCircleCurve, segment, 0.01d).Count <= 1);
        }

        var justOutside = (new Coord2(3.8d, 1.1d), new Coord2(3.8d, 0.9d));
        var justOutsideCurve = LineCurve(justOutside.Item1, justOutside.Item2);
        foreach (var segment in circleSegments)
        {
            Assert.Empty(BezierAlgorithms.CurveIntersectsCurveClip(segment, justOutsideCurve, 0.01d));
            Assert.Empty(BezierAlgorithms.CurveIntersectsCurveClip(justOutsideCurve, segment, 0.01d));
        }
    }

    private static void AssertCoincidentRayHits(Curve<Coord2> curve, Curve<Coord2> rayCurve)
    {
        var hits = BezierAlgorithms.CurveIntersectsRay(curve, (rayCurve.StartPoint, rayCurve.EndPoint));
        Assert.Equal(2, hits.Count);
        foreach (var hit in hits)
        {
            var rayPoint = rayCurve.StartPoint + (rayCurve.EndPoint - rayCurve.StartPoint) * hit.LineT;
            Assert.InRange(hit.Point.DistanceTo(rayPoint), 0d, 0.01d);
        }
    }
}
