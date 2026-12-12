using FloCurves;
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
        Assert.Equal(4096, rows.Length);

        foreach (var row in rows)
        {
            var curve = Curve031.FromPoints(Point(row, 1), (Point(row, 3), Point(row, 5)), Point(row, 7));
            var category = Algorithms031.CharacterizeCurve(curve).ToString();
            var features = Algorithms031.FeaturesForCurve(curve, 0.01d);

            Assert.Equal(row[9], category);
            Assert.Equal(row[10], features.Kind.ToString());
            AssertFeatureParameters(row, features.FirstT, features.SecondT, features.Kind.ToString(), curve.PointAtPos, 0.01d);
        }
    }

    [Fact]
    public void ReversedClassifierCorpusMatchesPinned031Rust()
    {
        var rows = ReadSharedRows("curve-characteristics-reversed-0.3.1.csv");
        Assert.Equal(128, rows.Length);

        foreach (var row in rows)
        {
            var curve = Curve031.FromPoints(Point(row, 1), (Point(row, 3), Point(row, 5)), Point(row, 7));
            var category = Algorithms031.CharacterizeCurve(curve).ToString();
            var features = Algorithms031.FeaturesForCurve(curve, 0.01d);

            Assert.Equal(row[9], category);
            Assert.Equal(row[10], features.Kind.ToString());
            if (features.Kind == CurveFeatureKind.Loop)
            {
                Assert.True(Number(row[11]) <= Number(row[12]), $"Row {row[0]} Rust loop parameters are not ordered.");
                Assert.True(features.FirstT <= features.SecondT, $"Row {row[0]} C# loop parameters are not ordered.");
            }
            AssertFeatureParameters(row, features.FirstT, features.SecondT, features.Kind.ToString(), curve.PointAtPos, 0.01d);
        }
    }

    [Fact]
    public void RandomizedClassifierCorpusMatchesPinned080Rust()
    {
        var rows = ReadRows("curve-characteristics-0.8.0");
        Assert.Equal(4096, rows.Length);

        foreach (var row in rows)
        {
            var curve = Curve080.FromPoints(Point(row, 1), (Point(row, 3), Point(row, 5)), Point(row, 7));
            var category = Algorithms080.CharacterizeCurve(curve).ToString();
            var features = Algorithms080.FeaturesForCurve(curve, 0.01d);

            Assert.Equal(row[9], category);
            Assert.Equal(row[10], features.Kind.ToString());
            AssertFeatureParameters(row, features.FirstT, features.SecondT, features.Kind.ToString(), curve.PointAtPos, 0.01d);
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

    private static string[][] ReadSharedRows(string fixtureName)
        => File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName))
            .Skip(1)
            .Select(line => line.Split(','))
            .Select(fields =>
            {
                Assert.Equal(13, fields.Length);
                return fields;
            })
            .ToArray();

    private static Coord2 Point(string[] row, int index)
        => new(Number(row[index]), Number(row[index + 1]));

    private static double Number(string value)
        => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private static void AssertFeatureParameters(string[] row, double firstT, double secondT, string featureKind,
        Func<double, Coord2> pointAtPos, double accuracy)
    {
        if (featureKind == "Loop")
        {
            // Recursive clipping reports approximate intersection parameters. Near translated or
            // endpoint-degenerate curves, parameter changes can still describe the same point pair
            // within the requested spatial accuracy; compare the unordered point pair.
            Assert.InRange(firstT, 0d, 1d);
            Assert.InRange(secondT, 0d, 1d);
            var expectedFirst = pointAtPos(Number(row[11]));
            var expectedSecond = pointAtPos(Number(row[12]));
            var actualFirst = pointAtPos(firstT);
            var actualSecond = pointAtPos(secondT);
            var direct = Math.Max(Distance(expectedFirst, actualFirst), Distance(expectedSecond, actualSecond));
            var swapped = Math.Max(Distance(expectedFirst, actualSecond), Distance(expectedSecond, actualFirst));
            Assert.True(Math.Min(direct, swapped) <= accuracy,
                $"Row {row[0]} loop point pair differs from Rust by more than accuracy {accuracy:R}: {Math.Min(direct, swapped):R}.");
        }
        else
        {
            AssertNear(row[11], firstT, row[0], "first feature parameter", 1e-6d);
            AssertNear(row[12], secondT, row[0], "second feature parameter", 1e-6d);
        }
    }

    private static double Distance(Coord2 first, Coord2 second)
    {
        var delta = first - second;
        return Math.Sqrt(delta.Dot(delta));
    }

    private static void AssertNear(string expectedText, double actual, string rowIndex,
        string valueName, double tolerance)
    {
        var expected = Number(expectedText);
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"Row {rowIndex} {valueName}: expected {expected:R}, actual {actual:R}, tolerance {tolerance:R}.");
    }
}
