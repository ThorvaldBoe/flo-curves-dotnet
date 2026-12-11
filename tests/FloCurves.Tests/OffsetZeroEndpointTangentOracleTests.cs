using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetZeroEndpointTangentOracleTests
{
    [Fact]
    public void V031OffsetMatchesPinnedTagForExactlyZeroEndpointTangents()
    {
        var expected = ReadFixture("offset-zero-endpoint-tangent-0.3.1.csv");
        foreach (var (name, curve) in new[]
        {
            ("zero_start_tangent", V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 0d), new(1d, 1d)), new(2d, 0d))),
            ("zero_end_tangent", V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d, 0d)), new(2d, 0d)))
        })
        {
            var actual = V031.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(Points).ToArray(), name);
        }
    }

    [Fact]
    public void V080OffsetMatchesPublishedArchiveForExactlyZeroEndpointTangents()
    {
        var expected = ReadFixture("offset-zero-endpoint-tangent-0.8.0.csv");
        foreach (var (name, curve) in new[]
        {
            ("zero_start_tangent", V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 0d), new(1d, 1d)), new(2d, 0d))),
            ("zero_end_tangent", V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d, 0d)), new(2d, 0d)))
        })
        {
            var actual = V080.CurveOffset.Offset(curve, 0.25d, 1.5d);
            AssertMatches(expected[name], actual.Select(Points).ToArray(), name);
        }
    }

    private static Dictionary<string, (double Start, double End, double[][] Segments)> ReadFixture(string filename)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename);
        var cases = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "case")
            .ToDictionary(fields => fields[1], fields =>
                (Start: double.Parse(fields[2], CultureInfo.InvariantCulture),
                 End: double.Parse(fields[3], CultureInfo.InvariantCulture),
                 Count: int.Parse(fields[4], CultureInfo.InvariantCulture)), StringComparer.Ordinal);
        var segments = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "segment")
            .GroupBy(fields => fields[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields =>
            {
                var index = int.Parse(fields[2], CultureInfo.InvariantCulture);
                return (Index: index, Coordinates: fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
            }).OrderBy(item => item.Index).ToArray(), StringComparer.Ordinal);
        return cases.ToDictionary(pair => pair.Key, pair =>
        {
            var rows = segments[pair.Key];
            Assert.Equal(pair.Value.Count, rows.Length);
            Assert.Equal(Enumerable.Range(0, rows.Length), rows.Select(item => item.Index));
            return (pair.Value.Start, pair.Value.End, rows.Select(item => item.Coordinates).ToArray());
        }, StringComparer.Ordinal);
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

    private static void AssertMatches((double Start, double End, double[][] Segments) expected, double[][] actual, string name)
    {
        Assert.Equal(0.25d, expected.Start);
        Assert.Equal(1.5d, expected.End);
        Assert.Equal(expected.Segments.Length, actual.Length);
        for (var segment = 0; segment < actual.Length; segment++)
        {
            Assert.Equal(8, expected.Segments[segment].Length);
            Assert.Equal(8, actual[segment].Length);
            for (var coordinate = 0; coordinate < 8; coordinate++)
                Assert.True(Math.Abs(expected.Segments[segment][coordinate] - actual[segment][coordinate]) <= 1e-6d,
                    $"{name}, segment {segment}, coordinate {coordinate}: Rust {expected.Segments[segment][coordinate]:R}, C# {actual[segment][coordinate]:R}.");
        }
    }
}
