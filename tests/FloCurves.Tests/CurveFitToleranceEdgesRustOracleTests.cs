using System.Globalization;
using FloCurves;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit031 = FloCurves.V0_3_1.Bezier.CurveFitting;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFitToleranceEdgesRustOracleTests
{
    [WindowsLinuxFact]
    public void V031ToleranceEdgesMatchPinnedRustOutput()
        => AssertMatches("curve-fit-tolerance-edges-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [WindowsLinuxFact]
    public void V080ToleranceEdgesMatchPinnedRustOutput()
        => AssertMatches("curve-fit-tolerance-edges-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    private static void AssertMatches<TCurve>(string fixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points)
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(rows);
        Assert.Equal(8, rows.Select(row => row[0]).Distinct().Count());

        foreach (var group in rows.GroupBy(row => row[0]))
        {
            var tolerance = Tolerance(group.Key);
            var samples = Enumerable.Range(0, 9).Select(i =>
            {
                var x = (double)i;
                return new Coord2(x, 0.08d * x * x + 0.003d * x * x * x);
            }).ToArray();
            var expected = group.ToArray();

            if (expected[0][1] == "panic")
            {
                Assert.ThrowsAny<Exception>(() => fit(samples, tolerance));
                Assert.All(expected, row => Assert.Equal("panic", row[1]));
                continue;
            }

            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, tolerance));
            Assert.Equal(expected.Length, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal("ok", row[1]);
                Assert.Equal(index, int.Parse(row[2], CultureInfo.InvariantCulture));
                var curve = points(actual[index]);
                AssertPoint(ParsePoint(row, 3), curve.Start, group.Key, index, "start");
                AssertPoint(ParsePoint(row, 5), curve.Control1, group.Key, index, "control1");
                AssertPoint(ParsePoint(row, 7), curve.Control2, group.Key, index, "control2");
                AssertPoint(ParsePoint(row, 9), curve.End, group.Key, index, "end");
            }
        }
    }

    private static double Tolerance(string name) => name switch
    {
        "negative_finite" => -0.5d,
        "negative_zero" => -0.0d,
        "positive_zero" => 0.0d,
        "positive_finite" => 0.02d,
        "negative_infinity" => double.NegativeInfinity,
        "positive_infinity" => double.PositiveInfinity,
        "nan" => double.NaN,
        "smallest_positive" => double.Epsilon,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown fit tolerance case.")
    };

    private static Coord2 ParsePoint(string[] row, int offset)
        => new(double.Parse(row[offset], CultureInfo.InvariantCulture), double.Parse(row[offset + 1], CultureInfo.InvariantCulture));

    private static void AssertPoint(Coord2 expected, Coord2 actual, string testCase, int curveIndex, string component)
    {
        var tolerance = 5e-9d * Math.Max(1d, Math.Max(Math.Abs(expected.X), Math.Abs(expected.Y)));
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"case={testCase}, curve={curveIndex}, {component}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }
}
