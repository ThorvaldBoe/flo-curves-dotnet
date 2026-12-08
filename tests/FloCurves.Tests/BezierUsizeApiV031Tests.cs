using FloCurves;
using BezierAlgorithmsV031 = FloCurves.V0_3_1.Bezier.BezierAlgorithms;
using CurveWalkingV031 = FloCurves.Supplemental.V0_3_1.Bezier.CurveWalking;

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

    [Fact]
    public void BuiltInAndGenericUnevenWalksAcceptNativeSizeCounts()
    {
        var curve = FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(
            new(0d, 0d), (new(1d, 1d), new(2d, 1d)), new(3d, 0d));
        nuint count = 2;

        var builtInSections = CurveWalkingV031.WalkCurveUnevenly(curve, count).ToArray();
        var genericSections = CurveWalkingV031
            .WalkCurveUnevenly<FloCurves.V0_3_1.Bezier.Curve<Coord2>, Coord2>(curve, count).ToArray();
        Assert.Equal(2, builtInSections.Length);
        Assert.Equal(2, genericSections.Length);
        Assert.Empty(CurveWalkingV031.WalkCurveUnevenly(curve, (nuint)0));
        Assert.Empty(CurveWalkingV031
            .WalkCurveUnevenly<FloCurves.V0_3_1.Bezier.Curve<Coord2>, Coord2>(curve, (nuint)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveWalkingV031.WalkCurveUnevenly(curve, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveWalkingV031
            .WalkCurveUnevenly<FloCurves.V0_3_1.Bezier.Curve<Coord2>, Coord2>(curve, -1));
        var beyondInt32 = (nuint)int.MaxValue + 1;
        Assert.Equal(2, CurveWalkingV031.WalkCurveUnevenly(curve, beyondInt32).Take(2).Count());
        Assert.Equal(2, CurveWalkingV031
            .WalkCurveUnevenly<FloCurves.V0_3_1.Bezier.Curve<Coord2>, Coord2>(curve, beyondInt32).Take(2).Count());
    }
}
