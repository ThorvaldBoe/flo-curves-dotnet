using FloCurves.V0_3_1.Bezier;

using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Algorithms031 = FloCurves.V0_3_1.Bezier.BezierAlgorithms;
using Algorithms080 = FloCurves.V0_8_0.Bezier.BezierAlgorithms;

namespace FloCurves.Tests;

public class CurveCharacteristicsRustOracleTests
{
    [Fact]
    public void RandomizedClassifierCorpusMatchesPinned031Rust()
    {
        var rows = ReadRows("curve-characteristics-0.3.1");
        Assert.Equal(1024, rows.Length);

        foreach (var row in rows)
        {
            var curve = Curve031.FromPoints(Point(row, 1), (Point(row, 3), Point(row, 5)), Point(row, 7));
            var category = Algorithms031.CharacterizeCurve(curve).ToString();
            var features = Algorithms031.FeaturesForCurve(curve, 0.01d);

            Assert.Equal(row[9], category);
            Assert.Equal(row[10], features.Kind.ToString());
            AssertFeatureParameters(row, features.FirstT, features.SecondT, features.Kind.ToString());
        }
    }

    [Fact]
    public void RandomizedClassifierCorpusMatchesPinned080Rust()
    {
        var rows = ReadRows("curve-characteristics-0.8.0");
        Assert.Equal(1024, rows.Length);

        foreach (var row in rows)
        {
            var curve = Curve080.FromPoints(Point(row, 1), (Point(row, 3), Point(row, 5)), Point(row, 7));
            var category = Algorithms080.CharacterizeCurve(curve).ToString();
            var features = Algorithms080.FeaturesForCurve(curve, 0.01d);

            Assert.Equal(row[9], category);
            Assert.Equal(row[10], features.Kind.ToString());
            AssertFeatureParameters(row, features.FirstT, features.SecondT, features.Kind.ToString());
        }
    }

    private static string[][] ReadRows(string fixturePrefix)
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        return File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", $"{fixturePrefix}-{host}.csv"))
            .Skip(1)
            .Select(line => line.Split(','))
            .Select(fields =>
            {
                Assert.Equal(13, fields.Length);
                return fields;
            })
            .ToArray();
    }

    private static Coord2 Point(string[] row, int index)
        => new(Number(row[index]), Number(row[index + 1]));

    private static double Number(string value)
        => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private static void AssertFeatureParameters(string[] row, double firstT, double secondT, string featureKind)
    {
        if (featureKind == "Loop")
        {
            // Loop parameters come from recursive curve clipping. Retain a tight parameter
            // comparison while allowing a few extra ulps of accumulated error on translated curves.
            Assert.InRange(firstT, 0d, 1d);
            Assert.InRange(secondT, 0d, 1d);
            Assert.True(firstT < secondT, $"Row {row[0]} loop parameters are not ordered: {firstT:R}, {secondT:R}.");
            AssertNear(row[11], firstT, row[0], "first loop parameter", 2e-5d);
            AssertNear(row[12], secondT, row[0], "second loop parameter", 2e-5d);
        }
        else
        {
            AssertNear(row[11], firstT, row[0], "first feature parameter", 1e-6d);
            AssertNear(row[12], secondT, row[0], "second feature parameter", 1e-6d);
        }
    }

    private static void AssertNear(string expectedText, double actual, string rowIndex,
        string valueName, double tolerance)
    {
        var expected = Number(expectedText);
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"Row {rowIndex} {valueName}: expected {expected:R}, actual {actual:R}, tolerance {tolerance:R}.");
    }
}
