using FloCurves;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class SelfIntersectionV031Tests
{
    [Fact]
    public void FindsThePinnedSimpleSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(148d, 151d), (new(292d, 199d), new(73d, 221d)), new(249d, 136d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    [Fact]
    public void FindsAWholeCurveLoopAtTheParameterBoundaries()
    {
        var curve = Curve<Coord2>.FromPoints(new(205d, 159d), (new(81d, 219d), new(287d, 227d)), new(205d, 159d));
        var intersection = AssertIntersectionIsNear(curve, 0.01d);

        Assert.True(intersection.FirstT <= 0d);
        Assert.True(intersection.SecondT >= 1d);
    }

    [Fact]
    public void FindsThePinnedNarrowLoopSelfIntersection()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));
        AssertIntersectionIsNear(curve, 0.01d);
    }

    private static (double FirstT, double SecondT) AssertIntersectionIsNear(Curve<Coord2> curve, double accuracy)
    {
        var result = BezierAlgorithms.FindSelfIntersectionPoint(curve, accuracy);
        Assert.NotNull(result);
        var intersection = result.Value;
        var first = curve.PointAtPos(intersection.FirstT);
        var second = curve.PointAtPos(intersection.SecondT);
        Assert.InRange(first.DistanceTo(second), 0d, accuracy);
        return intersection;
    }
}
