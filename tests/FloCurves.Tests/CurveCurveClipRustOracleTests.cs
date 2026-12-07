using FloCurves.V0_8_0.Bezier;
using V031 = FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipRustOracleTests
{
    [Theory]
    [MemberData(nameof(PinnedUpstreamCases))]
    public void MatchesPinned031RustIntersectionParameters(ClipCase fixture)
    {
        var first = Create031(fixture.First);
        var second = Create031(fixture.Second);
        var actual = V031.BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d);

        Assert.Equal(fixture.Expected.Length, actual.Count);
        for (var index = 0; index < fixture.Expected.Length; index++)
        {
            Assert.InRange(Math.Abs(actual[index].FirstT - fixture.Expected[index].FirstT), 0d, 1e-6d);
            Assert.InRange(Math.Abs(actual[index].SecondT - fixture.Expected[index].SecondT), 0d, 1e-6d);
            Assert.InRange(first.PointAtPos(actual[index].FirstT).DistanceTo(second.PointAtPos(actual[index].SecondT)), 0d, 0.01d);
        }
    }

    [Theory]
    [MemberData(nameof(PinnedUpstreamCases))]
    public void MatchesPinned080RustIntersectionParameters(ClipCase fixture)
    {
        var first = Create(fixture.First);
        var second = Create(fixture.Second);
        var actual = BezierAlgorithms.CurveIntersectsCurveClip(first, second, 0.01d);

        Assert.Equal(fixture.Expected.Length, actual.Count);
        for (var index = 0; index < fixture.Expected.Length; index++)
        {
            Assert.InRange(Math.Abs(actual[index].FirstT - fixture.Expected[index].FirstT), 0d, 1e-6d);
            Assert.InRange(Math.Abs(actual[index].SecondT - fixture.Expected[index].SecondT), 0d, 1e-6d);
            Assert.InRange(first.PointAtPos(actual[index].FirstT).DistanceTo(second.PointAtPos(actual[index].SecondT)), 0d, 0.01d);
        }
    }

    public static IEnumerable<object[]> PinnedUpstreamCases()
    {
        yield return [new ClipCase(
            [new(10d, 100d), new(90d, 30d), new(40d, 140d), new(220d, 220d)],
            [new(67.25d, 113.48d), new(146.18d, 85.98d), new(109.35d, 211.01d), new(181.38d, 199.44d)],
            [(0.534169066825028627d, 0.0678612133653558880d),
             (0.788275827408970731d, 0.605744616562066129d),
             (0.917336405241866992d, 0.992952580707601618d)] )];
        yield return [new ClipCase(
            [new(67.25d, 113.48d), new(155.03d, 82.90d), new(99.65d, 240.93d), new(210d, 190d)],
            [new(77.5d, 103.75d), new(97.5d, 132.5d), new(130d, 180d), new(220d, 220d)],
            [(0.0610214859962961778d, 0.0683470296812778433d),
             (0.544781005680175845d, 0.576608083882397038d),
             (0.892901756257928558d, 0.834650660411038747d)] )];
        yield return [new ClipCase(
            [new(80.317d, 107.796d), new(82.851d, 111.424d), new(85.591d, 115.301d), new(88.615d, 119.383d)],
            [new(81.248d, 109.971d), new(118.038d, 104.934d), new(122.245d, 142.970d), new(134.936d, 171.219d)],
            [(0.190799776988632597d, 0.00493682273151943921d)] )];
        yield return [new ClipCase(
            [new(81.248d, 109.971d), new(118.038d, 104.934d), new(122.245d, 142.970d), new(134.936d, 171.219d)],
            [new(80.317d, 107.796d), new(82.851d, 111.424d), new(85.591d, 115.301d), new(88.615d, 119.383d)],
            [(0.00493678684300104340d, 0.190799276566413739d)] )];
    }

    private static V031.Curve<Coord2> Create031(Coord2[] points)
        => V031.Curve<Coord2>.FromPoints(points[0], (points[1], points[2]), points[3]);

    private static Curve<Coord2> Create(Coord2[] points)
        => Curve<Coord2>.FromPoints(points[0], (points[1], points[2]), points[3]);

    public sealed record ClipCase(Coord2[] First, Coord2[] Second, (double FirstT, double SecondT)[] Expected);
}
