using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipTests
{
    [Fact]
    public void FindsCrossingStraightLinesInBothBaselines()
    {
        CheckCrossing(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
        CheckCrossing(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void FindsSharedEndpointOnceInBothBaselines()
    {
        CheckSharedEndpoint(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
        CheckSharedEndpoint(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void FindsThreeCrossingsBetweenCurvesInBothBaselines()
    {
        CheckThreeCrossings(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
        CheckThreeCrossings(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void IdenticalCurvesProduceTheirTwoOverlapBoundariesInBothBaselines()
    {
        CheckIdentical(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip);
        CheckIdentical(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip);
    }

    [Fact]
    public void DisjointCurvesProduceNoIntersectionsInBothBaselines()
    {
        CheckDisjoint(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip);
        CheckDisjoint(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip);
    }

    [Fact]
    public void PartialCoincidentCurvesReturnBothOverlapBoundariesInBothBaselines()
    {
        CheckPartialOverlap(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t1, t2) => new V031.CurveSection<Coord2>(curve, t1, t2).ToCurve());
        CheckPartialOverlap(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t1, t2) => new V080.CurveSection<Coord2>(curve, t1, t2).ToCurve());
    }

    private static void CheckCrossing<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, Coord2> evaluate)
    {
        var first = create(new(0d, 0d), new(10d / 3d, 10d / 3d), new(20d / 3d, 20d / 3d), new(10d, 10d));
        var second = create(new(10d, 0d), new(20d / 3d, 10d / 3d), new(10d / 3d, 20d / 3d), new(0d, 10d));
        var hit = Assert.Single(intersect(first, second, 0.1d));
        Assert.True(evaluate(first, hit.FirstT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
        Assert.True(evaluate(second, hit.SecondT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
    }

    private static void CheckSharedEndpoint<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, Coord2> evaluate)
    {
        var first = create(new(10d, 10d), new(25d / 3d, 25d / 3d), new(20d / 3d, 20d / 3d), new(5d, 5d));
        var second = create(new(5d, 5d), new(10d / 3d, 20d / 3d), new(5d / 3d, 25d / 3d), new(0d, 10d));
        var hit = Assert.Single(intersect(first, second, 0.1d));
        Assert.True(hit.FirstT > 0.99d);
        Assert.True(hit.SecondT < 0.01d);
        Assert.True(evaluate(first, hit.FirstT).DistanceTo(evaluate(second, hit.SecondT)) < 0.1d);
    }

    private static void CheckThreeCrossings<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, Coord2> evaluate)
    {
        var first = create(new(10d, 100d), new(90d, 30d), new(40d, 140d), new(220d, 220d));
        var second = create(new(5d, 150d), new(180d, 20d), new(80d, 250d), new(210d, 190d));
        var hits = intersect(first, second, 0.1d);
        Assert.Equal(3, hits.Count);
        foreach (var hit in hits) Assert.True(evaluate(first, hit.FirstT).DistanceTo(evaluate(second, hit.SecondT)) < 0.1d);
    }

    private static void CheckIdentical<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect)
    {
        var curve = create(new(10d, 100d), new(90d, 30d), new(40d, 140d), new(220d, 220d));
        var hits = intersect(curve, curve, 0.01d);
        Assert.Equal(2, hits.Count);
        Assert.Equal((0d, 0d), (hits[0].FirstT, hits[0].SecondT));
        Assert.Equal((1d, 1d), (hits[1].FirstT, hits[1].SecondT));
    }

    private static void CheckDisjoint<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect)
    {
        var first = create(new(0d, 0d), new(1d, 2d), new(2d, 2d), new(3d, 0d));
        var second = create(new(5d, 0d), new(6d, 2d), new(7d, 2d), new(8d, 0d));
        Assert.Empty(intersect(first, second, 0.01d));
    }

    private static void CheckPartialOverlap<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, double, TCurve> section)
    {
        var curve = create(new(10d, 100d), new(90d, 30d), new(40d, 140d), new(220d, 220d));
        var sectionCurve = section(curve, 0.2d, 0.6d);
        var hits = intersect(curve, sectionCurve, 0.01d);
        Assert.Equal(2, hits.Count);
        Assert.InRange(Math.Abs(hits[0].FirstT - 0.2d), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[1].FirstT - 0.6d), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[0].SecondT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[1].SecondT - 1d), 0d, 0.001d);
    }
}
