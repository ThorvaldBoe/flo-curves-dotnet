using System.Globalization;
using FloCurves;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFitSelfIntersectingLoopV080Tests
{
    [WindowsLinuxFact]
    public void FigureEightLoopMatchesPinnedRustOutput()
    {
        var fixture = OperatingSystem.IsLinux()
            ? "curve-fit-loop-figure-eight-0.8.0-linux.csv"
            : "curve-fit-loop-figure-eight-0.8.0.csv";
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Select(line => line.Split(',')).ToArray();
        var inputs = rows.Where(row => row[0] == "input").ToArray();
        Assert.Equal(257, inputs.Length);
        Assert.Equal(0, int.Parse(inputs[0][1], CultureInfo.InvariantCulture));
        Assert.Equal(256, int.Parse(inputs[^1][1], CultureInfo.InvariantCulture));
        var samples = inputs.Select(row => new Coord2(Parse(row[2]), Parse(row[3]))).ToArray();
        Assert.Equal(samples[0], samples[^1]);
        Assert.Equal(samples[0], samples[128]); // The loop crosses itself at its seam point.

        var expectedCount = Assert.Single(rows.Where(row => row[0] == "fit_counts"));
        var expected = rows.Where(row => row[0] == "curve").ToArray();
        Assert.Equal(10, int.Parse(expectedCount[1], CultureInfo.InvariantCulture));
        var actual = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
        Assert.Equal(expected.Length, actual.Count);
        for (var index = 0; index < actual.Count; index++)
        {
            var row = expected[index];
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            AssertPoint(Point(row, 2), actual[index].StartPoint, index, "start");
            AssertPoint(Point(row, 4), actual[index].ControlPoints.Control1, index, "control1");
            AssertPoint(Point(row, 6), actual[index].ControlPoints.Control2, index, "control2");
            AssertPoint(Point(row, 8), actual[index].EndPoint, index, "end");
        }
    }

    private static double Parse(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    private static Coord2 Point(string[] row, int start) => new(Parse(row[start]), Parse(row[start + 1]));
    private static string FigureEightFixture(string windowsFixtureName)
    {
        var fixtureName = OperatingSystem.IsLinux()
            ? windowsFixtureName.Replace(".csv", "-linux.csv", StringComparison.Ordinal)
            : windowsFixtureName;
        return System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
    }

    private static void AssertPoint(Coord2 expected, Coord2 actual, int index, string part)
    {
        var tolerance = 5e-9d * Math.Max(1d, Math.Max(Math.Abs(expected.X), Math.Abs(expected.Y)));
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"curve={index}, {part}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }
    [WindowsLinuxFact]
    public void FigureEightWithInteriorCrossingsAwayFromSeamMatchesPinnedRustOutput()
    {
        var fixture = OperatingSystem.IsLinux()
            ? "curve-fit-loop-figure-eight-offset-seam-0.8.0-linux.csv"
            : "curve-fit-loop-figure-eight-offset-seam-0.8.0.csv";
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Select(line => line.Split(',')).ToArray();
        var inputs = rows.Where(row => row[0] == "input").ToArray();
        Assert.Equal(257, inputs.Length);
        var samples = inputs.Select(row => new Coord2(Parse(row[2]), Parse(row[3]))).ToArray();
        Assert.Equal(samples[0], samples[^1]);
        Assert.NotEqual(samples[0], samples[64]);
        Assert.Equal(samples[64], samples[192]); // Both lobes meet at an interior sample.

        var countRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"));
        var expected = rows.Where(row => row[0] == "curve").ToArray();
        Assert.Equal(10, int.Parse(countRow[1], CultureInfo.InvariantCulture));
        var actual = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
        Assert.Equal(expected.Length, actual.Count);
        for (var index = 0; index < actual.Count; index++)
        {
            var row = expected[index];
            Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
            AssertPoint(Point(row, 2), actual[index].StartPoint, index, "start");
            AssertPoint(Point(row, 4), actual[index].ControlPoints.Control1, index, "control1");
            AssertPoint(Point(row, 6), actual[index].ControlPoints.Control2, index, "control2");
            AssertPoint(Point(row, 8), actual[index].EndPoint, index, "end");
        }
    }

    [WindowsLinuxFact]
    public void FigureEightMatchesPinnedRustAcrossEverySeamRotation()
    {
        var fixturePath = FigureEightFixture("curve-fit-loop-figure-eight-seam-rotations-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var rotationRows = rows.Where(row => row[0] == "rotation").ToArray();
        Assert.Equal(Enumerable.Range(0, 256), rotationRows.Select(row => int.Parse(row[1], CultureInfo.InvariantCulture)));

        foreach (var rotationRow in rotationRows)
        {
            var rotation = int.Parse(rotationRow[1], CultureInfo.InvariantCulture);
            var inputRows = rows.Where(row => row[0] == "input" && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(257, inputRows.Length);
            var samples = inputRows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            Assert.Equal(samples[0], samples[^1]);
            Assert.Equal(new Coord2(50, 50), samples[(64 - rotation + 256) % 256]);
            Assert.Equal(new Coord2(50, 50), samples[(192 - rotation + 256) % 256]);

            var countRow = Assert.Single(rows.Where(row => row[0] == "fit_counts"
                && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation));
            var expected = rows.Where(row => row[0] == "curve"
                    && int.Parse(row[1], CultureInfo.InvariantCulture) == rotation)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(expected.Length, int.Parse(countRow[2], CultureInfo.InvariantCulture));
            var actual = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
                Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
            Assert.Equal(expected.Length, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal(index, int.Parse(row[2], CultureInfo.InvariantCulture));
                AssertPoint(Point(row, 3), actual[index].StartPoint, index, "start");
                AssertPoint(Point(row, 5), actual[index].ControlPoints.Control1, index, "control1");
                AssertPoint(Point(row, 7), actual[index].ControlPoints.Control2, index, "control2");
                AssertPoint(Point(row, 9), actual[index].EndPoint, index, "end");
            }
        }
    }

    [WindowsLinuxFact]
    public void FigureEightInteriorDuplicateSamplesMatchPinnedRustOutput()
    {
        var fixturePath = FigureEightFixture("curve-fit-loop-figure-eight-interior-duplicates-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var cases = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["smooth_interior"] = 1,
            ["first_crossing"] = 1,
            ["second_crossing"] = 1,
            ["both_crossings"] = 2
        };
        var caseRows = rows.Where(row => row[0] == "case").ToArray();
        Assert.Equal(cases.Keys.Order(), caseRows.Select(row => row[1]).Order());

        foreach (var (name, duplicateCount) in cases)
        {
            var caseRow = Assert.Single(caseRows.Where(row => row[1] == name));
            var inputRows = rows.Where(row => row[0] == "input" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(int.Parse(caseRow[2], CultureInfo.InvariantCulture), inputRows.Length);
            Assert.Equal(257 + duplicateCount, inputRows.Length);
            var samples = inputRows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            Assert.Equal(samples[0], samples[^1]);
            var repeatedAdjacentPairs = Enumerable.Range(0, samples.Length - 1)
                .Count(index => samples[index] == samples[index + 1]);
            Assert.Equal(duplicateCount, repeatedAdjacentPairs);

            var countRow = Assert.Single(rows.Where(row => row[0] == "fit_counts" && row[1] == name));
            var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(expected.Length, int.Parse(countRow[2], CultureInfo.InvariantCulture));
            var actual = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
                Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
            Assert.Equal(expected.Length, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
                AssertPoint(Point(expected[index], 3), actual[index].StartPoint, index, "start");
                AssertPoint(Point(expected[index], 5), actual[index].ControlPoints.Control1, index, "control1");
                AssertPoint(Point(expected[index], 7), actual[index].ControlPoints.Control2, index, "control2");
                AssertPoint(Point(expected[index], 9), actual[index].EndPoint, index, "end");
            }
        }
    }

    [WindowsLinuxFact]
    public void FigureEightOneUlpPerturbationsMatchPinnedRustOutput()
    {
        var fixturePath = FigureEightFixture("curve-fit-loop-figure-eight-ulp-perturbations-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var perturbations = new Dictionary<string, (int Index, char Axis, bool Up)[]>(StringComparer.Ordinal)
        {
            ["smooth_point_x_up"] = [(31, 'x', true)],
            ["first_crossing_x_up"] = [(64, 'x', true)],
            ["second_crossing_y_down"] = [(192, 'y', false)],
            ["both_crossings_split"] = [(64, 'x', true), (192, 'x', false)]
        };
        var cases = rows.Where(row => row[0] == "case").ToArray();
        Assert.Equal(perturbations.Keys.Order(), cases.Select(row => row[1]).Order());

        foreach (var (name, changes) in perturbations)
        {
            var caseRow = Assert.Single(cases.Where(row => row[1] == name));
            var baseRows = rows.Where(row => row[0] == "base" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            var inputRows = rows.Where(row => row[0] == "input" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(256, baseRows.Length);
            Assert.Equal(int.Parse(caseRow[2], CultureInfo.InvariantCulture), inputRows.Length);
            Assert.Equal(257, inputRows.Length);
            var baseSamples = baseRows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            var samples = inputRows.Select(row => new Coord2(Parse(row[3]), Parse(row[4]))).ToArray();
            Assert.Equal(samples[0], samples[^1]);

            for (var index = 0; index < baseSamples.Length; index++)
            {
                var expected = baseSamples[index];
                var change = changes.SingleOrDefault(item => item.Index == index);
                if (change != default)
                {
                    expected = change.Axis == 'x'
                        ? new Coord2(change.Up ? Math.BitIncrement(expected.X) : Math.BitDecrement(expected.X), expected.Y)
                        : new Coord2(expected.X, change.Up ? Math.BitIncrement(expected.Y) : Math.BitDecrement(expected.Y));
                }
                Assert.Equal(expected, samples[index]);
            }

            var countRow = Assert.Single(rows.Where(row => row[0] == "fit_counts" && row[1] == name));
            var expectedCurves = rows.Where(row => row[0] == "curve" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(expectedCurves.Length, int.Parse(countRow[2], CultureInfo.InvariantCulture));
            var actual = Assert.IsAssignableFrom<IReadOnlyList<Curve080>>(
                Fit080.FitCurveLoop<Coord2>(samples, 0.2d));
            Assert.Equal(expectedCurves.Length, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expectedCurves[index][2], CultureInfo.InvariantCulture));
                AssertPoint(Point(expectedCurves[index], 3), actual[index].StartPoint, index, "start");
                AssertPoint(Point(expectedCurves[index], 5), actual[index].ControlPoints.Control1, index, "control1");
                AssertPoint(Point(expectedCurves[index], 7), actual[index].ControlPoints.Control2, index, "control2");
                AssertPoint(Point(expectedCurves[index], 9), actual[index].EndPoint, index, "end");
            }
        }
    }
}

public sealed class WindowsLinuxFactAttribute : FactAttribute
{
    public WindowsLinuxFactAttribute()
    {
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
            Skip = "The exact GraphPath oracle fixtures are available for Windows and Linux.";
    }
}

