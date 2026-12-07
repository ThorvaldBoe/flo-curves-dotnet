using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class OffsetRustOracleV080Tests
{
    [Fact]
    public void FeatureAndDegeneracyOffsetFamiliesMatchPinnedRustOutputs()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "offset-oracle-0.8.0-windows.csv");
        var expected = File.ReadLines(path).Select(Parse).GroupBy(row => (row.Case, row.Method))
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());

        foreach (var ((caseIndex, method), rows) in expected)
        {
            var source = CreateSource(caseIndex);
            var actual = method switch
            {
                "offset" => CurveOffset.Offset(source, 3d, 17d),
                "scaling" => CurveOffset.OffsetScaling(source, 3d, 17d),
                "sampling" => CurveOffset.OffsetLmsSampling(source, t => 3d + 14d * t, _ => 0d, 16, 0.01d),
                "subdivisions" => CurveOffset.OffsetLmsSubdivisions(source, t => 3d + 14d * t, _ => 0d,
                    new SubdivisionOffsetOptions()),
                _ => throw new InvalidDataException($"Unknown offset method '{method}'")
            };
            Assert.NotNull(actual);
            Assert.Equal(rows.Length, actual!.Count);
            for (var segment = 0; segment < rows.Length; segment++)
            {
                var points = actual[segment].AllPoints();
                var expectedPoints = rows[segment].Points;
                Assert.Equal(8, expectedPoints.Length);
                var actualPoints = new[]
                {
                    points.Start, points.Controls.Control1, points.Controls.Control2, points.End
                }.SelectMany(point => new[] { point.X, point.Y }).ToArray();
                for (var coordinate = 0; coordinate < actualPoints.Length; coordinate++)
                    Assert.InRange(Math.Abs(actualPoints[coordinate] - expectedPoints[coordinate]), 0d, 1e-6d);
            }
        }
    }

    private static OracleRow Parse(string line)
    {
        var fields = line.Split(',');
        if (fields.Length != 11) throw new FormatException($"Invalid offset oracle row: {line}");
        return new OracleRow(int.Parse(fields[0], CultureInfo.InvariantCulture), fields[1],
            int.Parse(fields[2], CultureInfo.InvariantCulture),
            fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
    }

    private static Curve<Coord2> CreateSource(int index) => index switch
    {
        0 => Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d)),
        1 => Curve<Coord2>.FromPoints(new(110d, 110d), (new(110d, 300d), new(500d, 300d)), new(500d, 110d)),
        2 => Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 100d), new(100d, -100d)), new(100d, 0d)),
        3 => Curve<Coord2>.FromPoints(new(534.170654296875d, 832.8574829101563d),
            (new(534.3781127929688d, 832.078369140625d), new(534.73828125d, 832.8485107421875d)),
            new(534.170654296875d, 832.8574829101563d)),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    private sealed record OracleRow(int Case, string Method, int Segment, double[] Points);
}
