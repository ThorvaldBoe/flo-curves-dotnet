using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class BezierRootNearMultiplicityV080Tests
{
    [Fact]
    public void NearAndExactMultiplicityCasesMatchPinnedRustRootFinder()
    {
        var rows = ReadRows().Where(row => row[0] == "root").ToArray();
        Assert.Equal(21, rows.Length);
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
                "ninth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    -1d / 512d, 9d / 256d, -9d / 32d, 21d / 16d, -63d / 16d,
                    63d / 8d, -21d / 2d, 9d, -9d / 2d, 1d]),
                "eleventh_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    -1d / 2048d, 11d / 1024d, -55d / 512d, 165d / 256d,
                    -165d / 64d, 231d / 32d, -231d / 16d, 165d / 8d,
                    -165d / 8d, 55d / 4d, -11d / 2d, 1d]),
                "thirteenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    -0.0001220703125d, 0.003173828125d, -0.0380859375d, 0.279296875d,
                    -1.396484375d, 5.02734375d, -13.40625d, 26.8125d, -40.21875d,
                    44.6875d, -35.75d, 19.5d, -6.5d, 1d]),
                "fifteenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    -0.000030517578125d, 0.00091552734375d, -0.0128173828125d,
                    0.111083984375d, -0.66650390625d, 2.9326171875d, -9.775390625d,
                    25.13671875d, -50.2734375d, 78.203125d, -93.84375d, 85.3125d,
                    -56.875d, 26.25d, -7.5d, 1d]),
                "sixteenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>([
                    0.0000152587890625d, -0.00048828125d, 0.00732421875d, -0.068359375d,
                    0.4443359375d, -2.1328125d, 7.8203125d, -22.34375d, 50.2734375d,
                    -89.375d, 125.125d, -136.5d, 113.75d, -70d, 30d, -8d, 1d]),
                "eighteenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(18)),
                "twentieth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(20)),
                "seventeenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(17)),
                "nineteenth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(19)),
                "twentysecond_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(22)),
                "twentyfourth_exact" => BezierAlgorithms.PolynomialToBezier<Coord2>(CenteredRootPolynomial(24)),
                "twentyfourth_off_center" => OffCenterRootControls(24),
                "twentyfifth_off_center" => OffCenterRootControls(25),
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

    private static Coord2[] OffCenterRootControls(int degree)
    {
        return Enumerable.Range(0, degree + 1)
            .Select(k => new Coord2(k / (double)degree,
                Math.Pow(-3d / 8d, degree - k) * Math.Pow(5d / 8d, k)))
            .ToArray();
    }

    private static double[] CenteredRootPolynomial(int degree)
    {
        var coefficients = new double[degree + 1];
        for (var power = 0; power <= degree; power++)
            coefficients[power] = Binomial(degree, power) * Math.Pow(-0.5d, degree - power);
        return coefficients;
    }

    private static double Binomial(int degree, int power)
    {
        power = Math.Min(power, degree - power);
        long value = 1;
        for (var index = 1; index <= power; index++)
            value = value * (degree + 1 - index) / index;
        return value;
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
