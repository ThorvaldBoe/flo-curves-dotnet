using System.Globalization;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class CurveLengthErrorLimitsV080Tests
{
    [Theory]
    [MemberData(nameof(Cases))]
    public void EstimateLengthMatchesPinnedRustAtMinimumErrorBoundary(string caseName, double maxError)
    {
        var line = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-length-error-limits-0.8.0.csv"))
            .Single(line => line.StartsWith($"case,{caseName},", StringComparison.Ordinal));
        var expected = double.Parse(line.Split(',')[2], CultureInfo.InvariantCulture);
        var curve = Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, -10d)),
            new Coord2(10d, 0d));

        Assert.InRange(Math.Abs(curve.CurveLength(maxError) - expected), 0d, 1e-8d);
    }

    public static IEnumerable<object[]> Cases()
    {
        const double minimumError = 1e-12d;
        yield return new object[] { "below_min", Math.BitDecrement(minimumError) };
        yield return new object[] { "at_min", minimumError };
        yield return new object[] { "above_min", Math.BitIncrement(minimumError) };
        yield return new object[] { "zero", 0d };
        yield return new object[] { "negative", -0.5d };
        yield return new object[] { "negative_infinity", double.NegativeInfinity };
        yield return new object[] { "positive_infinity", double.PositiveInfinity };
    }
}
