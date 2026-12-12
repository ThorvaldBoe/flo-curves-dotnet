using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BezierNewtonInterceptV080OracleTests
{
    [Fact]
    public void NewtonInterceptMatchesPinnedRustOracleAtNumericalEdges()
    {
        var justAboveTolerance = Math.BitIncrement(1e-10d);
        var cubicCycle = BezierAlgorithms.PolynomialToBezier<Coord2>([2d, -2d, 0d, 1d])
            .Select(point => point.Y)
            .ToArray();
        var highDegree = BezierAlgorithms.PolynomialToBezier<Coord2>([
            -0.37d, 1d, -5.18d, 14d, -18.13d, 49d, -13.32d, 36d
        ]).Select(point => point.Y).ToArray();
        var cases = new[]
        {
            (Name: "constant_singular", Values: new[] { 1d, 1d }, Guess: 0.375d, Expected: 0.375d, Tolerance: 0d),
            (Name: "zero_at_seed", Values: new[] { 0d, 1d }, Guess: 0d, Expected: 0d, Tolerance: 0d),
            (Name: "threshold_equal", Values: new[] { 1e-10d, 1d + 1e-10d }, Guess: 0d, Expected: 0d, Tolerance: 0d),
            (Name: "threshold_above", Values: new[] { justAboveTolerance, 1d + justAboveTolerance }, Guess: 0d, Expected: -1.00000000000000017e-10d, Tolerance: 1e-26d),
            (Name: "thirty_step_cycle", Values: cubicCycle, Guess: 0d, Expected: -2.66453525910037570e-15d, Tolerance: 1e-14d),
            (Name: "high_degree_spilled", Values: highDegree, Guess: 0.1d, Expected: 3.70000000004838459e-1d, Tolerance: 1e-14d),
            (Name: "nan_seed", Values: new[] { double.NaN, 1d }, Guess: 0.25d, Expected: double.NaN, Tolerance: 0d)
        };

        foreach (var testCase in cases)
        {
            var actual = BezierAlgorithms.FindXInterceptNewtonRaphson(testCase.Values, testCase.Guess);

            if (double.IsNaN(testCase.Expected))
            {
                Assert.True(double.IsNaN(actual), $"{testCase.Name}: expected NaN, actual {actual:R}");
            }
            else
            {
                Assert.True(Math.Abs(actual - testCase.Expected) <= testCase.Tolerance,
                    $"{testCase.Name}: expected {testCase.Expected:R} ± {testCase.Tolerance:R}, actual {actual:R}");
            }
        }
    }
}
