using System.Globalization;
using FloCurves;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFitSelfIntersectingLoopV080Tests
{
    [Fact]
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

    private static void AssertPoint(Coord2 expected, Coord2 actual, int index, string part)
    {
        var tolerance = 5e-9d * Math.Max(1d, Math.Max(Math.Abs(expected.X), Math.Abs(expected.Y)));
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"curve={index}, {part}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }
    [Fact]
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
}

