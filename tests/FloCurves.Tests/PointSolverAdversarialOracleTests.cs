using System.Globalization;
using FloCurves.Internal;

namespace FloCurves.Tests;

public class PointSolverAdversarialOracleTests
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [Fact]
    public void V031MonotoneXEndpointAndPlateauProfilesMatchPinnedRust()
        => AssertV031("point-solver-adversarial-0.3.1.csv");

    [Fact]
    public void V080MonotoneXEndpointAndPlateauProfilesMatchPinnedRust()
        => AssertV080("point-solver-adversarial-0.8.0.csv");

    private static void AssertV031(string fixture)
    {
        var rows = ReadRows(fixture);
        Assert.Equal(128, rows.Length);
        foreach (var row in rows)
        {
            var profile = int.Parse(row[0], Invariant);
            var name = row[1];
            var sample = int.Parse(row[2], Invariant);
            var t = double.Parse(row[3], Invariant);
            var x1 = double.Parse(row[4], Invariant);
            var x2 = double.Parse(row[5], Invariant);
            var curve = FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(
                new Coord2(0d, 0d), (new Coord2(x1, 1d), new Coord2(x2, -1d)), new Coord2(1d, 0.25d));
            var actual = curve.TForPoint(curve.PointAtPos(t));
            AssertOracleValue(row[6], actual, $"0.3.1 profile={profile}:{name}, sample={sample}, t={t:R}");
        }
    }

    private static void AssertV080(string fixture)
    {
        var rows = ReadRows(fixture);
        Assert.Equal(128, rows.Length);
        foreach (var row in rows)
        {
            var profile = int.Parse(row[0], Invariant);
            var name = row[1];
            var sample = int.Parse(row[2], Invariant);
            var t = double.Parse(row[3], Invariant);
            var x1 = double.Parse(row[4], Invariant);
            var x2 = double.Parse(row[5], Invariant);
            var curve = FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(
                new Coord2(0d, 0d), (new Coord2(x1, 1d), new Coord2(x2, -1d)), new Coord2(1d, 0.25d));
            var actual = curve.TForPoint(curve.PointAtPos(t));
            AssertOracleValue(row[6], actual, $"0.8.0 profile={profile}:{name}, sample={sample}, t={t:R}");
        }
    }

    private static string[][] ReadRows(string fixture)
        => File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(',')).ToArray();

    private static void AssertOracleValue(string rustValue, double? actual, string context)
    {
        if (rustValue == "none")
        {
            Assert.Null(actual);
            return;
        }

        Assert.True(actual.HasValue, $"{context}: Rust returned {rustValue}, C# returned none.");
        var expected = double.Parse(rustValue, Invariant);
        Assert.InRange(Math.Abs(actual!.Value - expected), 0d, 1e-10d);
    }
}
