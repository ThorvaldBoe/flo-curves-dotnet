using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveWalkingV080Tests
{
    [Fact]
    public void UnevenWalkDividesTheParameterIntervalAndSupportsMappedResults()
    {
        var curve = FixtureOne();
        var sections = CurveWalking.WalkCurveUnevenly(curve, 10).ToArray();
        Assert.Equal(10, sections.Length);
        Assert.Equal((0d, 0.1d), sections[0].OriginalCurveTValues());
        for (var index = 0; index < sections.Length; index++)
        {
            var range = sections[index].OriginalCurveTValues();
            Assert.InRange(Math.Abs(range.Min - index / 10d), 0d, 0.0001d);
            Assert.InRange(Math.Abs(range.Max - (index + 1) / 10d), 0d, 0.0001d);
        }
        Assert.Empty(CurveWalking.WalkCurveUnevenly(curve, 0));
        var mapped = CurveWalking.WalkCurveEvenlyMap(curve, 1d, 0.1d, section => section.OriginalCurveTValues()).ToArray();
        Assert.True(mapped.Length > 1);
        Assert.Equal(1d, mapped[^1].Max);
    }

    [Theory]
    [MemberData(nameof(EvenWalkCases))]
    public void EvenWalkKeepsChordStepsWithinTolerance(Curve<Coord2> curve, double distance, double maxError, double totalError)
    {
        var sections = CurveWalking.WalkCurveEvenly(curve, distance, maxError).ToArray();
        Assert.NotEmpty(sections);
        var lastT = 0d;
        var totalLength = 0d;
        foreach (var section in sections)
        {
            var (_, tMax) = section.OriginalCurveTValues();
            Assert.True(tMax > lastT);
            lastT = tMax;
            var chordLength = section.ChordLength();
            Assert.True(Math.Abs(chordLength - distance) <= maxError || (tMax >= 1d && chordLength <= distance));
            totalLength += chordLength;
        }
        Assert.Equal(1d, sections[^1].OriginalCurveTValues().Max);
        Assert.True(Math.Abs(totalLength - curve.CurveLength(0.1d)) < totalError);
    }

    [Fact]
    public void PointWalkReturnsOneFinalSection()
    {
        var point = new Coord2(412d, 500d);
        var curve = Curve<Coord2>.FromPoints(point, (point, point), point);
        var sections = CurveWalking.WalkCurveEvenly(curve, 1d, 0.1d).ToArray();
        Assert.Single(sections);
        Assert.Equal((0d, 1d), sections[0].OriginalCurveTValues());
    }

    [Fact]
    public void VaryingWalkUsesEachRequestedStepAndThenKeepsTheLastOne()
    {
        var curve = FixtureOne();
        var sections = CurveWalking.WalkCurveEvenly(curve, 1d, 0.1d).VaryBy(Enumerable.Range(0, 10000).Select(index => new[] { 1d, 2d, 3d }[index % 3])).ToArray();
        Assert.True(sections.Length > 3);
        var totalChordLength = 0d;
        for (var index = 0; index < sections.Length - 1; index++)
        {
            var expectedDistance = new[] { 1d, 2d, 3d }[index % 3];
            var chordLength = sections[index].ChordLength();
            Assert.InRange(Math.Abs(chordLength - expectedDistance), 0d, 0.1d);
            totalChordLength += chordLength;
        }
        Assert.Equal(1d, sections[^1].OriginalCurveTValues().Max);
        Assert.True(Math.Abs(totalChordLength - curve.CurveLength(0.1d)) < 4d);
    }

    [Theory]
    [MemberData(nameof(LengthCases))]
    public void AdaptiveLengthMatchesPinnedRustOutputs(int caseId, Curve<Coord2> curve, bool isPoint)
    {
        var fixture = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-length-rust-0.8.0.csv"))
            .Single(line => line.StartsWith($"case,{caseId},", StringComparison.Ordinal))
            .Split(',');
        Assert.Equal(4, fixture.Length);
        var expectedAdaptive = double.Parse(fixture[2], System.Globalization.CultureInfo.InvariantCulture);
        var expectedSubdivision = double.Parse(fixture[3], System.Globalization.CultureInfo.InvariantCulture);
        var polylineLength = CurveWalking.WalkCurveUnevenly(curve, 1000).Sum(section => section.ChordLength());
        var adaptiveLength = curve.CurveLength(0.5d);

        Assert.InRange(Math.Abs(adaptiveLength - expectedAdaptive), 0d, 1e-8);
        Assert.InRange(Math.Abs(polylineLength - expectedSubdivision), 0d, 1e-8);
        Assert.True(Math.Abs(expectedAdaptive - expectedSubdivision) < 1d);
        if (isPoint) Assert.True(Math.Abs(adaptiveLength) < 0.1d);
    }

    [Fact]
    public void FiniteVariableStepSequenceKeepsTheLastStepForBothWalkerApis()
    {
        var curve = FixtureOne();
        var concrete = CurveWalking.WalkCurveEvenly(curve, 1d, 0.1d)
            .VaryBy(new[] { 1d, 2d }).ToArray();
        var generic = CurveWalking.WalkCurveEvenly<Curve<Coord2>, Coord2>(curve, 1d, 0.1d)
            .VaryBy(new[] { 1d, 2d }).ToArray();

        AssertFiniteWalk(concrete,
            static section => section.ChordLength(),
            static section => section.OriginalCurveTValues());
        AssertFiniteWalk(generic,
            static section => section.ChordLength(),
            static section => section.OriginalCurveTValues());

        static void AssertFiniteWalk<TSection>(
            IReadOnlyList<TSection> sections,
            Func<TSection, double> chordLength,
            Func<TSection, (double Min, double Max)> tValues)
        {
            Assert.Equal(141, sections.Count);
            Assert.InRange(Math.Abs(tValues(sections[0]).Max - 0.03763436431978988d), 0d, 1e-14d);
            Assert.InRange(Math.Abs(tValues(sections[1]).Max - 0.06594890708816556d), 0d, 1e-14d);
            for (var index = 0; index < sections.Count - 1; index++)
            {
                var expectedDistance = index == 0 ? 1d : 2d;
                Assert.InRange(Math.Abs(chordLength(sections[index]) - expectedDistance), 0d, 0.1d);
            }
            Assert.Equal(1d, tValues(sections[^1]).Max);
        }
    }

    public static IEnumerable<object[]> LengthCases()
    {
        var point = new Coord2(412d, 500d);
        yield return new object[] { 0, Curve<Coord2>.FromPoints(point, (point, point), point), true };
        yield return new object[] { 1, FixtureOne(), false };
        yield return new object[]
        {
            2, Curve<Coord2>.FromPoints(new(987.7637d, 993.9645d),
                (new(991.1699d, 994.0231d), new(1043.5605d, 853.44885d)), new(1064.9473d, 994.277d)), false
        };
        yield return new object[]
        {
            3, Curve<Coord2>.FromPoints(new(170.83203d, 534.28906d),
                (new(140.99219d, 492.1289d), new(0.52734375d, 478.67188d)), new(262.95313d, 533.2656d)), false
        };
        yield return new object[]
        {
            4, Curve<Coord2>.FromPoints(new(170.83203d, 534.28906d),
                (new(35.15625d, 502.65625d), new(0.52734375d, 478.67188d)), new(262.95313d, 533.2656d)), false
        };
    }
    public static IEnumerable<object[]> EvenWalkCases()
    {
        yield return new object[] { FixtureOne(), 1d, 0.1d, 4d };
        yield return new object[] { Curve<Coord2>.FromPoints(new(170.83203d, 534.28906d), (new(140.99219d, 492.1289d), new(0.52734375d, 478.67188d)), new(262.95313d, 533.2656d)), 1d, 0.1d, 4d };
        yield return new object[] { Curve<Coord2>.FromPoints(new(987.7637d, 993.9645d), (new(991.1699d, 994.0231d), new(1043.5605d, 853.44885d)), new(1064.9473d, 994.277d)), 1d, 0.1d, 4d };
        yield return new object[] { Curve<Coord2>.FromPoints(new(222.37538991853827d, 99.16540392815092d), (new(224.47523575883392d, 100.31557953334229d), new(223.19303980237945d, 101.8075327562316d)), new(225.42363518033414d, 99.716688142193d)), 1d, 0.1d, 4d };
        yield return new object[] { Curve<Coord2>.FromPoints(new(128.51366414207797d, 100.43540868606826d), (new(128.8517120419268d, 100.53996562501626d), new(131.79687993559304d, 99.36123524249854d)), new(131.8239019605053d, 99.36980615298116d)), 1d, 0.1d, 4d };
        yield return new object[] { Curve<Coord2>.FromPoints(new(771.375d, 195.0959930419922d), (new(771.375d, 195.0959930419922d), new(629.2169799804688d, 161.80499267578125d)), new(622.0430297851563d, 160.3459930419922d)), 2d, 0.5d, 16d };
    }

    private static Curve<Coord2> FixtureOne()
        => Curve<Coord2>.FromPoints(new(412d, 500d), (new(412d, 500d), new(163d, 504d)), new(308d, 665d));
}
