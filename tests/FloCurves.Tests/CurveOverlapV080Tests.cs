using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOverlapV080Tests
{
    private readonly struct CustomParameterCurve : IBezierCurve<CustomParameterCurve, Coord2>
    {
        private readonly Curve<Coord2> curve;

        public CustomParameterCurve(Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public CustomParameterCurve Clone() => this;
        public double? TForPoint(Coord2 point) => 0.5d;
    }

    [Fact]
    public void GenericOverlapDispatchesCustomTForPoint()
    {
        var curve = new CustomParameterCurve(Fixture());

        Assert.Null(BezierAlgorithms.OverlappingRegion<CustomParameterCurve, CustomParameterCurve, Coord2>(curve, curve));
    }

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
    public void GenericOverlapAcceptsASectionAsADistinctCurveTypeInEitherOrder()
    {
        var curve = Fixture();
        var section = curve.Section(0.3333d, 0.6666d);

        var curveFirst = BezierAlgorithms.OverlappingRegion<Curve<Coord2>, CurveSection<Coord2>, Coord2>(curve, section);
        Assert.NotNull(curveFirst);
        Assert.InRange(Math.Abs(curveFirst.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(curveFirst.Value.First.End - 0.6666d), 0d, 0.001d);
        Assert.InRange(Math.Abs(curveFirst.Value.Second.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(curveFirst.Value.Second.End - 1d), 0d, 0.001d);

        var sectionFirst = BezierAlgorithms.OverlappingRegion<CurveSection<Coord2>, Curve<Coord2>, Coord2>(section, curve);
        Assert.NotNull(sectionFirst);
        Assert.InRange(Math.Abs(sectionFirst.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(sectionFirst.Value.First.End - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(sectionFirst.Value.Second.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(sectionFirst.Value.Second.End - 0.6666d), 0d, 0.001d);
    }

    [Fact]
    public void MatchesPinnedSubsetAndSameCurveParameterRanges()
    {
        var curve = Fixture();
        var subsection = new CurveSection<Coord2>(curve, 0.3333d, 0.6666d).ToCurve();
        var reverseOrder = BezierAlgorithms.OverlappingRegion(subsection, curve);
        Assert.NotNull(reverseOrder);
        Assert.InRange(Math.Abs(reverseOrder.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(reverseOrder.Value.First.End - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(reverseOrder.Value.Second.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(reverseOrder.Value.Second.End - 0.6666d), 0d, 0.001d);

        var separatelyCreated = Fixture();
        var same = BezierAlgorithms.OverlappingRegion(curve, separatelyCreated);
        Assert.NotNull(same);
        Assert.InRange(Math.Abs(same.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(same.Value.First.End - 1d), 0d, 0.001d);
    }

    [Fact]
    public void MatchesPinnedKnownCurveOverlapNegativeAndPositiveCases()
    {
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
    public void DetectsCoincidentReversedCurves()
    {
        var curve = Fixture();
        var overlap = BezierAlgorithms.OverlappingRegion(curve, curve.Reverse());
        Assert.NotNull(overlap);
        Assert.Equal(1d, overlap.Value.First.Start);
        Assert.Equal(0d, overlap.Value.First.End);
        Assert.Equal((0d, 1d), overlap.Value.Second);
    }

    [Fact]
    public void DetectsCollinearOverlappingCurvesInEitherOrder()
    {
        var first = Curve<Coord2>.FromPoints(new(10d, 100d), (new(30d, 100d), new(200d, 100d)), new(220d, 100d));
        var second = Curve<Coord2>.FromPoints(new(100d, 100d), (new(110d, 100d), new(130d, 100d)), new(160d, 100d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(first, second));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(second, first));
    }

    [Fact]
    public void DetectsPartialCollinearOverlapWhenBothStartsAreOutsideTheOtherCurve()
    {
        var first = Curve<Coord2>.FromPoints(new(0d, 0d), (new(4d / 3d, 0d), new(8d / 3d, 0d)), new(4d, 0d));
        var second = Curve<Coord2>.FromPoints(new(5d, 0d), (new(4d, 0d), new(3d, 0d)), new(2d, 0d));

        var forward = BezierAlgorithms.OverlappingRegion(first, second);
        Assert.NotNull(forward);
        Assert.InRange(Math.Abs(forward.Value.First.Start - 0.5d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(forward.Value.First.End - 1d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(forward.Value.Second.Start - 1d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(forward.Value.Second.End - (1d / 3d)), 0d, 1e-10d);

        var reverse = BezierAlgorithms.OverlappingRegion(second, first);
        Assert.NotNull(reverse);
        Assert.InRange(Math.Abs(reverse.Value.First.Start - (1d / 3d)), 0d, 1e-10d);
        Assert.InRange(Math.Abs(reverse.Value.First.End - 1d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(reverse.Value.Second.Start - 1d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(reverse.Value.Second.End - 0.5d), 0d, 1e-10d);
    }

    [Fact]
    public void MatchesPinnedCollinearLineOverlapDirectionsAndReparameterizations()
    {
        var sourceDiagonal1 = Curve<Coord2>.FromPoints(new(522.6328510802869d, 613.7830260553299d),
            (new(516.1288877500185d, 581.0853943497335d), new(509.6251664511383d, 548.3889794180926d)), new(503.12144515225805d, 515.6925644864517d));
        var sourceDiagonal2 = Curve<Coord2>.FromPoints(new(503.12144515225805d, 515.6925644864517d),
            (new(521.5936893465483d, 608.5588072325999d), new(540.0603929756934d, 701.3971956767845d)), new(558.5270966048384d, 794.2355841209692d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(sourceDiagonal1, sourceDiagonal2));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(sourceDiagonal2, sourceDiagonal1));

        var verticalDown = Curve<Coord2>.FromPoints(new(384d, 352d), (new(384d, 394.68d), new(384d, 437.34d)), new(384d, 480d));
        var verticalBack = Curve<Coord2>.FromPoints(new(384d, 496d), (new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d));
        var verticalUp = Curve<Coord2>.FromPoints(new(384d, 392d), (new(384d, 421.33d), new(384d, 450.66d)), new(384d, 496d));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(verticalDown, verticalBack));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(verticalBack, verticalDown));
        Assert.NotNull(BezierAlgorithms.OverlappingRegion(verticalUp, verticalDown));

        var firstLine = LineCurve(new(384d, 448d), new(384d, 274.3d));
        var lineFixtures = new[]
        {
            LineCurve(new(384d, 480d), new(384d, 352d)),
            LineCurve(new(384d, 352d), new(384d, 480d)),
            LineCurve(new(384d, 400d), new(384d, 352d)),
            LineCurve(new(384d, 480d), new(384d, 252d)),
            LineCurve(new(384d, 352d), new(384d, 400d)),
            LineCurve(new(384d, 252d), new(384d, 480d)),
            LineCurve(new(384d, 448d), new(384d, 274d))
        };
        foreach (var line in lineFixtures)
            Assert.NotNull(BezierAlgorithms.OverlappingRegion(firstLine, line));

        var lineCurve = LineCurve(new(10d, 100d), new(220d, 100d));
        var lineSection = new CurveSection<Coord2>(lineCurve, 0.3333d, 0.6666d).ToCurve();
        var lineOverlap = BezierAlgorithms.OverlappingRegion(lineCurve, lineSection);
        Assert.NotNull(lineOverlap);
        Assert.InRange(Math.Abs(lineOverlap.Value.First.Start - 0.3333d), 0d, 0.001d);
        Assert.InRange(Math.Abs(lineOverlap.Value.First.End - 0.6666d), 0d, 0.001d);
        var separatelyParameterized = LineCurve(new(10d, 100d), new(220d, 100d));
        var sameLineOverlap = BezierAlgorithms.OverlappingRegion(lineCurve, separatelyParameterized);
        Assert.NotNull(sameLineOverlap);
        Assert.InRange(Math.Abs(sameLineOverlap.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(sameLineOverlap.Value.First.End - 1d), 0d, 0.001d);

        var differentParameters = Curve<Coord2>.FromPoints(new(10d, 100d),
            (new(50d, 100d), new(180d, 100d)), new(220d, 100d));
        var differentParameterOverlap = BezierAlgorithms.OverlappingRegion(lineCurve, differentParameters);
        Assert.NotNull(differentParameterOverlap);
        Assert.InRange(Math.Abs(differentParameterOverlap.Value.First.Start), 0d, 0.001d);
        Assert.InRange(Math.Abs(differentParameterOverlap.Value.First.End - 1d), 0d, 0.001d);
    }

    [Fact]
    public void RejectsCurvesWithOnlyOneEndpointInCommon()
    {
        var first = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 2d), new(2d, 2d)), new(3d, 0d));
        var second = Curve<Coord2>.FromPoints(new(3d, 0d), (new(4d, 1d), new(5d, 1d)), new(6d, 0d));
        Assert.Null(BezierAlgorithms.OverlappingRegion(first, second));
    }

    [Fact]
    public void DegenerateEndpointChordDoesNotMakeEveryCurveCollinear()
    {
        var loop = Curve<Coord2>.FromPoints(new(0d, 0d), (new(2d, 3d), new(-2d, 3d)), new(0d, 0d));
        var unrelated = Curve<Coord2>.FromPoints(new(0d, 2.25d), (new(8d, 7d), new(5d, -4d)), new(0d, 0d));

        Assert.Null(BezierAlgorithms.OverlappingRegion(loop, unrelated));
    }

    [Fact]
    public void RejectsEndpointContactAndNearTinyOverlap()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var section = new CurveSection<Coord2>(curve, 0.9999999d, 1d).ToCurve();
        Assert.Null(BezierAlgorithms.OverlappingRegion(curve, section));
    }

    private static Curve<Coord2> Fixture() => Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));

    private static Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
        => Curve<Coord2>.FromPoints(start, (start + (end - start) * (1d / 3d), start + (end - start) * (2d / 3d)), end);
}
