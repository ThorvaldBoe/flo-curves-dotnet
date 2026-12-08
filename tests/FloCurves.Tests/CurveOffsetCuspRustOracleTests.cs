using System.Globalization;
using FloCurves.Geometry;
using FloCurves.Supplemental.V0_3_1.Bezier;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetCuspRustOracleTests
{
    [Fact]
    public void FeatureSplitOffsetMatchesPinnedRust031InteriorCusp()
    {
        var expected = LoadFixture("cusp-offset-0.3.1.csv")["offset"];
        var source = V031.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 0d), new(1d, 0d)), new(0d, 0d));
        var actual = V031.CurveOffset.Offset(source, 3d, 17d);

        Assert.Equal("some", expected.Status);
        Assert.Equal(1, expected.Count);
        AssertCurves(actual.Select(curve => curve.AllPoints()).ToArray(), expected, "0.3.1 offset");
    }

    // Exact 0.8.0 adaptive subdivision did not return within a 10-second process cap.
    // Its isolated source probe is retained as a generator and is deliberately excluded here.
    [Theory]
    [InlineData("offset")]
    [InlineData("scaling")]
    [InlineData("sampling")]
    public void OffsetMethodsMatchPinnedRust080InteriorCusp(string method)
    {
        var expected = LoadFixture("cusp-offset-0.8.0.csv")[method];
        var source = V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 0d), new(1d, 0d)), new(0d, 0d));
        IReadOnlyList<V080.Curve<Coord2>>? actual = method switch
        {
            "offset" => V080.CurveOffset.Offset(source, 3d, 17d),
            "scaling" => V080.CurveOffset.OffsetScaling(source, 3d, 17d),
            "sampling" => V080.CurveOffset.OffsetLmsSampling(source, t => 3d + 14d * t, _ => 0d, 16, 0.01d),
            _ => throw new ArgumentOutOfRangeException(nameof(method))
        };

        Assert.Equal("some", expected.Status);
        Assert.NotNull(actual);
        Assert.Equal(expected.Count, actual!.Count);
        AssertCurves(actual.Select(curve => curve.AllPoints()).ToArray(), expected, $"0.8.0 {method}");
    }

    private static Dictionary<string, OracleResult> LoadFixture(string filename)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename);
        var result = new Dictionary<string, OracleResult>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(',');
            var method = fields[0];
            if (fields.Length == 3)
            {
                result.Add(method, new OracleResult(fields[1], int.Parse(fields[2], CultureInfo.InvariantCulture), []));
                continue;
            }

            if (fields.Length != 10 || !result.TryGetValue(method, out var status))
                throw new FormatException($"Invalid cusp offset oracle row: {line}");
            var coordinates = fields.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            result[method] = status with { Segments = status.Segments.Append(new OracleSegment(
                int.Parse(fields[1], CultureInfo.InvariantCulture), coordinates)).ToArray() };
        }
        return result;
    }

    private static void AssertCurves(
        (Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End)[] actual,
        OracleResult expected, string context)
    {
        Assert.Equal(expected.Count, actual.Length);
        Assert.Equal(expected.Count, expected.Segments.Length);
        for (var index = 0; index < actual.Length; index++)
        {
            var curve = actual[index];
            var points = new[] { curve.Start, curve.Controls.Control1, curve.Controls.Control2, curve.End }
                .SelectMany(point => new[] { point.X, point.Y }).ToArray();
            Assert.Equal(index, expected.Segments[index].Index);
            Assert.Equal(8, expected.Segments[index].Coordinates.Length);
            for (var coordinate = 0; coordinate < points.Length; coordinate++)
            {
                var expectedValue = expected.Segments[index].Coordinates[coordinate];
                Assert.True(double.IsFinite(points[coordinate]), $"{context} segment {index} coordinate {coordinate} was not finite");
                Assert.True(Math.Abs(points[coordinate] - expectedValue) <= 1e-6d,
                    $"{context} segment {index} coordinate {coordinate}: actual {points[coordinate]:R}, Rust {expectedValue:R}");
            }
        }
    }

    private sealed record OracleResult(string Status, int Count, OracleSegment[] Segments);
    private sealed record OracleSegment(int Index, double[] Coordinates);
}
