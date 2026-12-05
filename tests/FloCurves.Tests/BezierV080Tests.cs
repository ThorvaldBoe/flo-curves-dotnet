using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BezierV080Tests
{
    [Fact]
    public void BasisHasExpectedEndpointsAndAgreesWithDeCasteljau()
    {
        Assert.Equal(2d, BezierAlgorithms.Basis(0d, new Coord2(2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d), new Coord2(5d, 0d)).X);
        Assert.Equal(5d, BezierAlgorithms.Basis(1d, new Coord2(2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d), new Coord2(5d, 0d)).X);
        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            var basis = BezierAlgorithms.Basis(t, new Coord2(2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d), new Coord2(5d, 0d)).X;
            var deCasteljau = BezierAlgorithms.DeCasteljau4(t, new Coord2(2d, 0d), new Coord2(3d, 0d), new Coord2(4d, 0d), new Coord2(5d, 0d)).X;
            Assert.InRange(Math.Abs(basis - deCasteljau), 0d, 0.0001d);
        }
    }
    [Fact]
    public void CurveEvaluationAndSubdivisionsMatchTheOriginalParameterRanges()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(1d, 1d), (new Coord2(3d, 3d), new Coord2(4d, 4d)), new Coord2(2d, 2d));
        var (left, right) = curve.Subdivide(0.33d);
        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            Assert.True(curve.PointAtPos(t).DistanceTo(BezierAlgorithms.DeCasteljau4(t,
                new Coord2(1d, 1d), new Coord2(3d, 3d), new Coord2(4d, 4d), new Coord2(2d, 2d))) < 0.001d);
            Assert.True(left.PointAtPos(t).DistanceTo(curve.PointAtPos(t * 0.33d)) < 0.001d);
            Assert.True(right.PointAtPos(t).DistanceTo(curve.PointAtPos(0.33d + t * (1d - 0.33d))) < 0.001d);
        }
    }

    [Fact]
    public void ReverseSwapsEndpointsAndControlPoints()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(1d, 2d), (new Coord2(3d, 4d), new Coord2(5d, 6d)), new Coord2(7d, 8d));
        var reverse = curve.Reverse();
        Assert.Equal(curve.EndPoint, reverse.StartPoint);
        Assert.Equal(curve.StartPoint, reverse.EndPoint);
        Assert.Equal((new Coord2(5d, 6d), new Coord2(3d, 4d)), reverse.ControlPoints);
    }

    [Fact]
    public void AdaptiveLengthEstimateIncludesTheWholeStraightCurve()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1d / 3d, 0d), new Coord2(2d / 3d, 0d)), new Coord2(1d, 0d));
        Assert.Equal(1d, curve.EstimateLength(), 12);
        Assert.Equal(1d, curve.EstimateLength(0.001d), 12);
    }
}