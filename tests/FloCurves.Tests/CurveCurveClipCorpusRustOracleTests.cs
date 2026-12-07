using FloCurves.Tests;
using FloCurves.Internal;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipCorpusRustOracleTests
{
    [Fact]
    public void SharedEndpointsAndNearTangenciesAreNotReportedAsCurveOverlap()
    {
        var fixtures = CurveCurveClipTests.UpstreamClipFixtures()
            .Select(data => (CurveCurveClipTests.ClipFixture)data[0]).ToArray();
        foreach (var index in new[] { 4, 5, 11 })
        {
            var fixture = fixtures[index];
            Assert.Null(BezierOverlap.Find(fixture.FirstStart,
                (fixture.FirstControl1, fixture.FirstControl2), fixture.FirstEnd,
                fixture.SecondStart, (fixture.SecondControl1, fixture.SecondControl2), fixture.SecondEnd,
                use080Behavior: false));
            Assert.Null(BezierOverlap.Find(fixture.FirstStart,
                (fixture.FirstControl1, fixture.FirstControl2), fixture.FirstEnd,
                fixture.SecondStart, (fixture.SecondControl1, fixture.SecondControl2), fixture.SecondEnd,
                use080Behavior: true));
        }
    }
    [Theory]
    [MemberData(nameof(V031Cases))]
    public void MatchesPinned031RustForwardAndReverseResults(ClipCase fixture)
    {
        var first = Create031(fixture.Source.FirstStart, fixture.Source.FirstControl1,
            fixture.Source.FirstControl2, fixture.Source.FirstEnd);
        var second = Create031(fixture.Source.SecondStart, fixture.Source.SecondControl1,
            fixture.Source.SecondControl2, fixture.Source.SecondEnd);
        AssertHits(V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d), fixture.Forward,
            first.PointAtPos, second.PointAtPos, $"fixture {fixture.Index} forward");
        AssertHits(V031.BezierAlgorithms.CurveIntersectsCurveClip(second, first, 0.01d), fixture.Reverse,
            second.PointAtPos, first.PointAtPos, $"fixture {fixture.Index} reverse");
    }

    [Theory]
    [MemberData(nameof(V080Cases))]
    public void MatchesPinned080RustForwardAndReverseResults(ClipCase fixture)
    {
        var first = Create080(fixture.Source.FirstStart, fixture.Source.FirstControl1,
            fixture.Source.FirstControl2, fixture.Source.FirstEnd);
        var second = Create080(fixture.Source.SecondStart, fixture.Source.SecondControl1,
            fixture.Source.SecondControl2, fixture.Source.SecondEnd);
        AssertHits(V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d), fixture.Forward,
            first.PointAtPos, second.PointAtPos, $"fixture {fixture.Index} forward");
        AssertHits(V080.BezierAlgorithms.CurveIntersectsCurveClip(second, first, 0.01d), fixture.Reverse,
            second.PointAtPos, first.PointAtPos, $"fixture {fixture.Index} reverse");
    }

    public static IEnumerable<object[]> V031Cases() => LoadCases("0.3.1");
    public static IEnumerable<object[]> V080Cases() => LoadCases("0.8.0");
    [Theory]
    [MemberData(nameof(V031RandomCases))]
    public void MatchesPinned031RustRandomizedAndEdgeResults(ClipCase fixture)
    {
        var first = Create031(fixture.Source.FirstStart, fixture.Source.FirstControl1,
            fixture.Source.FirstControl2, fixture.Source.FirstEnd);
        var second = Create031(fixture.Source.SecondStart, fixture.Source.SecondControl1,
            fixture.Source.SecondControl2, fixture.Source.SecondEnd);
        AssertHits(V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d), fixture.Forward,
            first.PointAtPos, second.PointAtPos, $"random fixture {fixture.Index} forward");
        AssertHits(V031.BezierAlgorithms.CurveIntersectsCurveClip(second, first, 0.01d), fixture.Reverse,
            second.PointAtPos, first.PointAtPos, $"random fixture {fixture.Index} reverse");
    }

    [Theory]
    [MemberData(nameof(V080RandomCases))]
    public void MatchesPinned080RustRandomizedAndEdgeResults(ClipCase fixture)
    {
        var first = Create080(fixture.Source.FirstStart, fixture.Source.FirstControl1,
            fixture.Source.FirstControl2, fixture.Source.FirstEnd);
        var second = Create080(fixture.Source.SecondStart, fixture.Source.SecondControl1,
            fixture.Source.SecondControl2, fixture.Source.SecondEnd);
        AssertHits(V080.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d), fixture.Forward,
            first.PointAtPos, second.PointAtPos, $"random fixture {fixture.Index} forward");
        AssertHits(V080.BezierAlgorithms.CurveIntersectsCurveClip(second, first, 0.01d), fixture.Reverse,
            second.PointAtPos, first.PointAtPos, $"random fixture {fixture.Index} reverse");
    }

    public static IEnumerable<object[]> V031RandomCases() => LoadRandomCases("0.3.1");
    public static IEnumerable<object[]> V080RandomCases() => LoadRandomCases("0.8.0");

    private static IEnumerable<object[]> LoadRandomCases(string version)
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixturesDirectory = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var oracle = File.ReadLines(System.IO.Path.Combine(fixturesDirectory, $"curve-clip-random-{version}-{host}.csv"))
            .Select(ParseLine).ToDictionary(row => (row.Index, row.Direction), row => row.Hits);
        foreach (var line in File.ReadLines(System.IO.Path.Combine(fixturesDirectory, "curve-clip-random-inputs.csv")))
        {
            var fields = line.Split(',');
            if (fields.Length != 17) throw new FormatException($"Invalid random curve input row: {line}");
            var index = int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture);
            var points = new Coord2[8];
            for (var point = 0; point < points.Length; point++)
                points[point] = new Coord2(
                    double.Parse(fields[1 + point * 2], System.Globalization.CultureInfo.InvariantCulture),
                    double.Parse(fields[2 + point * 2], System.Globalization.CultureInfo.InvariantCulture));
            var forward = oracle[(index, 'F')];
            var reverse = oracle[(index, 'R')];
            var source = new CurveCurveClipTests.ClipFixture(points[0], points[1], points[2], points[3],
                points[4], points[5], points[6], points[7], forward.Length, reverse.Length);
            yield return [new ClipCase(index, source, forward, reverse)];
        }
    }

    private static IEnumerable<object[]> LoadCases(string version)
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", $"curve-clip-{version}-{host}.csv");
        var oracle = File.ReadLines(path).Select(ParseLine)
            .ToDictionary(row => (row.Index, row.Direction), row => row.Hits);

        var index = 0;
        foreach (var data in CurveCurveClipTests.UpstreamClipFixtures())
        {
            var source = (CurveCurveClipTests.ClipFixture)data[0];
            yield return [new ClipCase(index, source, oracle[(index, 'F')], oracle[(index, 'R')])];
            index++;
        }
    }

    private static (int Index, char Direction, ClipHit[] Hits) ParseLine(string line)
    {
        var fields = line.Split(',');
        var index = int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture);
        var direction = fields[1][0];
        var count = int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
        if (fields.Length != 3 + count * 2) throw new FormatException($"Invalid curve clip fixture row: {line}");
        var hits = new ClipHit[count];
        for (var hit = 0; hit < count; hit++)
        {
            var offset = 3 + hit * 2;
            hits[hit] = new ClipHit(
                double.Parse(fields[offset], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(fields[offset + 1], System.Globalization.CultureInfo.InvariantCulture));
        }
        return (index, direction, hits);
    }

    private static void AssertHits(IReadOnlyList<(double FirstT, double SecondT)> actual, ClipHit[] expected,
        Func<double, Coord2> firstPointAt, Func<double, Coord2> secondPointAt, string context)
    {
        Assert.True(actual.Count == expected.Length, $"{context}: expected {expected.Length} hits, got {actual.Count}: {string.Join("; ", actual.Select(hit => $"{hit.FirstT:R},{hit.SecondT:R}"))}");
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.InRange(Math.Abs(actual[index].FirstT - expected[index].FirstT), 0d, 1e-6d);
            Assert.InRange(Math.Abs(actual[index].SecondT - expected[index].SecondT), 0d, 1e-6d);
            Assert.InRange(firstPointAt(actual[index].FirstT).DistanceTo(secondPointAt(actual[index].SecondT)), 0d, 0.02d);
        }
    }

    private static V031.Curve<Coord2> Create031(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
        => V031.Curve<Coord2>.FromPoints(start, (control1, control2), end);

    private static V080.Curve<Coord2> Create080(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end)
        => V080.Curve<Coord2>.FromPoints(start, (control1, control2), end);

    public sealed record ClipCase(int Index, CurveCurveClipTests.ClipFixture Source, ClipHit[] Forward, ClipHit[] Reverse);
    public readonly record struct ClipHit(double FirstT, double SecondT);
}
