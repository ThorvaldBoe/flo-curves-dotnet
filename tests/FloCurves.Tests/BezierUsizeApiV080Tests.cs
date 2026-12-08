using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BezierUsizeApiV080Tests
{
    [Fact]
    public void BezierComponentSelectorAcceptsUnsignedSizeAndRejectsInvalidSignedValues()
    {
        var points = (new Coord2(1d, 2d), new Coord2(4d, 5d), new Coord2(2d, 8d), new Coord2(6d, 3d));

        Assert.Equal(BezierAlgorithms.BezierCoefficients(0u, points.Item1, points.Item2, points.Item3, points.Item4),
            BezierAlgorithms.BezierCoefficients(0, points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithms.BezierCoefficients(-1, points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithms.BezierCoefficients(nuint.MaxValue, points.Item1, points.Item2, points.Item3, points.Item4));
    }

    [Fact]
    public void BuiltInAndGenericUnevenWalksAcceptUnsignedCountsAndSignedWrappersRejectNegativeCounts()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d, 1d)), new(3d, 0d));
        nuint count = 2;

        var builtInSections = CurveWalking.WalkCurveUnevenly(curve, count).ToArray();
        var genericSections = CurveWalking.WalkCurveUnevenly<Curve<Coord2>, Coord2>(curve, count).ToArray();
        Assert.Equal(2, builtInSections.Length);
        Assert.Equal(2, genericSections.Length);
        Assert.Equal((0d, 0.5d), builtInSections[0].OriginalCurveTValues());
        Assert.Empty(CurveWalking.WalkCurveUnevenly(curve, (nuint)0));
        Assert.Empty(CurveWalking.WalkCurveUnevenly<Curve<Coord2>, Coord2>(curve, (nuint)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveWalking.WalkCurveUnevenly(curve, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CurveWalking.WalkCurveUnevenly<Curve<Coord2>, Coord2>(curve, -1));
        var beyondInt32 = (nuint)int.MaxValue + 1;
        var builtInWideWalk = CurveWalking.WalkCurveUnevenly(curve, beyondInt32).Take(2).ToArray();
        var genericWideWalk = CurveWalking.WalkCurveUnevenly<Curve<Coord2>, Coord2>(curve, beyondInt32).Take(2).ToArray();
        Assert.Equal(2, builtInWideWalk.Length);
        Assert.Equal(2, genericWideWalk.Length);
        Assert.Equal((0d, 1d / (double)beyondInt32), builtInWideWalk[0].OriginalCurveTValues());
    }

    [Fact]
    public void ConcreteAndGenericNewtonMethodsAcceptUnsignedIterationsAndRejectNegativeSignedCounts()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 0d), new(2d, 0d)), new(3d, 0d));
        var point = new Coord2(1.5d, 1d);
        nuint iterations = 0;

        Assert.Equal(0.5d, BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate(curve, point, 0.5d, iterations));
        Assert.Equal(0.5d, BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate<Curve<Coord2>, Coord2>(curve, point, 0.5d, iterations));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate(curve, point, 0.5d, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate<Curve<Coord2>, Coord2>(curve, point, 0.5d, -1));
        var beyondInt32 = (nuint)int.MaxValue + 1;
        Assert.Equal(0.5d, BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate(curve, point, 0.5d, beyondInt32));
        Assert.Equal(0.5d, BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate<Curve<Coord2>, Coord2>(curve, point, 0.5d, beyondInt32));
    }
}
