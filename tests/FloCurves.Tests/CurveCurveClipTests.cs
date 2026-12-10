using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipTests
{
    private readonly struct SectionOverrideCurve : V080.IBezierCurveFactory<SectionOverrideCurve, Coord2>
    {
        private readonly V080.Curve<Coord2> curve;
        public static int SectionCalls;

        public SectionOverrideCurve(V080.Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public SectionOverrideCurve Clone() => this;
        public static SectionOverrideCurve FromPoints(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(V080.Curve<Coord2>.FromPoints(startPoint, controlPoints, endPoint));

        // A custom curve implementation can define the entire initial section used by clipping.
        public V080.CurveSection<SectionOverrideCurve, Coord2> Section(double tMin, double tMax)
        {
            SectionCalls++;
            return new(this, 0d, 0d);
        }
    }

    private readonly struct SectionOverrideCurve031 : V031.IBezierCurve<SectionOverrideCurve031, Coord2>
    {
        private readonly V031.Curve<Coord2> curve;

        public SectionOverrideCurve031(V031.Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public SectionOverrideCurve031 Clone() => this;
        public V031.CurveSection<SectionOverrideCurve031, Coord2> Section(double tMin, double tMax)
            => new(this, 0d, 0d);
    }

    private readonly struct TrackingSectionCurve031 : V031.IBezierCurveFactory<TrackingSectionCurve031, Coord2>
    {
        private readonly V031.Curve<Coord2> curve;
        public static int SectionCalls;

        public TrackingSectionCurve031(V031.Curve<Coord2> curve) => this.curve = curve;
        public Coord2 StartPoint => curve.StartPoint;
        public Coord2 EndPoint => curve.EndPoint;
        public (Coord2 Control1, Coord2 Control2) ControlPoints => curve.ControlPoints;
        public TrackingSectionCurve031 Clone() => this;
        public static TrackingSectionCurve031 FromPoints(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(V031.Curve<Coord2>.FromPoints(startPoint, controlPoints, endPoint));
        public V031.CurveSection<TrackingSectionCurve031, Coord2> Section(double tMin, double tMax)
        {
            SectionCalls++;
            return new(this, tMin, tMax);
        }
    }

    [Fact]
    public void GenericClippingUsesTheCurvesInitialSections()
    {
        var first = new SectionOverrideCurve(LineCurve(new(0d, 0d), new(10d, 10d)));
        var second = new SectionOverrideCurve(LineCurve(new(0d, 10d), new(10d, 0d)));

        Assert.Empty(V080.BezierAlgorithms.CurveIntersectsCurveClip<SectionOverrideCurve, Coord2>(first, second, 0.01d));
    }

    [Fact]
    public void GenericClippingUsesTheCurvesInitialSectionsIn031()
    {
        var first = new SectionOverrideCurve031(LineCurveV031(new(0d, 0d), new(10d, 10d)));
        var second = new SectionOverrideCurve031(LineCurveV031(new(0d, 10d), new(10d, 0d)));

        Assert.Empty(V031.BezierAlgorithms.CurveIntersectsCurveClip<SectionOverrideCurve031, Coord2>(first, second, 0.01d));
    }

    [Fact]
    public void GenericLengthAndWalkingUseCustomSections()
    {
        var curve = new SectionOverrideCurve(LineCurve(new(0d, 0d), new(10d, 10d)));

        Assert.Equal(0d, ((V080.IBezierCurve<SectionOverrideCurve, Coord2>)curve).CurveLength(0.01d));
        var uneven = Assert.Single(V080.CurveWalking.WalkCurveUnevenly<SectionOverrideCurve, Coord2>(curve, 1));
        Assert.Equal(uneven.StartPoint, uneven.EndPoint);
        var even = Assert.Single(V080.CurveWalking.WalkCurveEvenly<SectionOverrideCurve, Coord2>(curve, 100d, 0.1d));
        Assert.Equal(even.StartPoint, even.EndPoint);
    }

    [Fact]
    public void GenericScalingOffsetUsesCustomSections()
    {
        var curve = new SectionOverrideCurve(LineCurve(new(0d, 0d), new(10d, 10d)));

        SectionOverrideCurve.SectionCalls = 0;
        _ = V080.CurveOffset.OffsetScaling<SectionOverrideCurve, Coord2>(curve, 0d, 1d);
        Assert.True(SectionOverrideCurve.SectionCalls > 0);
    }

    [Fact]
    public void Generic031OffsetDispatchesThroughCustomSections()
    {
        var curve = new TrackingSectionCurve031(LineCurveV031(new(0d, 0d), new(10d, 10d)));

        TrackingSectionCurve031.SectionCalls = 0;
        _ = V031.CurveOffset.Offset<TrackingSectionCurve031, Coord2>(curve, 0d, 1d);
        Assert.True(TrackingSectionCurve031.SectionCalls > 0);
    }

    [Fact]
    public void GenericOverlapValidationUsesCustomSectionsInBothBaselines()
    {
        var curve080 = V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 10d), new(10d, 10d)), new(10d, 0d));
        var custom080 = new SectionOverrideCurve(curve080);
        Assert.Null(V080.BezierAlgorithms.OverlappingRegion<SectionOverrideCurve, SectionOverrideCurve, Coord2>(custom080, custom080));

        var curve031 = V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 10d), new(10d, 10d)), new(10d, 0d));
        var custom031 = new SectionOverrideCurve031(curve031);
        Assert.Null(V031.BezierAlgorithms.OverlappingRegion<SectionOverrideCurve031, SectionOverrideCurve031, Coord2>(custom031, custom031));
    }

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
    public void FindsThePinnedOffCenterStraightLineIntersection()
    {
        var first = LineCurve(new(0d, 0d), new(13d, 13d));
        var second = LineCurve(new(9d, 1d), new(0d, 10d));
        var hit = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.1d));
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
        Assert.True(second.PointAtPos(hit.SecondT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
    }

    [Fact]
    public void FindsThePinned031OffCenterStraightLineIntersection()
    {
        var first = LineCurveV031(new(0d, 0d), new(13d, 13d));
        var second = LineCurveV031(new(9d, 1d), new(0d, 10d));
        var hit = Assert.Single(V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.1d));
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
        Assert.True(second.PointAtPos(hit.SecondT).DistanceTo(new Coord2(5d, 5d)) < 0.1d);
    }

    [Theory]
    [MemberData(nameof(LineEndpointCases))]
    public void MatchesPinnedStraightLineEndpointParameters(LineEndpointFixture fixture)
    {
        var first = LineCurve(fixture.FirstStart, fixture.FirstEnd);
        var second = LineCurve(fixture.SecondStart, fixture.SecondEnd);
        var hit = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.1d));
        if (fixture.SourceAssertsParameters)
        {
            Assert.True(Math.Abs(hit.FirstT - fixture.FirstT) < 0.01d);
            Assert.True(Math.Abs(hit.SecondT - fixture.SecondT) < 0.01d);
        }
        else
        {
            Assert.InRange(Math.Abs(hit.FirstT - fixture.FirstT), 0d, 0.01d);
            Assert.InRange(Math.Abs(hit.SecondT - fixture.SecondT), 0d, 0.01d);
        }
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.1d);
    }

    public static IEnumerable<object[]> LineEndpointCases()
    {
        yield return [new LineEndpointFixture(new(5d, 5d), new(10d, 10d), new(5d, 5d), new(0d, 10d), 0d, 0d, true)];
        yield return [new LineEndpointFixture(new(10d, 10d), new(5d, 5d), new(0d, 10d), new(5d, 5d), 1d, 1d, true)];
        yield return [new LineEndpointFixture(new(10d, 10d), new(5d, 5d), new(5d, 5d), new(0d, 10d), 1d, 0d, true)];
        yield return [new LineEndpointFixture(new(1d, 5d), new(3d, 3d), new(5d, 5d), new(3d, 3d), 1d, 1d)];
        yield return [new LineEndpointFixture(new(1d, 5d), new(3d, 3d), new(3d, 3d), new(5d, 5d), 1d, 0d)];
    }

    [Fact]
    public void FindsThePinnedCollinearRayLineEndpointIntersection()
    {
        var first = LineCurve(new(1d, 5d), new(3d, 3d));
        var second = LineCurve(new(5d, 1d), new(3d, 3d));
        var hits = V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.1d);

        Assert.NotEmpty(hits);
        Assert.True(first.PointAtPos(hits[0].FirstT).DistanceTo(new Coord2(3d, 3d)) < 0.1d);
        Assert.True(second.PointAtPos(hits[0].SecondT).DistanceTo(new Coord2(3d, 3d)) < 0.1d);
        Assert.Single(hits);
    }

    [Theory]
    [MemberData(nameof(NearEndpointLineCases))]
    public void FindsPinnedNearEndpointLineIntersections(Coord2 firstStart, Coord2 firstEnd, Coord2 secondStart, Coord2 secondEnd)
    {
        var first = LineCurve(firstStart, firstEnd);
        var second = LineCurve(secondStart, secondEnd);
        var hit = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d));
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.02d);
    }

    public static IEnumerable<object[]> NearEndpointLineCases()
    {
        yield return [new Coord2(4.9d, 5.1d), new Coord2(10d, 10d), new Coord2(5.1d, 4.9d), new Coord2(0d, 10d)];
        yield return [new Coord2(10d, 10d), new Coord2(4.9d, 5.1d), new Coord2(0d, 10d), new Coord2(5.100000001d, 4.9d)];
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

    [Fact]
    public void MatchesPinnedIdenticalAndReparameterizedOverlapFixturesInV080()
    {
        var curve = V080.Curve<Coord2>.FromPoints(new(346.69864, 710.2048),
            (new(350.41446, 706.8076), new(353.61026, 702.4266)), new(356.28525, 698.20306));
        var same = V080.BezierAlgorithms.CurveIntersectsCurveClip(curve, curve, 0.01d);
        AssertOverlapBoundary(same[0], curve, curve, 0d, 0d);
        AssertOverlapBoundary(same[1], curve, curve, 1d, 1d);

        var section = new V080.CurveSection<Coord2>(curve, 0.2d, 0.6d).ToCurve();
        var sectionOfSecond = V080.BezierAlgorithms.CurveIntersectsCurveClip(curve, section, 0.01d);
        Assert.Equal(2, sectionOfSecond.Count);
        AssertOverlapBoundary(sectionOfSecond[0], curve, section, 0.2d, 0d);
        AssertOverlapBoundary(sectionOfSecond[1], curve, section, 0.6d, 1d);

        var sectionOfFirst = V080.BezierAlgorithms.CurveIntersectsCurveClip(section, curve, 0.01d);
        Assert.Equal(2, sectionOfFirst.Count);
        AssertOverlapBoundary(sectionOfFirst[0], section, curve, 0d, 0.2d);
        AssertOverlapBoundary(sectionOfFirst[1], section, curve, 1d, 0.6d);
    }

    [Fact]
    public void FindsAnIntersectionVeryCloseToTheStartOfOneCurveInV080()
    {
        CheckSingleIntersection(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void IntersectionsOnSectionsReturnSectionRelativeParametersInBothBaselines()
    {
        CheckSectionIntersections(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t1, t2) => new V031.CurveSection<Coord2>(curve, t1, t2).ToCurve(),
            (curve, t) => curve.PointAtPos(t));
        CheckSectionIntersections(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t1, t2) => new V080.CurveSection<Coord2>(curve, t1, t2).ToCurve(),
            (curve, t) => curve.PointAtPos(t));
    }

    [Fact]
    public void PreservesTheSingleNearTangentCrossingAtSectionBoundariesInV080()
    {
        var first = V080.Curve<Coord2>.FromPoints(new(284.86767013759504, 712.1320343559642),
            (new(402.02495766297596, 829.2893218813454), new(591.9744513241425, 829.2893218813454)),
            new(709.1317388495236, 712.1320343559643));
        var second = V080.Curve<Coord2>.FromPoints(new(290.8682611504764, 712.1320343559642),
            (new(408.02554867585735, 829.2893218813454), new(597.9750423370239, 829.2893218813454)),
            new(715.132329862405, 712.1320343559643));
        var firstSection = new V080.CurveSection<Coord2>(first, 0.49236699497857783, 0.5065132298924669).ToCurve();
        var secondSection = new V080.CurveSection<Coord2>(second, 0.47428429377321385, 0.4934869656848157).ToCurve();
        var hit = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(firstSection, secondSection, 0.01d));
        var reverse = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(secondSection, firstSection, 0.01d));
        var reverseFirst = Assert.Single(V080.BezierAlgorithms.CurveIntersectsCurveClip(firstSection.Reverse(), secondSection, 0.01d));
        Assert.True(firstSection.PointAtPos(hit.FirstT).DistanceTo(secondSection.PointAtPos(hit.SecondT)) < 0.02d);
        Assert.True(secondSection.PointAtPos(reverse.FirstT).DistanceTo(firstSection.PointAtPos(reverse.SecondT)) < 0.02d);
        Assert.True(firstSection.PointAtPos(1d - reverseFirst.FirstT).DistanceTo(secondSection.PointAtPos(reverseFirst.SecondT)) < 0.02d);
    }

    [Fact]
    public void NearbySourceCurvesStayWithinTheUpstreamIntersectionBoundInBothBaselines()
    {
        CheckNearbyFixtures(
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip);
        CheckNearbyFixtures(
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip);
    }

    [Fact]
    public void FindsBoundariesForReparameterizedAndVerticalCollinearOverlapsInV080()
    {
        var expectedByCase = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory,
                "Fixtures", "curve-collinear-parameter-matrix-0.8.0.csv"))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.OrderBy(fields => int.Parse(fields[1],
                System.Globalization.CultureInfo.InvariantCulture)).ToArray());

        void CheckCase(int caseIndex, V080.Curve<Coord2> first, V080.Curve<Coord2> second)
        {
            var hits = V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d);
            CheckCollinearPair(first, second, (_, _, _) => hits);
            var expected = expectedByCase[caseIndex];
            Assert.Equal(expected.Length, hits.Count);
            for (var hitIndex = 0; hitIndex < hits.Count; hitIndex++)
            {
                var expectedFirst = double.Parse(expected[hitIndex][2], System.Globalization.CultureInfo.InvariantCulture);
                var expectedSecond = double.Parse(expected[hitIndex][3], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(hits[hitIndex].FirstT - expectedFirst), 0d, 1e-6d);
                Assert.InRange(Math.Abs(hits[hitIndex].SecondT - expectedSecond), 0d, 1e-6d);
            }
        }

        var diagonal1 = V080.Curve<Coord2>.FromPoints(new(522.6328510802869, 613.7830260553299),
            (new(516.1288877500185, 581.0853943497335), new(509.6251664511383, 548.3889794180926)),
            new(503.12144515225805, 515.6925644864517));
        var diagonal2 = V080.Curve<Coord2>.FromPoints(new(503.12144515225805, 515.6925644864517),
            (new(521.5936893465483, 608.5588072325999), new(540.0603929756934, 701.3971956767845)),
            new(558.5270966048384, 794.2355841209692));
        CheckCase(0, diagonal1, diagonal2);
        CheckCase(1, diagonal2, diagonal1);

        var vertical1 = V080.Curve<Coord2>.FromPoints(new(384d, 352d), (new(384d, 394.68d), new(384d, 437.34d)), new(384d, 480d));
        var vertical2 = V080.Curve<Coord2>.FromPoints(new(384d, 496d), (new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d));
        CheckCase(2, vertical1, vertical2);
        CheckCase(3, vertical2, vertical1);

        var verticalSameDirection = V080.Curve<Coord2>.FromPoints(new(384d, 392d), (new(384d, 421.33d), new(384d, 450.66d)), new(384d, 496d));
        CheckCase(4, verticalSameDirection, vertical1);
        var verticalOverlapReverse = V080.Curve<Coord2>.FromPoints(new(384d, 460d), (new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d));
        CheckCase(5, verticalOverlapReverse, vertical1);
    }

    [Theory]
    [MemberData(nameof(UpstreamClipFixtures))]
    public void MatchesPinnedDenseAndNearTangentFixtures(ClipFixture fixture)
    {
        CheckFixture(fixture,
            (start, c1, c2, end) => V080.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V080.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    [Theory]
    [MemberData(nameof(LineEndpointCases))]
    public void MatchesPinned031StraightLineEndpointParameters(LineEndpointFixture fixture)
    {
        var first = LineCurveV031(fixture.FirstStart, fixture.FirstEnd);
        var second = LineCurveV031(fixture.SecondStart, fixture.SecondEnd);
        var hit = Assert.Single(V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.1d));
        Assert.InRange(Math.Abs(hit.FirstT - fixture.FirstT), 0d, 0.01d);
        Assert.InRange(Math.Abs(hit.SecondT - fixture.SecondT), 0d, 0.01d);
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.1d);
    }

    [Fact]
    public void FindsPinned031NearEndIntersection()
    {
        var first = LineCurveV031(new(10d, 10d), new(4.9d, 5.1d));
        var second = LineCurveV031(new(0d, 10d), new(5.1d, 4.9d));
        var hit = Assert.Single(V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d));
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.02d);
    }

    [Fact]
    public void MatchesPinned031OverlappingCurveClipBoundaries()
    {
        var curve = V031.Curve<Coord2>.FromPoints(new(346.69864d, 710.2048d),
            (new(350.41446d, 706.8076d), new(353.61026d, 702.4266d)), new(356.28525d, 698.20306d));
        var same = V031.BezierAlgorithms.CurveIntersectsCurveClip(curve, curve, 0.01d);
        Assert.Equal(2, same.Count);
        AssertOverlapBoundaryV031(same[0], curve, curve, 0d, 0d);
        AssertOverlapBoundaryV031(same[1], curve, curve, 1d, 1d);

        var section = new V031.CurveSection<Coord2>(curve, 0.2d, 0.6d).ToCurve();
        var sectionSecond = V031.BezierAlgorithms.CurveIntersectsCurveClip(curve, section, 0.01d);
        Assert.Equal(2, sectionSecond.Count);
        AssertOverlapBoundaryV031(sectionSecond[0], curve, section, 0.2d, 0d);
        AssertOverlapBoundaryV031(sectionSecond[1], curve, section, 0.6d, 1d);

        var sectionFirst = V031.BezierAlgorithms.CurveIntersectsCurveClip(section, curve, 0.01d);
        Assert.Equal(2, sectionFirst.Count);
        AssertOverlapBoundaryV031(sectionFirst[0], section, curve, 0d, 0.2d);
        AssertOverlapBoundaryV031(sectionFirst[1], section, curve, 1d, 0.6d);
    }

    [Theory]
    [MemberData(nameof(V031UpstreamClipFixtures))]
    public void MatchesPinned031DenseFixtures(ClipFixture fixture)
    {
        CheckFixture(fixture,
            (start, c1, c2, end) => V031.Curve<Coord2>.FromPoints(start, (c1, c2), end),
            V031.BezierAlgorithms.CurveIntersectsCurveClip,
            (curve, t) => curve.PointAtPos(t));
    }

    public static IEnumerable<object[]> V031UpstreamClipFixtures() => UpstreamClipFixtures().Take(9);

    public static IEnumerable<object[]> UpstreamClipFixtures()
    {
        yield return new object[] { new ClipFixture(new(252.08901977539063, 676.4180908203125), new(244.0195770263672, 679.6658935546875), new(244.11508178710938, 682.8816528320313), new(244.31190490722656, 686.1041259765625), new(244.31190490722656, 686.1041259765625), new(250.65411376953125, 661.4817504882813), new(255.51109313964844, 635.5418701171875), new(265.2398376464844, 618.4223022460938), 2, 2) };
        yield return new object[] { new ClipFixture(new(248.42221069335938, 678.5138549804688), new(240.33773803710938, 703.49462890625), new(246.20928955078125, 728.5226440429688), new(258.2634582519531, 745.7745361328125), new(240.6450958251953, 688.1998901367188), new(248.51101684570313, 684.6644897460938), new(248.41787719726563, 681.5728759765625), new(248.42221069335938, 678.5138549804688), 2, 2) };
        yield return new object[] { new ClipFixture(new(377.8294677734375, 495.076904296875), new(380.0453796386719, 492.69927978515625), new(381.98138427734375, 489.805419921875), new(383.61865234375, 486.40106201171875), new(379.064697265625, 493.7556457519531), new(371.90069580078125, 491.9415588378906), new(368.96783447265625, 493.451171875), new(366.3587951660156, 494.5915832519531), 1, 1) };
        yield return new object[] { new ClipFixture(new(377.8294677734375, 495.076904296875), new(380.0453796386719, 492.69927978515625), new(381.98138427734375, 489.805419921875), new(383.61865234375, 486.40106201171875), new(379.064697265625, 493.7556457519531), new(371.3619079589844, 493.8326110839844), new(366.50872802734375, 495.2229919433594), new(362.0657958984375, 496.1458129882813), 1, 1) };
        yield return new object[] { new ClipFixture(new(379.064697265625, 493.7556457519531), new(371.90069580078125, 491.9415588378906), new(368.96783447265625, 493.451171875), new(366.3587951660156, 494.5915832519531), new(379.064697265625, 493.7556457519531), new(371.3619079589844, 493.8326110839844), new(366.50872802734375, 495.2229919433594), new(362.0657958984375, 496.1458129882813), 0, 1) };
        yield return new object[] { new ClipFixture(new(608.7642211914063, 855.5934448242188), new(608.6810302734375, 855.288330078125), new(608.5828857421875, 855.0850830078125), new(608.47265625, 855.011962890625), new(608.81689453125, 855.5904541015625), new(608.7009887695313, 855.386474609375), new(608.5858154296875, 855.193115234375), new(608.47265625, 855.011962890625), 1, 2) };
        yield return new object[] { new ClipFixture(new(602.1428833007813, 859.0895385742188), new(607.4638061523438, 858.4710693359375), new(614.4444580078125, 855.14404296875), new(608.3931884765625, 855.6187133789063), new(608.3871459960938, 864.779541015625), new(609.6311645507813, 860.09716796875), new(608.9767456054688, 852.512939453125), new(607.8642578125, 855.7709350585938), 2, 2) };
        yield return new object[] { new ClipFixture(new(608.3871459960938, 864.779541015625), new(609.6311645507813, 860.09716796875), new(608.9767456054688, 852.512939453125), new(607.8642578125, 855.7709350585938), new(611.2799682617188, 862.292236328125), new(610.607666015625, 857.74365234375), new(606.7666625976563, 851.5074462890625), new(606.7361450195313, 853.9833984375), 2, 2) };
        yield return new object[] { new ClipFixture(new(602.1428833007813, 859.0895385742188), new(607.4638061523438, 858.4710693359375), new(614.4444580078125, 855.14404296875), new(608.3931884765625, 855.6187133789063), new(611.2799682617188, 862.292236328125), new(610.607666015625, 857.74365234375), new(606.7666625976563, 851.5074462890625), new(606.7361450195313, 853.9833984375), 2, 2) };
        yield return new object[] { new ClipFixture(new(534.170654296875, 832.8574829101563), new(534.3781127929688, 832.078369140625), new(534.73828125, 832.8485107421875), new(534.170654296875, 832.8574829101563), new(534.3034057617188, 832.695068359375), new(534.2012536621094, 832.3760168457031), new(534.2515673828125, 832.5331616210938), new(534.1509399414063, 832.2188720703125), 1, 1) };
        yield return new object[] { new ClipFixture(new(576.0272827148438, 854.4729614257813), new(575.8976440429688, 855.9894409179688), new(576.928466796875, 870.5877685546875), new(577.4629516601563, 873.9253540039063), new(576.0455932617188, 854.9674072265625), new(574.2247924804688, 855.3988037109375), new(577.3884887695313, 863.1025390625), new(580.003662109375, 863.5904541015625), 2, 2) };
        yield return new object[] { new ClipFixture(new(284.86767013759504, 712.1320343559642), new(402.02495766297596, 829.2893218813454), new(591.9744513241425, 829.2893218813454), new(709.1317388495236, 712.1320343559643), new(290.8682611504764, 712.1320343559642), new(408.02554867585735, 829.2893218813454), new(597.9750423370239, 829.2893218813454), new(715.132329862405, 712.1320343559643), 1, 1) };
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

    private static void AssertOverlapBoundary((double FirstT, double SecondT) hit,
        V080.Curve<Coord2> first, V080.Curve<Coord2> second, double expectedFirstT, double expectedSecondT)
    {
        Assert.InRange(Math.Abs(hit.FirstT - expectedFirstT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hit.SecondT - expectedSecondT), 0d, 0.001d);
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.01d);
    }

    private static V080.Curve<Coord2> LineCurve(Coord2 start, Coord2 end)
        => V080.Curve<Coord2>.FromPoints(start,
            (start + (end - start) * (1d / 3d), start + (end - start) * (2d / 3d)), end);

    private static V031.Curve<Coord2> LineCurveV031(Coord2 start, Coord2 end)
        => V031.Curve<Coord2>.FromPoints(start,
            (start + (end - start) * (1d / 3d), start + (end - start) * (2d / 3d)), end);

    private static void AssertOverlapBoundaryV031((double FirstT, double SecondT) hit,
        V031.Curve<Coord2> first, V031.Curve<Coord2> second, double expectedFirstT, double expectedSecondT)
    {
        Assert.InRange(Math.Abs(hit.FirstT - expectedFirstT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hit.SecondT - expectedSecondT), 0d, 0.001d);
        Assert.True(first.PointAtPos(hit.FirstT).DistanceTo(second.PointAtPos(hit.SecondT)) < 0.01d);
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
        Assert.InRange(Math.Abs(hits[0].FirstT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[0].SecondT), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[1].FirstT - 1d), 0d, 0.001d);
        Assert.InRange(Math.Abs(hits[1].SecondT - 1d), 0d, 0.001d);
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

    private static void CheckFixture<TCurve>(ClipFixture fixture,
        Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, Coord2> evaluate)
    {
        var first = create(fixture.FirstStart, fixture.FirstControl1, fixture.FirstControl2, fixture.FirstEnd);
        var second = create(fixture.SecondStart, fixture.SecondControl1, fixture.SecondControl2, fixture.SecondEnd);
        var hits = intersect(first, second, 0.01d);
        Assert.Equal(fixture.ForwardCount, hits.Count);
        foreach (var hit in hits) Assert.True(evaluate(first, hit.FirstT).DistanceTo(evaluate(second, hit.SecondT)) < 0.02d);

        var reversed = intersect(second, first, 0.01d);
        Assert.Equal(fixture.ReverseCount, reversed.Count);
        foreach (var hit in reversed) Assert.True(evaluate(second, hit.FirstT).DistanceTo(evaluate(first, hit.SecondT)) < 0.02d);
    }

    private static void CheckNearbyFixtures<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect)
    {
        var fixtures = new[]
        {
            new ClipFixture(new(346.69864, 710.2048), new(350.41446, 706.8076), new(353.61026, 702.4266), new(356.28525, 698.20306), new(350.22574, 706.551), new(354.72943, 701.2933), new(358.0882, 695.26), new(361.0284, 690.2511), 0, 0),
            new ClipFixture(new(305.86907958984375, 882.2529296875), new(305.41015625, 880.7345581054688), new(303.0707092285156, 879.744140625), new(298.0640869140625, 875.537353515625), new(302.7962341308594, 879.1681518554688), new(299.5769348144531, 876.8582763671875), new(297.1976318359375, 874.7939453125), new(301.4282531738281, 878.26220703125), 0, 0),
            new ClipFixture(new(304.6919250488281, 880.6288452148438), new(304.2330017089844, 879.1104736328125), new(301.8935546875, 878.1200561523438), new(296.8869323730469, 873.9132690429688), new(301.61907958984375, 877.5440673828125), new(300.2510986328125, 876.6381225585938), new(298.3997802734375, 875.2341918945313), new(296.0204772949219, 873.1698608398438), 0, 0),
            new ClipFixture(new(436.15716552734375, 869.3236083984375), new(444.5263671875, 869.2921752929688), new(480.9628601074219, 854.3709106445313), new(490.6786804199219, 849.5614624023438), new(462.5539855957031, 861.322021484375), new(462.4580078125, 861.4293823242188), new(462.3710021972656, 861.5908813476563), new(462.3448486328125, 861.8137817382813), 0, 0)
        };
        foreach (var fixture in fixtures)
        {
            var first = create(fixture.FirstStart, fixture.FirstControl1, fixture.FirstControl2, fixture.FirstEnd);
            var second = create(fixture.SecondStart, fixture.SecondControl1, fixture.SecondControl2, fixture.SecondEnd);
            Assert.InRange(intersect(first, second, 0.01d).Count, 0, 9);
        }
    }

    private static void CheckCollinearPair(V080.Curve<Coord2> first, V080.Curve<Coord2> second,
        Func<V080.Curve<Coord2>, V080.Curve<Coord2>, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect)
    {
        var hits = intersect(first, second, 0.01d);
        Assert.Equal(2, hits.Count);
        var first0 = first.PointAtPos(hits[0].FirstT);
        var second0 = second.PointAtPos(hits[0].SecondT);
        var first1 = first.PointAtPos(hits[1].FirstT);
        var second1 = second.PointAtPos(hits[1].SecondT);
        Assert.True(first0.DistanceTo(second0) <= 0.1d);
        Assert.True(first1.DistanceTo(second1) <= 0.1d);
        Assert.True(first0.DistanceTo(second1) > 0.1d);
        Assert.True(first1.DistanceTo(second0) > 0.1d);
    }

    private static void CheckSingleIntersection<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, Coord2> evaluate)
    {
        var fragment = create(new(503.12144515225805, 515.6925644864517), new(521.5881487814031, 608.5309529306364), new(540.0548524105482, 701.369341374821), new(558.5270966048384, 794.2355841209692));
        var remaining = create(new(522.6328735351563, 613.7830200195313), new(544.3945922851563, 609.47509765625), new(565.159912109375, 598.8888549804688), new(582.0244140625, 582.0244140625));
        var hit = Assert.Single(intersect(fragment, remaining, 0.01d));
        var pos1 = evaluate(fragment, hit.FirstT);
        var pos2 = evaluate(remaining, hit.SecondT);
        Assert.True(pos1.DistanceTo(pos2) < 0.02d);
        var reverseHit = Assert.Single(intersect(remaining, fragment, 0.01d));
        var pos3 = evaluate(remaining, reverseHit.FirstT);
        var pos4 = evaluate(fragment, reverseHit.SecondT);
        Assert.True(pos3.DistanceTo(pos4) < 0.02d);
        Assert.True(pos2.DistanceTo(pos3) < 0.02d);
        Assert.True(pos1.DistanceTo(pos4) < 0.02d);
    }

    private static void CheckSectionIntersections<TCurve>(Func<Coord2, Coord2, Coord2, Coord2, TCurve> create,
        Func<TCurve, TCurve, double, IReadOnlyList<(double FirstT, double SecondT)>> intersect,
        Func<TCurve, double, double, TCurve> section,
        Func<TCurve, double, Coord2> evaluate)
    {
        var source = create(new(10d, 100d), new(90d, 30d), new(40d, 140d), new(220d, 220d));
        var first = section(source, 0.1d, 0.5d);
        var second = section(source, 0.4d, 0.8d);
        var hits = intersect(first, second, 0.1d);
        Assert.Equal(2, hits.Count);
        Assert.True(hits[0].SecondT < 0.01d);
        Assert.True(hits[1].FirstT > 0.99d);
        foreach (var hit in hits) Assert.True(evaluate(first, hit.FirstT).DistanceTo(evaluate(second, hit.SecondT)) < 0.1d);
    }

    public sealed record ClipFixture(Coord2 FirstStart, Coord2 FirstControl1, Coord2 FirstControl2, Coord2 FirstEnd,
        Coord2 SecondStart, Coord2 SecondControl1, Coord2 SecondControl2, Coord2 SecondEnd, int ForwardCount, int ReverseCount);

    public sealed record LineEndpointFixture(Coord2 FirstStart, Coord2 FirstEnd, Coord2 SecondStart, Coord2 SecondEnd,
        double FirstT, double SecondT, bool SourceAssertsParameters = false);
}
