using FloCurves;
using BezierAlgorithmsV031 = FloCurves.V0_3_1.Bezier.BezierAlgorithms;

namespace FloCurves.Tests;

public class BezierUsizeApiV031Tests
{
    [Fact]
    public void BezierComponentSelectorUsesNativeSizeAndRejectsNegativeCompatibilityValues()
    {
        var points = (new Coord2(1d, 2d), new Coord2(4d, 5d), new Coord2(2d, 8d), new Coord2(6d, 3d));

        Assert.Equal(BezierAlgorithmsV031.BezierCoefficients((nuint)0, points.Item1, points.Item2, points.Item3, points.Item4),
            BezierAlgorithmsV031.BezierCoefficients(0, points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Equal(BezierAlgorithmsV031.BezierCoefficients((nuint)1, points.Item1, points.Item2, points.Item3, points.Item4),
            BezierAlgorithmsV031.BezierCoefficients(1, points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithmsV031.BezierCoefficients(-1,
            points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithmsV031.BezierCoefficients(nuint.MaxValue,
            points.Item1, points.Item2, points.Item3, points.Item4));
    }
}
