using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class BezierRootNearMultiplicityV080Tests
{
    [Fact]
    public void NearAndExactMultiplicityCasesMatchPinnedRustRootFinder()
    {
        var rows = ReadRows().Where(row => row[0] == "root").ToArray();
        Assert.Equal(8, rows.Length);
        foreach (var row in rows)
        {
            var epsilon = Parse(row[2]);
            var controls = row[1] switch
            {
                "triple_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([-0.125d, 0.75d, -1.5d, 1d]),
                "fifth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([-0.03125d, 0.3125d, -1.25d, 2.5d, -2.5d, 1d]),
                "seventh_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    -1d / 128d, 7d / 64d, -21d / 32d, 35d / 16d,
                    -35d / 8d, 21d / 4d, -7d / 2d, 1d]),
                _ => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    row[1] == "no_roots_1e8" ? 0.25d + epsilon : 0.25d - epsilon, -1d, 1d])
            };
            var actual = BezierAlgorithms.FindBezierRoots(controls);
            var expected = row[3].Length == 0 ? Array.Empty<double>() : row[3].Split(';').Select(Parse).ToArray();

            Assert.True(actual.Count == expected.Length,
                $"{row[1]}: expected {expected.Length} roots [{string.Join(", ", expected)}], got {actual.Count} [{string.Join(", ", actual)}].");
            for (var index = 0; index < expected.Length; index++)
                Assert.InRange(Math.Abs(actual[index] - expected[index]), 0d, 1e-6d);
        }
    }

    [Fact]
    public void NearAndExactCriticalNearestPointCandidatesMatchPinnedRustRootFinder()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new(1d / 3d, 1d), new(2d / 3d, 1d)), new(1d, 0d));

        var rows = ReadRows().Where(row => row[0] == "nearest").ToArray();
        Assert.Equal(5, rows.Length);
        foreach (var row in rows)
        {
            var queryY = Parse(row[2]);
            var expected = row[3].Split(';').Select(Parse).ToArray();
            var t = BezierAlgorithms.NearestPointOnCurveBezierRootFinder(curve, new Coord2(0.5d, queryY));
            var point = curve.PointAtPos(t);

            Assert.InRange(Math.Abs(t - expected[0]), 0d, 1e-8d);
            Assert.InRange(Math.Abs(point.X - expected[1]), 0d, 1e-8d);
            Assert.InRange(Math.Abs(point.Y - expected[2]), 0d, 1e-8d);
        }
    }

    private static IEnumerable<string[]> ReadRows()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "bezier-roots-near-multiplicity-0.8.0.csv");
        return File.ReadAllLines(path).Skip(1).Select(line => line.Split(','));
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
