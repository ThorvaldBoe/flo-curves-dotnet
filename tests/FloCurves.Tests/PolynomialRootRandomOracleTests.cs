using FloCurves.Internal;

namespace FloCurves.Tests;

public class PolynomialRootRandomOracleTests
{
    [Fact]
    public void DepressedCubicMatchesRustPositiveZeroRootSignInBothRootsVersions()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var positiveZeroBits = BitConverter.DoubleToInt64Bits(0d);

        foreach (var useRoots006 in new[] { false, true })
        {
            var root = Assert.Single(RealPolynomialRoots.SolveCubic(1d, 0d, 0d, negativeZero, useRoots006));
            Assert.Equal(positiveZeroBits, BitConverter.DoubleToInt64Bits(root));
        }
    }

    [Fact]
    public void RandomQuadraticAndCubicRootsMatchPublishedRootsArchives()
    {
        var rows = ReadRows("roots-polynomial-random-rust-0.0.6-0.0.8.csv");
        Assert.Equal(1024, rows.Length);

        var mismatches = new List<string>();
        foreach (var row in rows)
        {
            var id = int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture);
            var a = Parse(row[2]);
            var b = Parse(row[3]);
            var c = Parse(row[4]);
            var d = Parse(row[5]);
            if (row[1] == "q")
            {
                Compare(id, "roots-0.0.6 quadratic", RealPolynomialRoots.SolveQuadratic006(a, b, c), row[6], mismatches);
                Compare(id, "roots-0.0.8 quadratic", RealPolynomialRoots.SolveQuadratic(a, b, c), row[7], mismatches);
            }
            else
            {
                Assert.Equal("c", row[1]);
                Compare(id, "roots-0.0.6 cubic", RealPolynomialRoots.SolveCubic(a, b, c, d, useRoots006: true), row[6], mismatches);
                Compare(id, "roots-0.0.8 cubic", RealPolynomialRoots.SolveCubic(a, b, c, d), row[7], mismatches);
            }
        }

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches.Take(30)));
    }

    [Fact]
    public void WideScaleAndNearDegenerateCasesPreserveRootCountsAndReliableValues()
    {
        var rows = ReadRows("roots-polynomial-stress-rust-0.0.6-0.0.8.csv");
        Assert.Equal(1024, rows.Length);

        var mismatches = new List<string>();
        var reliableValuesCompared = 0;
        var numericallyUnreliableSourceRoots = 0;
        foreach (var row in rows)
        {
            var id = int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture);
            var a = Parse(row[2]);
            var b = Parse(row[3]);
            var c = Parse(row[4]);
            var d = Parse(row[5]);
            var isQuadratic = row[1] == "q";
            IReadOnlyList<double> roots006;
            IReadOnlyList<double> roots008;
            if (isQuadratic)
            {
                roots006 = RealPolynomialRoots.SolveQuadratic006(a, b, c);
                roots008 = RealPolynomialRoots.SolveQuadratic(a, b, c);
            }
            else
            {
                Assert.Equal("c", row[1]);
                roots006 = RealPolynomialRoots.SolveCubic(a, b, c, d, useRoots006: true);
                roots008 = RealPolynomialRoots.SolveCubic(a, b, c, d);
            }

            CompareStress(id, "roots-0.0.6", roots006, row[6], isQuadratic, a, b, c, d, mismatches,
                ref reliableValuesCompared, ref numericallyUnreliableSourceRoots);
            CompareStress(id, "roots-0.0.8", roots008, row[7], isQuadratic, a, b, c, d, mismatches,
                ref reliableValuesCompared, ref numericallyUnreliableSourceRoots);
        }

        Assert.True(reliableValuesCompared >= 100,
            $"Expected substantial reliable-value coverage; compared {reliableValuesCompared} roots and classified {numericallyUnreliableSourceRoots} published roots as numerically unstable.");
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches.Take(30)));
    }

    private static string[][] ReadRows(string fixtureName) =>
        File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName))
            .Skip(1).Select(line => line.Split(',')).ToArray();

    private static void Compare(int id, string label, IReadOnlyList<double> actual, string expectedText, List<string> mismatches)
    {
        var expected = ParseRoots(expectedText);
        if (actual.Count != expected.Length)
        {
            mismatches.Add($"row={id} {label}: expected {expected.Length} roots [{expectedText}], got {actual.Count} [{FormatRoots(actual)}]");
            return;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (double.IsNaN(expected[index]))
            {
                if (!double.IsNaN(actual[index])) mismatches.Add($"row={id} {label}[{index}]: expected NaN, got {actual[index]:R}");
                continue;
            }
            if (double.IsInfinity(expected[index]))
            {
                if (actual[index] != expected[index]) mismatches.Add($"row={id} {label}[{index}]: expected {expected[index]}, got {actual[index]:R}");
                continue;
            }

            var tolerance = Math.Max(1e-14d, Math.Abs(expected[index]) * 1e-10d);
            if (!double.IsFinite(actual[index]) || Math.Abs(actual[index] - expected[index]) > tolerance)
                mismatches.Add($"row={id} {label}[{index}]: expected {expected[index]:R}, got {actual[index]:R} (tol={tolerance:R})");
        }
    }

    private static void CompareStress(
        int id, string label, IReadOnlyList<double> actual, string expectedText, bool quadratic,
        double a, double b, double c, double d, List<string> mismatches,
        ref int reliableValuesCompared, ref int numericallyUnreliableSourceRoots)
    {
        var expected = ParseRoots(expectedText);
        if (actual.Count != expected.Length)
        {
            mismatches.Add($"row={id} {label}: expected {expected.Length} roots [{expectedText}], got {actual.Count} [{FormatRoots(actual)}]");
            return;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            var expectedRoot = expected[index];
            if (!double.IsFinite(expectedRoot))
            {
                if (actual[index] != expectedRoot && !(double.IsNaN(actual[index]) && double.IsNaN(expectedRoot)))
                    mismatches.Add($"row={id} {label}[{index}]: expected {expectedRoot}, got {actual[index]:R}");
                continue;
            }

            // The roots archives use closed-form formulas that can catastrophically
            // cancel for some coefficient combinations. Compare root values only when
            // the published value itself has a small normalized polynomial residual;
            // root count remains a strict behavioral check for every row.
            if (RelativeResidual(quadratic, a, b, c, d, expectedRoot) > 1e-10d)
            {
                numericallyUnreliableSourceRoots++;
                continue;
            }

            reliableValuesCompared++;
            var tolerance = Math.Max(1e-14d, Math.Abs(expectedRoot) * 1e-9d);
            if (!double.IsFinite(actual[index]) || Math.Abs(actual[index] - expectedRoot) > tolerance)
                mismatches.Add($"row={id} {label}[{index}]: reliable Rust root {expectedRoot:R}, C#={actual[index]:R} (tol={tolerance:R})");
            else if (RelativeResidual(quadratic, a, b, c, d, actual[index]) > 1e-8d)
                mismatches.Add($"row={id} {label}[{index}]: C# root {actual[index]:R} has a large normalized residual");
        }
    }

    private static double RelativeResidual(bool quadratic, double a, double b, double c, double d, double x)
    {
        if (!double.IsFinite(x)) return double.PositiveInfinity;
        var scale = Math.Max(Math.Abs(a), Math.Max(Math.Abs(b), Math.Max(Math.Abs(c), Math.Abs(d))));
        if (scale == 0d) return 0d;
        a /= scale; b /= scale; c /= scale; d /= scale;
        var absX = Math.Abs(x);
        var value = quadratic ? (a * x + b) * x + c : ((a * x + b) * x + c) * x + d;
        var magnitude = quadratic
            ? (Math.Abs(a) * absX + Math.Abs(b)) * absX + Math.Abs(c)
            : ((Math.Abs(a) * absX + Math.Abs(b)) * absX + Math.Abs(c)) * absX + Math.Abs(d);
        if (magnitude == 0d) return value == 0d ? 0d : double.PositiveInfinity;
        return Math.Abs(value) / magnitude;
    }

    private static double[] ParseRoots(string value) => value == "none"
        ? []
        : value.Split(';').Select(Parse).ToArray();

    private static string FormatRoots(IReadOnlyList<double> roots) =>
        string.Join(";", roots.Select(x => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));

    private static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
