using System.Globalization;
using FloCurves;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetFeatureSpanDirectionTests
{
    [Fact]
    public void V031LegacyOffsetMatchesPinnedForwardAndReversedDoubleInflectionOutputs()
    {
        var expected = ReadFixture("offset-double-inflection-direction-0.3.1.csv");
        foreach (var (name, reverse) in new[] { ("forward", false), ("reverse", true) })
        {
            var curve = Source031(reverse);
            var features = V031.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("DoubleInflectionPoint", features.Kind.ToString());
            Assert.Equal(reverse, features.FirstT > features.SecondT);

            var actual = V031.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(item =>
                (item.StartPoint, item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)).ToArray(), name);
        }
    }

    [Fact]
    public void V080ScalingMatchesPinnedForwardAndReversedDoubleInflectionOutputs()
    {
        var expected = ReadFixture("offset-double-inflection-direction-0.8.0.csv");
        foreach (var (name, reverse) in new[] { ("forward", false), ("reverse", true) })
        {
            var curve = Source080(reverse);
            var features = V080.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("DoubleInflectionPoint", features.Kind.ToString());
            Assert.Equal(reverse, features.FirstT > features.SecondT);

            var actual = V080.CurveOffset.OffsetScaling(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(item =>
                (item.StartPoint, item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)).ToArray(), name);
        }
    }

    [Fact]
    public void V031LegacyOffsetMatchesPinnedForwardAndReversedLoopOutputs()
    {
        var expected = ReadFixture("offset-loop-direction-0.3.1.csv");
        foreach (var (name, reverse) in new[] { ("forward", false), ("reverse", true) })
        {
            var curve = SourceLoop031(reverse);
            var features = V031.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("Loop", features.Kind.ToString());
            Assert.NotEqual(features.FirstT, features.SecondT);

            var actual = V031.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(item =>
                (item.StartPoint, item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)).ToArray(), name);
        }
    }

    [Fact]
    public void V080ScalingMatchesPinnedForwardAndReversedLoopOutputs()
    {
        var expected = ReadFixture("offset-loop-direction-0.8.0.csv");
        foreach (var (name, reverse) in new[] { ("forward", false), ("reverse", true) })
        {
            var curve = SourceLoop080(reverse);
            var features = V080.BezierAlgorithms.FeaturesForCurve(curve, 0.01d);
            Assert.Equal("Loop", features.Kind.ToString());
            Assert.NotEqual(features.FirstT, features.SecondT);

            var actual = V080.CurveOffset.OffsetScaling(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(item =>
                (item.StartPoint, item.ControlPoints.Control1, item.ControlPoints.Control2, item.EndPoint)).ToArray(), name);
        }
    }

    private static Dictionary<string, (int Segment, double[] Coordinates)[]> ReadFixture(string filename)
        => File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename))
            .Select(line => line.Split(','))
            .GroupBy(fields => fields[0], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields =>
                (int.Parse(fields[1], CultureInfo.InvariantCulture),
                    fields.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()))
                .OrderBy(row => row.Item1).ToArray(), StringComparer.Ordinal);

    private static void AssertMatches((int Segment, double[] Coordinates)[] expected,
        (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)[] actual, string name)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < actual.Length; index++)
        {
            Assert.Equal(index, expected[index].Segment);
            var points = new[] { actual[index].Start, actual[index].Control1, actual[index].Control2, actual[index].End };
            Assert.Equal(8, expected[index].Coordinates.Length);
            for (var coordinate = 0; coordinate < 4; coordinate++)
            {
                AssertNear(expected[index].Coordinates[coordinate * 2], points[coordinate].X,
                    $"{name}, segment {index}, point {coordinate} x");
                AssertNear(expected[index].Coordinates[coordinate * 2 + 1], points[coordinate].Y,
                    $"{name}, segment {index}, point {coordinate} y");
            }
        }
    }

    private static V031.Curve<Coord2> Source031(bool reverse)
        => reverse
            ? V031.Curve<Coord2>.FromPoints(new(-5d, -2d), (new(-3d, 0d), new(-4d, 0d)), new(0d, 0d))
            : V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(-4d, 0d), new(-3d, 0d)), new(-5d, -2d));

    private static V080.Curve<Coord2> Source080(bool reverse)
        => reverse
            ? V080.Curve<Coord2>.FromPoints(new(-5d, -2d), (new(-3d, 0d), new(-4d, 0d)), new(0d, 0d))
            : V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(-4d, 0d), new(-3d, 0d)), new(-5d, -2d));

    private static V031.Curve<Coord2> SourceLoop031(bool reverse)
        => reverse
            ? V031.Curve<Coord2>.FromPoints(new(249d, 136d), (new(73d, 221d), new(292d, 199d)), new(148d, 151d))
            : V031.Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));

    private static V080.Curve<Coord2> SourceLoop080(bool reverse)
        => reverse
            ? V080.Curve<Coord2>.FromPoints(new(249d, 136d), (new(73d, 221d), new(292d, 199d)), new(148d, 151d))
            : V080.Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(expected - actual) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
