using System.Globalization;
using FloCurves;
using Curve031 = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Curve080 = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fit031 = FloCurves.V0_3_1.Bezier.CurveFitting;
using Fit080 = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public sealed class CurveFitSubnormalOracleTests
{
    [WindowsLinuxFact]
    public void V031SubnormalProfilesMatchPinnedRustByExactCoordinateBits() =>
        AssertMatches("curve-fit-subnormal-profile-0.3.1-rust.csv", Fit031.FitCurve<Coord2>,
            curve => (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    [WindowsLinuxFact]
    public void V080SubnormalProfilesMatchPinnedRustByExactCoordinateBits() =>
        AssertMatches("curve-fit-subnormal-profile-0.8.0-rust.csv", Fit080.FitCurve<Coord2>,
            curve => (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    private static readonly (string Name, double Scale, bool Reverse)[] Profiles =
    [
        ("min_subnormal_forward", double.Epsilon, false),
        ("min_subnormal_reversed", double.Epsilon, true),
        ("sixteen_subnormal_steps_forward", 16d * double.Epsilon, false),
        ("sixteen_subnormal_steps_reversed", 16d * double.Epsilon, true),
        ("min_normal_forward", Math.ScaleB(1d, -1022), false),
        ("min_normal_reversed", Math.ScaleB(1d, -1022), true)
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
        var rows = File.ReadAllLines(fixturePath).Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(6, Profiles.Length);

        foreach (var profile in Profiles)
        {
            var samples = Shape.Select(point => new Coord2(point.X * profile.Scale, point.Y * profile.Scale)).ToArray();
            if (profile.Reverse) Array.Reverse(samples);
            var curves = Assert.IsAssignableFrom<IReadOnlyList<TCurve>>(fit(samples, 0d));
            var expected = rows.Where(row => row[0] == profile.Name).ToArray();
            Assert.Single(curves);
            var row = Assert.Single(expected);
            Assert.Equal("0", row[1]);
            var curve = points(curves[0]);
            var actual = new[]
            {
                curve.Start.X, curve.Start.Y,
                curve.Control1.X, curve.Control1.Y,
                curve.Control2.X, curve.Control2.Y,
                curve.End.X, curve.End.Y
            };
            Assert.Equal(8, actual.Length);
            for (var index = 0; index < actual.Length; index++)
            {
                var expectedValue = double.Parse(row[index + 2], CultureInfo.InvariantCulture);
                if (double.IsNaN(expectedValue))
                    Assert.True(double.IsNaN(actual[index]), $"{profile.Name} coordinate {index}: expected NaN, got {actual[index]:R}");
                else
                    Assert.Equal(BitConverter.DoubleToInt64Bits(expectedValue), BitConverter.DoubleToInt64Bits(actual[index]));
            }
        }
    }
}
