using System.Globalization;
using FloCurves;

namespace FloCurves.Tests;

public class PointSolverDistanceThresholdOracleTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Fact]
    public void V031UsesInclusiveSpatialAcceptanceAtTheExactDistanceBoundary()
        => AssertThresholdRows(
            (offset) => FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(
                new Coord2(0d, 0d), (new Coord2(1d / 3d, 0d), new Coord2(2d / 3d, 0d)), new Coord2(1d, 0d))
                .TForPoint(new Coord2(0.5d, offset)),
            rustResultColumn: 5);

    [Fact]
    public void V080UsesInclusiveSpatialAcceptanceAtTheExactDistanceBoundary()
        => AssertThresholdRows(
            (offset) => FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(
                new Coord2(0d, 0d), (new Coord2(1d / 3d, 0d), new Coord2(2d / 3d, 0d)), new Coord2(1d, 0d))
                .TForPoint(new Coord2(0.5d, offset)),
            rustResultColumn: 6);

    private static void AssertThresholdRows(Func<double, double?> solve, int rustResultColumn)
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "point-solver-distance-threshold.csv"))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(3, rows.Length);

        foreach (var row in rows)
        {
            var offset = double.Parse(row[1], Invariant);
            var actual = solve(offset);
            if (row[rustResultColumn] == "none")
            {
                Assert.Null(actual);
                continue;
            }

            Assert.True(actual.HasValue, $"{row[0]} offset {offset:R}: Rust returned {row[rustResultColumn]}, C# returned none.");
            var expected = double.Parse(row[rustResultColumn], Invariant);
            Assert.InRange(Math.Abs(actual!.Value - expected), 0d, 1e-12d);
            Assert.Equal(0.5d, actual.Value);
        }
    }
}
