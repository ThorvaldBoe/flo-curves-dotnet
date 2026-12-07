using FloCurves.Supplemental.V0_3_1.Bezier;
using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class OffsetRustOracleV031Tests
{
    [Fact]
    public void FeatureSplitOffsetMatchesPinnedRustOutputs()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "offset-oracle-0.3.1-windows.csv");
        var expected = File.ReadLines(path).Select(Parse).GroupBy(row => row.Case)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());
        foreach (var (caseIndex, rows) in expected)
        {
            var source = CreateSource(caseIndex);
            var actual = CurveOffset.Offset(source, 3d, 17d);
            Assert.Equal(rows.Length, actual.Count);
            for (var segment = 0; segment < rows.Length; segment++)
            {
                var points = actual[segment].AllPoints();
                var actualPoints = new[]
                {
                    points.Start, points.Controls.Control1, points.Controls.Control2, points.End
                }.SelectMany(point => new[] { point.X, point.Y }).ToArray();
                Assert.Equal(8, rows[segment].Points.Length);
                for (var coordinate = 0; coordinate < actualPoints.Length; coordinate++)
                {
                    var actualCoordinate = actualPoints[coordinate];
                    var expectedCoordinate = rows[segment].Points[coordinate];
                    if (double.IsNaN(expectedCoordinate))
                        Assert.True(double.IsNaN(actualCoordinate), $"case {caseIndex}, segment {segment}, coordinate {coordinate}: expected NaN, got {actualCoordinate:R}");
                    else if (double.IsInfinity(expectedCoordinate))
                        Assert.Equal(expectedCoordinate, actualCoordinate);
                    else
                        Assert.True(Math.Abs(actualCoordinate - expectedCoordinate) <= 1e-6d, $"case {caseIndex}, segment {segment}, coordinate {coordinate}: actual {actualCoordinate:R}, Rust {expectedCoordinate:R}");
                }
            }
        }
    }

    private static OracleRow Parse(string line)
    {
        var fields = line.Split(',');
        if (fields.Length != 10) throw new FormatException($"Invalid 0.3.1 offset oracle row: {line}");
        return new OracleRow(int.Parse(fields[0], CultureInfo.InvariantCulture),
            int.Parse(fields[1], CultureInfo.InvariantCulture),
            fields.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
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

    private sealed record OracleRow(int Case, int Segment, double[] Points);
}