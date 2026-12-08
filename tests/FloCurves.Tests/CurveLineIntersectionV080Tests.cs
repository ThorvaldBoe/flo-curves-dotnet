using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveLineIntersectionV080Tests
{
    [Fact]
    public void FindsCrossingOfTwoLineCurves()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 0d), (new Coord2(20d / 3d, 10d / 3d), new Coord2(10d / 3d, 20d / 3d)), new Coord2(0d, 10d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(0d, 0d), new Coord2(10d, 10d)));
        Assert.Single(hits);
        Assert.True(hits[0].Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
        Assert.InRange(hits[0].LineT, 0d, 1d);
    }

    [Fact]
    public void RayCanHitOutsideTheFiniteLineAndRejectsADegenerateLine()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(10d, 0d), (new Coord2(20d / 3d, 10d / 3d), new Coord2(10d / 3d, 20d / 3d)), new Coord2(0d, 10d));
        var line = (new Coord2(0d, 0d), new Coord2(-10d, -10d));
        Assert.Empty(BezierAlgorithms.CurveIntersectsLine(curve, line));
        var rayHits = BezierAlgorithms.CurveIntersectsRay(curve, line);
        Assert.Single(rayHits);
        Assert.True(rayHits[0].Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
        var dot = new Coord2(4d, 4d);
        Assert.Empty(BezierAlgorithms.CurveIntersectsLine(curve, (dot, dot)));
        Assert.Empty(BezierAlgorithms.CurveIntersectsRay(curve, (new Coord2(4d, 4d), new Coord2(4d, 4d))));
    }

    [Fact]
    public void FindsThreeIntersectionsAndCollinearEndpoints()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 2d), (new Coord2(0d, 20d), new Coord2(10d, -10d)), new Coord2(10d, 8d));
        var hits = BezierAlgorithms.CurveIntersectsLine(curve, (new Coord2(0d, 6d), new Coord2(10d, 4d)));
        Assert.Equal(3, hits.Count);
        Assert.True(hits[0].Point.DistanceTo(new Coord2(0.260d, 5.948d)) < 0.01d);
        Assert.True(hits[1].Point.DistanceTo(new Coord2(5d, 5d)) < 0.01d);
        Assert.True(hits[2].Point.DistanceTo(new Coord2(9.740d, 4.052d)) < 0.01d);

        var collinear = Curve<Coord2>.FromPoints(new Coord2(4d, 2d), (new Coord2(16d / 3d, 8d / 3d), new Coord2(20d / 3d, 10d / 3d)), new Coord2(8d, 4d));
        var rayHits = BezierAlgorithms.CurveIntersectsRay(collinear, (new Coord2(0d, 0d), new Coord2(2d, 1d)));
        Assert.Equal(2, rayHits.Count);
        Assert.True(rayHits[0].Point.DistanceTo(new Coord2(4d, 2d)) < 0.01d);
        Assert.True(rayHits[1].Point.DistanceTo(new Coord2(8d, 4d)) < 0.01d);
    }

    [Fact]
    public void UsesThe080EndpointSlopForNearBoundaryIntersections()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0.0005d), (new Coord2(0.3d, 0.1d), new Coord2(0.7d, 0.1d)), new Coord2(1d, 0.1d));
        var hits = BezierAlgorithms.CurveIntersectsRay(curve, (new Coord2(-1d, 0d), new Coord2(2d, 0d)));
        Assert.Single(hits);
        Assert.Equal(0d, hits[0].CurveT);
    }
}
