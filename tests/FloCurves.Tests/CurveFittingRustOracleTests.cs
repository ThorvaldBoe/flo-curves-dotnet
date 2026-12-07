using System.Globalization;
using FloCurves;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit031 = FloCurves.V0_3_1.Bezier.CurveFitting;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingRustOracleTests
{
    [Fact]
    public void V031CurveFittingMatchesPinnedWindowsRustOutputs()
        => AssertMatchesFixture("fit-0.3.1-rust.csv", Fit031.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [Fact]
    public void V080CurveFittingMatchesPinnedWindowsRustOutputs()
        => AssertMatchesFixture("fit-0.8.0-rust.csv", Fit080.FitCurve<Coord2>, curve =>
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    private static void AssertMatchesFixture<TCurve>(string fixture,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points)
    {
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.NotEmpty(rows);

        for (var caseId = 0; caseId < 4; caseId++)
        {
            var (samples, maxError) = Samples(caseId);
            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, maxError));
            var expected = rows.Where(row => int.Parse(row[0], CultureInfo.InvariantCulture) == caseId).ToArray();
            Assert.Equal(expected.Length, actual.Count);

            for (var index = 0; index < actual.Count; index++)
            {
                var row = expected[index];
                Assert.Equal(index, int.Parse(row[1], CultureInfo.InvariantCulture));
                var curve = points(actual[index]);
                AssertPoint(ParsePoint(row, 2), curve.Start, caseId, index, "start");
                AssertPoint(ParsePoint(row, 4), curve.Control1, caseId, index, "control1");
                AssertPoint(ParsePoint(row, 6), curve.Control2, caseId, index, "control2");
                AssertPoint(ParsePoint(row, 8), curve.End, caseId, index, "end");
            }
        }
    }

    private static (Coord2[] Points, double MaxError) Samples(int caseId) => caseId switch
    {
        0 => ([new(0d, 0d), new(8d, 18d), new(16d, 31d), new(24d, 34d), new(32d, 29d), new(40d, 15d), new(48d, 1d)], 0.75d),
        1 => (Enumerable.Range(0, 31).Select(i =>
        {
            var u = (double)i / 30d;
            return new Coord2(120d * u, 80d * u * (1d - u) * (2d * u - 1d) + 6d * u);
        }).ToArray(), 0.35d),
        2 => (Enumerable.Range(0, 201).Select(i =>
        {
            var u = (double)i / 200d;
            return new Coord2((double)i * 0.5d, 40d * u * (1d - u) + 5d * u * (1d - 2d * u) * (1d - u));
        }).ToArray(), 0.4d),
        3 => ([new(0d, 0d), new(0d, 0d), new(1d, 4d), new(2d, 8d), new(2d, 8d), new(3d, 4d), new(4d, 0d), new(4d, 0d)], 0.2d),
        _ => throw new ArgumentOutOfRangeException(nameof(caseId))
    };

    private static Coord2 ParsePoint(string[] row, int offset)
        => new(double.Parse(row[offset], CultureInfo.InvariantCulture), double.Parse(row[offset + 1], CultureInfo.InvariantCulture));

    private static void AssertPoint(Coord2 expected, Coord2 actual, int caseId, int curveIndex, string component)
    {
        var tolerance = 5e-9d * Math.Max(1d, Math.Max(Math.Abs(expected.X), Math.Abs(expected.Y)));
        Assert.True(expected.DistanceTo(actual) <= tolerance,
            $"case={caseId}, curve={curveIndex}, {component}: Rust={expected}, C#={actual}, tolerance={tolerance:R}");
    }
}
