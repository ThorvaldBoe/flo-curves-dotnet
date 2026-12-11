using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetDegenerateCurveOracleTests
{
    [Fact]
    public void V031ConstantCurveOffsetMatchesPinnedTag()
    {
        var expected = ReadFixture("offset-degenerate-0.3.1.csv");
        var curve = V031.Curve<Coord2>.FromPoints(new(1d, 1d), (new(1d, 1d), new(1d, 1d)), new(1d, 1d));
        foreach (var (name, start, end) in new[] { ("zero", 0d, 0d), ("varying", 0.25d, 1.5d) })
        {
            Assert.Equal(start, expected[name].Start);
            Assert.Equal(end, expected[name].End);
            var actual = V031.CurveOffset.Offset(curve, start, end);
            AssertMatches(expected[name].Segments, actual.Select(segment => new[]
            {
                segment.StartPoint.X, segment.StartPoint.Y,
                segment.ControlPoints.Control1.X, segment.ControlPoints.Control1.Y,
                segment.ControlPoints.Control2.X, segment.ControlPoints.Control2.Y,
                segment.EndPoint.X, segment.EndPoint.Y
            }).ToArray(), name);
        }
    }

    [Fact]
    public void V080ConstantCurveOffsetMatchesPublishedArchive()
    {
        var expected = ReadFixture("offset-degenerate-0.8.0.csv");
        var curve = V080.Curve<Coord2>.FromPoints(new(1d, 1d), (new(1d, 1d), new(1d, 1d)), new(1d, 1d));
        foreach (var (name, start, end) in new[] { ("zero", 0d, 0d), ("varying", 0.25d, 1.5d) })
        {
            Assert.Equal(start, expected[name].Start);
            Assert.Equal(end, expected[name].End);
            var actual = V080.CurveOffset.Offset(curve, start, end);
            AssertMatches(expected[name].Segments, actual.Select(segment => new[]
            {
                segment.StartPoint.X, segment.StartPoint.Y,
                segment.ControlPoints.Control1.X, segment.ControlPoints.Control1.Y,
                segment.ControlPoints.Control2.X, segment.ControlPoints.Control2.Y,
                segment.EndPoint.X, segment.EndPoint.Y
            }).ToArray(), name);
        }
    }

    private static Dictionary<string, (double Start, double End, double[][] Segments)> ReadFixture(string filename)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename);
        var cases = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "case")
            .ToDictionary(fields => fields[1], fields =>
                (double.Parse(fields[2], CultureInfo.InvariantCulture), double.Parse(fields[3], CultureInfo.InvariantCulture),
                    int.Parse(fields[4], CultureInfo.InvariantCulture)), StringComparer.Ordinal);
        var segments = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "segment")
            .GroupBy(fields => fields[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields =>
            {
                Assert.Equal(0, int.Parse(fields[2], CultureInfo.InvariantCulture));
                return fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            }).ToArray(), StringComparer.Ordinal);
        return cases.ToDictionary(pair => pair.Key,
            pair =>
            {
                Assert.Equal(pair.Value.Item3, segments[pair.Key].Length);
                return (pair.Value.Item1, pair.Value.Item2, segments[pair.Key]);
            }, StringComparer.Ordinal);
    }

    private static void AssertMatches(double[][] expected, double[][] actual, string name)
    {
        Assert.Equal(expected.Length, actual.Length);
        foreach (var (expectedSegment, actualSegment, segmentIndex) in expected.Zip(actual).Select((pair, index) => (pair.First, pair.Second, index)))
        {
            Assert.Equal(8, expectedSegment.Length);
            Assert.Equal(8, actualSegment.Length);
            for (var coordinate = 0; coordinate < expectedSegment.Length; coordinate++)
            {
                if (double.IsNaN(expectedSegment[coordinate]))
                    Assert.True(double.IsNaN(actualSegment[coordinate]), $"{name}, segment {segmentIndex}, coordinate {coordinate}: expected NaN, got {actualSegment[coordinate]:R}.");
                else
                    Assert.Equal(expectedSegment[coordinate], actualSegment[coordinate]);
            }
        }
    }
}
