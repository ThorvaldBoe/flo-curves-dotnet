using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetEndpointTangentSweepTests
{
    private static readonly double[] Epsilons = [0d, 1e-2d, 1e-3d, 1e-4d, 9e-5d, 8e-5d, 7e-5d, 6e-5d, 5e-5d,
        2e-5d, 1e-5d, 1e-6d, 1e-7d, 8e-8d, 5e-8d, 2e-8d, 1e-8d, 1e-9d];
    private static readonly string[] EpsilonNames = ["0e0", "1e-2", "1e-3", "1e-4", "9e-5", "8e-5", "7e-5", "6e-5", "5e-5",
        "2e-5", "1e-5", "1e-6", "1e-7", "8e-8", "5e-8", "2e-8", "1e-8", "1e-9"];

    [Fact]
    public void V031OffsetMatchesPinnedTagAcrossZeroToNearZeroEndpointTangents()
    {
        var expected = ReadFixture("offset-endpoint-tangent-sweep-0.3.1.csv");
        Assert.Equal(ExpectedCounts(
            ("start", [1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1]),
            ("end",   [1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1])),
            expected.ToDictionary(pair => pair.Key, pair => pair.Value.Segments.Length));

        foreach (var (name, input) in expected)
        {
            var epsilon = input.Epsilon;
            var curve = name.StartsWith("start_", StringComparison.Ordinal)
                ? V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(epsilon, 0d), new(1d, 1d)), new(2d, 0d))
                : V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d - epsilon, 0d)), new(2d, 0d));
            var actual = V031.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(input.Segments, actual.Select(Points).ToArray(), name);
        }
    }

    [Fact]
    public void V080OffsetMatchesPublishedArchiveAcrossZeroToNearZeroEndpointTangents()
    {
        var expected = ReadFixture("offset-endpoint-tangent-sweep-0.8.0.csv");
        Assert.Equal(ExpectedCounts(
            ("start", [3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 4, 4, 4]),
            ("end",   [2, 3, 3, 3, 5, 5, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4])),
            expected.ToDictionary(pair => pair.Key, pair => pair.Value.Segments.Length));

        foreach (var (name, input) in expected)
        {
            var epsilon = input.Epsilon;
            var curve = name.StartsWith("start_", StringComparison.Ordinal)
                ? V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(epsilon, 0d), new(1d, 1d)), new(2d, 0d))
                : V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d - epsilon, 0d)), new(2d, 0d));
            var actual = V080.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(input.Segments, actual.Select(Points).ToArray(), name);
        }
    }

    private static Dictionary<string, OracleCase> ReadFixture(string filename)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename);
        var cases = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "case")
            .ToDictionary(fields => fields[1], fields => new OracleCase(
                double.Parse(fields[2], CultureInfo.InvariantCulture),
                int.Parse(fields[3], CultureInfo.InvariantCulture)), StringComparer.Ordinal);
        var segments = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "segment")
            .GroupBy(fields => fields[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields =>
            {
                Assert.Equal(11, fields.Length);
                return (Index: int.Parse(fields[2], CultureInfo.InvariantCulture),
                    Points: fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
            }).OrderBy(item => item.Index).ToArray(), StringComparer.Ordinal);
        foreach (var (name, input) in cases)
        {
            var rows = segments[name];
            Assert.Equal(input.Segments.Length, rows.Length);
            Assert.Equal(Enumerable.Range(0, rows.Length), rows.Select(item => item.Index));
            Assert.Contains(input.Epsilon, Epsilons);
            input.Segments = rows.Select(item => item.Points).ToArray();
        }
        return cases;
    }

    private static Dictionary<string, int> ExpectedCounts(params (string Side, int[] Counts)[] sides)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (side, counts) in sides)
        {
            Assert.Equal(EpsilonNames.Length, counts.Length);
            for (var index = 0; index < counts.Length; index++)
                result.Add($"{side}_{EpsilonNames[index]}", counts[index]);
        }
        return result;
    }

    private static double[] Points(V031.Curve<Coord2> curve)
        => [curve.StartPoint.X, curve.StartPoint.Y,
            curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
            curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
            curve.EndPoint.X, curve.EndPoint.Y];

    private static double[] Points(V080.Curve<Coord2> curve)
        => [curve.StartPoint.X, curve.StartPoint.Y,
            curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
            curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
            curve.EndPoint.X, curve.EndPoint.Y];

    private static void AssertMatches(double[][] expected, double[][] actual, string name)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var segment = 0; segment < actual.Length; segment++)
        {
            Assert.Equal(8, expected[segment].Length);
            Assert.Equal(8, actual[segment].Length);
            for (var coordinate = 0; coordinate < 8; coordinate++)
                Assert.True(Math.Abs(expected[segment][coordinate] - actual[segment][coordinate]) <= 1e-6d,
                    $"{name}, segment {segment}, coordinate {coordinate}: Rust {expected[segment][coordinate]:R}, C# {actual[segment][coordinate]:R}.");
        }
    }

    private sealed class OracleCase(double epsilon, int count)
    {
        public double Epsilon { get; } = epsilon;
        public double[][] Segments { get; set; } = new double[count][];
    }
}
