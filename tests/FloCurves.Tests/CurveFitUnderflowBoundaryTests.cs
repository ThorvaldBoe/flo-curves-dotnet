using System.Globalization;
using FloCurves;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit031 = FloCurves.V0_3_1.Bezier.CurveFitting;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public sealed class CurveFitUnderflowBoundaryTests
{
    [WindowsLinuxFact]
    public void V031FitCurveTracksThePinnedUnderflowBoundary() =>
        AssertMatches("curve-fit-underflow-boundary-0.3.1-rust.csv", Fit031.FitCurve<Coord2>,
            curve => (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [WindowsLinuxFact]
    public void V080FitCurveTracksItsPinnedUnderflowBoundary() =>
        AssertMatches("curve-fit-underflow-boundary-0.8.0-rust.csv", Fit080.FitCurve<Coord2>,
            curve => (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    private static readonly (string Name, double Scale)[] Profiles =
    [
        ("pow2_m500", Math.ScaleB(1d, -500)),
        ("pow2_m510", Math.ScaleB(1d, -510)),
        ("pow2_m511", Math.ScaleB(1d, -511)),
        ("pow2_m512", Math.ScaleB(1d, -512)),
        ("pow2_m520", Math.ScaleB(1d, -520)),
        ("pow2_m530", Math.ScaleB(1d, -530)),
        ("pow2_m531", Math.ScaleB(1d, -531)),
        ("pow2_m532", Math.ScaleB(1d, -532)),
        ("pow2_m533", Math.ScaleB(1d, -533)),
        ("pow2_m534", Math.ScaleB(1d, -534)),
        ("pow2_m535", Math.ScaleB(1d, -535)),
        ("pow2_m536", Math.ScaleB(1d, -536)),
        ("pow2_m537", Math.ScaleB(1d, -537)),
        ("pow2_m538", Math.ScaleB(1d, -538)),
        ("pow2_m539", Math.ScaleB(1d, -539)),
        ("pow2_m540", Math.ScaleB(1d, -540)),
        ("pow2_m541", Math.ScaleB(1d, -541)),
        ("pow2_m542", Math.ScaleB(1d, -542)),
        ("pow2_m543", Math.ScaleB(1d, -543)),
        ("pow2_m544", Math.ScaleB(1d, -544)),
        ("pow2_m545", Math.ScaleB(1d, -545)),
        ("pow2_m546", Math.ScaleB(1d, -546)),
        ("pow2_m547", Math.ScaleB(1d, -547)),
        ("pow2_m548", Math.ScaleB(1d, -548)),
        ("pow2_m549", Math.ScaleB(1d, -549)),
        ("pow2_m550", Math.ScaleB(1d, -550)),
        ("min_normal", Math.ScaleB(1d, -1022)),
        ("min_subnormal", double.Epsilon)
    ];

    private static readonly (double X, double Y)[] Shape =
    [
        (0d, 0d), (1d, 1d), (2d, 2d), (3d, 2d), (4d, 1d),
        (5d, 0d), (6d, -1d), (7d, -1d), (8d, 0d)
    ];

    private static void AssertMatches<TCurve>(string fixtureName,
        Func<IReadOnlyList<Coord2>, double, IReadOnlyList<TCurve>?> fit,
        Func<TCurve, (Coord2 Start, Coord2 Control1, Coord2 Control2, Coord2 End)> points)
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var caseRows = rows.Where(row => row[0] == "case").ToArray();
        var curveRows = rows.Where(row => row[0] == "curve").ToArray();
        Assert.Equal(Profiles.Length, caseRows.Length);

        foreach (var profile in Profiles)
        {
            var sample = Shape.Select(point => new Coord2(point.X * profile.Scale, point.Y * profile.Scale)).ToArray();
            var actual = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(sample, 0d));
            var caseRow = Assert.Single(caseRows.Where(row => row[1] == profile.Name));
            var expectedCount = int.Parse(caseRow[2], CultureInfo.InvariantCulture);
            Assert.Equal(expectedCount, actual.Count);
            var expected = curveRows.Where(row => row[1] == profile.Name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(expectedCount, expected.Length);

            for (var curveIndex = 0; curveIndex < actual.Count; curveIndex++)
            {
                Assert.Equal(curveIndex, int.Parse(expected[curveIndex][2], CultureInfo.InvariantCulture));
                var curve = points(actual[curveIndex]);
                var coordinates = new[]
                {
                    curve.Start.X, curve.Start.Y,
                    curve.Control1.X, curve.Control1.Y,
                    curve.Control2.X, curve.Control2.Y,
                    curve.End.X, curve.End.Y
                };
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                {
                    var wanted = double.Parse(expected[curveIndex][coordinate + 3], CultureInfo.InvariantCulture);
                    AssertCoordinate(wanted, coordinates[coordinate], profile.Name, curveIndex, coordinate);
                }
            }
        }
    }

    private static void AssertCoordinate(double expected, double actual, string profile, int curve, int coordinate)
    {
        if (double.IsNaN(expected))
        {
            Assert.True(double.IsNaN(actual), $"{profile}, curve {curve}, coordinate {coordinate}: expected NaN, got {actual:R}");
            return;
        }
        if (expected == 0d)
        {
            Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(actual));
            return;
        }
        var expectedUlp = Math.BitIncrement(Math.Abs(expected)) - Math.Abs(expected);
        var actualUlp = Math.BitIncrement(Math.Abs(actual)) - Math.Abs(actual);
        var tolerance = 8d * Math.Max(expectedUlp, actualUlp);
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"{profile}, curve {curve}, coordinate {coordinate}: Rust={expected:R}, C#={actual:R}, tolerance={tolerance:R}");
    }
}
