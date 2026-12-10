using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingEdgeOracleV080Tests
{
    [Fact]
    public void EmptyPathWithDefaultZeroAndNegativeWidthsMatchesPinnedRust()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d), Array.Empty<PathSegment<Coord2>>());
        AssertCase("empty_default", path, 2d, new StrokeOptions());
        AssertCase("empty_zero_width", path, 0d, new StrokeOptions());
        AssertCase("empty_negative_width", path, -2d, new StrokeOptions());
    }

    [Fact]
    public void CurvedPathAccuracyAndBroadMinimumDistanceBoundariesMatchPinnedRust()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            new PathSegment<Coord2>(new Coord2(0d, 10d), new Coord2(10d, 10d), new Coord2(10d, 0d))
        ]);
        AssertCase("arch_default", path, 2d, new StrokeOptions());
        AssertCase("arch_tight_accuracy", path, 2d, new StrokeOptions().WithAccuracy(0.01d));
        AssertCase("arch_next_accuracy", path, 2d, new StrokeOptions().WithAccuracy(Math.BitIncrement(0.01d)));
        AssertCase("arch_infinite_accuracy", path, 2d, new StrokeOptions().WithAccuracy(double.PositiveInfinity));
        AssertCase("arch_infinite_width", path, double.PositiveInfinity, new StrokeOptions());
        AssertCase("arch_zero_min_sample", path, 2d, new StrokeOptions().WithMinSampleDistance(0d));
        AssertCase("arch_infinite_min_sample", path, 2d, new StrokeOptions().WithMinSampleDistance(double.PositiveInfinity));
    }

    [Fact]
    public void SmallCurvedPathDefaultMinimumSampleMatchesPinnedRust()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            new PathSegment<Coord2>(new Coord2(0d, 0.1d), new Coord2(0.1d, 0.1d), new Coord2(0.1d, 0d))
        ]);
        var tightFit = new StrokeOptions().WithAccuracy(0.00001d);
        AssertCase("small_arch_min_default", path, 0.02d, tightFit.WithMinSampleDistance(0.1d));
    }

    [Fact]
    public void SmallCurvedPathWithZeroMinimumSampleDistanceMatchesPinnedRust()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0d, 0d),
        [
            new PathSegment<Coord2>(new Coord2(0d, 0.1d), new Coord2(0.1d, 0.1d), new Coord2(0.1d, 0d))
        ]);
        var options = new StrokeOptions().WithAccuracy(0.00001d).WithMinSampleDistance(0d);
        AssertCase("small_arch_min_zero", path, 0.02d, options);
    }

    private static void AssertCase(string caseName, BezierPath<Coord2> source, double width, StrokeOptions options)
    {
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-stroke-edge-cases-0.8.0.csv"));
        var caseRow = lines.Single(line => line.StartsWith($"case,{caseName},", StringComparison.Ordinal)).Split(',');
        var expectedPathCount = int.Parse(caseRow[2], CultureInfo.InvariantCulture);
        var actual = PathStroking.StrokePath(source, width, options);
        Assert.Equal(expectedPathCount, actual.Count);

        var paths = lines.Where(line => line.StartsWith($"path,{caseName},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).OrderBy(fields => int.Parse(fields[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(expectedPathCount, paths.Length);
        for (var pathIndex = 0; pathIndex < actual.Count; pathIndex++)
        {
            var pathFields = paths[pathIndex];
            Assert.Equal(pathIndex, int.Parse(pathFields[2], CultureInfo.InvariantCulture));
            AssertPointClose(new Coord2(Number(pathFields[3]), Number(pathFields[4])), actual[pathIndex].StartPoint);

            var segments = lines.Where(line => line.StartsWith($"segment,{caseName},{pathIndex},", StringComparison.Ordinal))
                .Select(line => line.Split(',')).OrderBy(fields => int.Parse(fields[3], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(int.Parse(pathFields[5], CultureInfo.InvariantCulture), actual[pathIndex].Segments.Count);
            Assert.Equal(actual[pathIndex].Segments.Count, segments.Length);

            var currentStart = actual[pathIndex].StartPoint;
            for (var segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
            {
                var fields = segments[segmentIndex];
                Assert.Equal(segmentIndex, int.Parse(fields[3], CultureInfo.InvariantCulture));
                var expected = fields.Skip(4).Select(Number).ToArray();
                var segment = actual[pathIndex].Segments[segmentIndex];
                var actualCoordinates = new[]
                {
                    currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y
                };
                Assert.Equal(8, expected.Length);
                for (var coordinate = 0; coordinate < actualCoordinates.Length; coordinate++)
                {
                    AssertCoordinateClose(expected[coordinate], actualCoordinates[coordinate],
                        $"{caseName} path {pathIndex} segment {segmentIndex} coordinate {coordinate}");
                }
                currentStart = segment.EndPoint;
            }
        }
    }

    private static double Number(string value) => value switch
    {
        "inf" => double.PositiveInfinity,
        "-inf" => double.NegativeInfinity,
        _ => double.Parse(value, CultureInfo.InvariantCulture)
    };

    private static void AssertPointClose(Coord2 expected, Coord2 actual)
    {
        AssertCoordinateClose(expected.X, actual.X, "path start X");
        AssertCoordinateClose(expected.Y, actual.Y, "path start Y");
    }

    private static void AssertCoordinateClose(double expected, double actual, string context)
    {
        if (double.IsNaN(expected)) Assert.True(double.IsNaN(actual), $"{context}: expected NaN");
        else if (double.IsInfinity(expected)) Assert.Equal(expected, actual);
        else
        {
            Assert.True(double.IsFinite(actual), $"{context}: expected finite {expected:R}, got {actual:R}");
            Assert.InRange(Math.Abs(expected - actual), 0d, 1e-6d);
        }
    }
}
