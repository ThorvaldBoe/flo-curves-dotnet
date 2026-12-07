using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveOverlapV031Tests
{
    [Fact]
    public void DetectsAnExactCurveAndItsSubsection()
    {
        var curve = Fixture();
        var section = new CurveSection<Coord2>(curve, 0.3333d, 0.6666d).ToCurve();
        var overlap = BezierAlgorithms.OverlappingRegion(curve, section);
        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End - 0.6666d), 0d, 0.001d);
    }

    [Fact]
    public void MatchesPinnedSameCurveAndReversedSubsetRanges()
    {
        var curve = Fixture();
        var identical = Curve<Coord2>.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);
        var same = BezierAlgorithms.OverlappingRegion(curve, identical);
        Assert.NotNull(same);
        Assert.InRange(Math.Abs(same.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(same.Value.First.End - 1d), 0d, 0.001d);

        var section = new CurveSection<Coord2>(curve, 0.3333d, 0.6666d).ToCurve();
        var reversedOrder = BezierAlgorithms.OverlappingRegion(section, curve);
        Assert.NotNull(reversedOrder);
        Assert.InRange(Math.Abs(reversedOrder.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(reversedOrder.Value.First.End - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(reversedOrder.Value.Second.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(reversedOrder.Value.Second.End - 0.6666d), 0d, 0.001d);
    }

    [Fact]
    public void DetectsCoincidentReversedCurves()
    {
        var curve = Fixture();
        var reversed = curve.Reverse();
        var overlap = BezierAlgorithms.OverlappingRegion(curve, reversed);
        Assert.NotNull(overlap);
        Assert.InRange(Math.Abs(overlap.Value.First.Start - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.First.End), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.Second.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(overlap.Value.Second.End - 1d), 0d, 0.001d);
    }

    [Fact]
    public void DetectsCollinearOverlappingCurves()
    {
        var first = Curve<Coord2>.FromPoints(new(10d, 100d), (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var second = Curve<Coord2>.FromPoints(new(100d, 100d), (new(110d, 100d), new(130d, 100d)), new(160d, 100d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(first, second));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(second, first));
    }

    [Fact]
    public void MatchesPinnedLineSubsetAndKnownCurveOverlapCases()
    {
        var line = Curve<Coord2>.FromPoints(new(10d, 100d), (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var lineSection = new CurveSection<Coord2>(line, 0.3333d, 0.6666d).ToCurve();
        var sectionOverlap = BezierAlgorithms.OverlappingRegion(line, lineSection);
        Assert.NotNull(sectionOverlap);
        Assert.InRange(Math.Abs(sectionOverlap.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(sectionOverlap.Value.First.End - 0.6666d), 0d, 0.001d);

        var equalLine = Curve<Coord2>.FromPoints(new(10d, 100d), (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(line, equalLine));
        var differentTLine = Curve<Coord2>.FromPoints(new(10d, 100d), (new(50d, 100d), new(180d, 100d)), new(220d, 100d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(line, differentTLine));

        var known1a = Curve<Coord2>.FromPoints(new(346.69864d, 710.2048d),
            (new(350.41446d, 706.8076d), new(353.61026d, 702.4266d)), new(356.28525d, 698.20306d));
        var known1b = Curve<Coord2>.FromPoints(new(350.22574d, 706.551d),
            (new(354.72943d, 701.2933d), new(358.0882d, 695.26d)), new(361.0284d, 690.2511d));
        Assert.Null(BezierAlgorithms.OverlappingRegion(known1a, known1b));

        var known2a = Curve<Coord2>.FromPoints(new(305.86907958984375d, 882.2529296875d),
            (new(305.41015625d, 880.7345581054688d), new(303.0707092285156d, 879.744140625d)), new(298.0640869140625d, 875.537353515625d));
        var known2b = Curve<Coord2>.FromPoints(new(302.7962341308594d, 879.1681518554688d),
            (new(299.5769348144531d, 876.8582763671875d), new(297.1976318359375d, 874.7939453125d)), new(301.4282531738281d, 878.26220703125d));
        Assert.Null(BezierAlgorithms.OverlappingRegion(known2a, known2b));

        var known3a = Curve<Coord2>.FromPoints(new(510.6888427734375d, 684.9293212890625d),
            (new(511.68206787109375d, 683.7874145507813d), new(512.7827758789063d, 682.6954345703125d)), new(513.9757080078125d, 681.668212890625d));
        var known3b = Curve<Coord2>.FromPoints(new(510.6888427734375d, 684.9293212890625d),
            (new(511.66473388671875d, 683.8077392578125d), new(512.7447509765625d, 682.73388671875d)), new(513.9143676757813d, 681.7202758789063d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(known3a, known3b));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(known3b, known3a));
    }

    [Fact]
    public void RejectsCurvesWithOnlyOneEndpointInCommon()
    {
        var first = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 2d), new(2d, 2d)), new(3d, 0d));
        var second = Curve<Coord2>.FromPoints(new(3d, 0d), (new(4d, 1d), new(5d, 1d)), new(6d, 0d));
        Assert.Null(BezierAlgorithms.OverlappingRegion(first, second));
    }

    private static Curve<Coord2> Fixture() => Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
}
