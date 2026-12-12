using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class BezierV031Tests
{
    [Fact]
    public void CurveFactoryCanConvertAnotherCurveTypeThroughTheGenericDefault()
    {
        var source = Curve<Coord2>.FromPoints(new(1d, 2d), (new(3d, 4d), new(5d, 6d)), new(7d, 8d));

        var converted = ConvertCurve<FactoryCurve, Curve<Coord2>>(source);

        Assert.Equal(source.StartPoint, converted.StartPoint);
        Assert.Equal(source.ControlPoints, converted.ControlPoints);
        Assert.Equal(source.EndPoint, converted.EndPoint);
    }

    [Fact]
    public void CurveFactoryPreservesThePinnedStartEndAndControlPoints()
    {
        var curve = Curve<Coord2>.FromPoints(new(1d, 1d), (new(3d, 3d), new(4d, 4d)), new(2d, 2d));

        Assert.Equal(new Coord2(1d, 1d), curve.StartPoint);
        Assert.Equal(new Coord2(2d, 2d), curve.EndPoint);
        Assert.Equal((new Coord2(3d, 3d), new Coord2(4d, 4d)), curve.ControlPoints);
    }

    [Fact]
    public void CurveEqualityMatchesPinnedDerivedPartialEq()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 1d), (new Coord2(2d, 3d), new Coord2(4d, 5d)), new Coord2(6d, 7d));
        var equal = Curve<Coord2>.FromPoints(new Coord2(0d, 1d), (new Coord2(2d, 3d), new Coord2(4d, 5d)), new Coord2(6d, 7d));
        var different = Curve<Coord2>.FromPoints(new Coord2(0d, 1d), (new Coord2(2d, 3d), new Coord2(4d, 5d)), new Coord2(6d, 8d));
        var nanCurve = Curve<Coord2>.FromPoints(new Coord2(double.NaN, 1d), (new Coord2(2d, 3d), new Coord2(4d, 5d)), new Coord2(6d, 7d));
        var nanCopy = nanCurve.Clone();

        Assert.Equal(curve, equal);
        Assert.True(curve == equal);
        Assert.Equal(curve.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(curve, different);
        Assert.False(nanCurve == nanCopy);
    }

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
    public void ScalarDerivativeReturnsPinnedFirstDerivative()
    {
        Assert.Equal((3d, 3d, 3d), BezierAlgorithms.Derivative4(1d, 2d, 3d, 4d));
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
    public void DirectSubdivide4MatchesBothPinnedParameterRangesAndEndpointSplits()
    {
        const double split = 0.33d;
        const double w1 = 1d, w2 = 2d, w3 = 3d, w4 = 4d;
        var (left, right) = BezierAlgorithms.Subdivide4(split, w1, w2, w3, w4);

        Assert.Equal(w1, left.Start);
        Assert.InRange(Math.Abs(left.Control1 - 1.33d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(left.Control2 - 1.66d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(left.End - 1.99d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(right.Start - left.End), 0d, 1e-12d);
        Assert.InRange(Math.Abs(right.Control1 - 2.66d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(right.Control2 - 3.33d), 0d, 1e-12d);
        Assert.Equal(w4, right.End);

        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            var originalLeft = BezierAlgorithms.Basis(t * split, w1, w2, w3, w4);
            var subdividedLeft = BezierAlgorithms.Basis(t, left.Start, left.Control1, left.Control2, left.End);
            var originalRight = BezierAlgorithms.Basis(split + t * (1d - split), w1, w2, w3, w4);
            var subdividedRight = BezierAlgorithms.Basis(t, right.Start, right.Control1, right.Control2, right.End);

            Assert.True(Math.Abs(originalLeft - subdividedLeft) < 1e-4d);
            Assert.True(Math.Abs(originalRight - subdividedRight) < 1e-4d);
        }

        var generic = BezierAlgorithms.Subdivide4(split,
            new Coord2(w1, 0d), new Coord2(w2, 0d), new Coord2(w3, 0d), new Coord2(w4, 0d));
        Assert.InRange(generic.Left.Control1.DistanceTo(new Coord2(left.Control1, 0d)), 0d, 1e-12d);
        Assert.InRange(generic.Right.Control2.DistanceTo(new Coord2(right.Control2, 0d)), 0d, 1e-12d);

        var atStart = BezierAlgorithms.Subdivide4(0d, w1, w2, w3, w4);
        var atEnd = BezierAlgorithms.Subdivide4(1d, w1, w2, w3, w4);
        Assert.Equal((w1, w1, w1, w1), atStart.Left);
        Assert.Equal((w1, w2, w3, w4), atStart.Right);
        Assert.Equal((w1, w2, w3, w4), atEnd.Left);
        Assert.Equal((w4, w4, w4, w4), atEnd.Right);
    }

    [Fact]
    public void CurveInterfaceSubdivideUsesCallerSelectedOutputFactory()
    {
        const double split = 0.33d;
        var curve = Curve<Coord2>.FromPoints(new Coord2(1d, 1d),
            (new Coord2(3d, 3d), new Coord2(4d, 4d)), new Coord2(2d, 2d));
        IBezierCurve<Curve<Coord2>, Coord2> source = curve;

        var (left, right) = source.Subdivide<FactoryCurve>(split);
        IBezierCurve<FactoryCurve, Coord2> leftCurve = left;
        IBezierCurve<FactoryCurve, Coord2> rightCurve = right;
        var expected = BezierAlgorithms.Subdivide4(split,
            curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);

        Assert.Equal(expected.Left.Start, left.StartPoint);
        Assert.Equal(expected.Left.Control1, left.ControlPoints.Control1);
        Assert.Equal(expected.Left.Control2, left.ControlPoints.Control2);
        Assert.Equal(expected.Left.End, left.EndPoint);
        Assert.Equal(expected.Right.Start, right.StartPoint);
        Assert.Equal(expected.Right.Control1, right.ControlPoints.Control1);
        Assert.Equal(expected.Right.Control2, right.ControlPoints.Control2);
        Assert.Equal(expected.Right.End, right.EndPoint);

        for (var index = 0; index < 100; index++)
        {
            var t = index / 100d;
            Assert.True(leftCurve.PointAtPos(t).DistanceTo(source.PointAtPos(t * split)) < 0.001d);
            Assert.True(rightCurve.PointAtPos(t).DistanceTo(source.PointAtPos(split + t * (1d - split))) < 0.001d);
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
    public void FixedLengthEstimatePreservesThe031SamplingBehavior()
    {
        var curve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1d / 3d, 0d), new Coord2(2d / 3d, 0d)), new Coord2(1d, 0d));
        Assert.Equal(15d / 16d, curve.EstimateLength(1d), 12);
    }
    [Fact]
    public void BezierCoefficientsExposeTheCubicPowerBasis()
    {
        var points = (new Coord2(1d, 2d), new Coord2(4d, 5d), new Coord2(2d, 8d), new Coord2(6d, 3d));
        Assert.Equal((11d, -15d, 9d, 1d), BezierAlgorithms.BezierCoefficients(0, points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Equal((-8d, 0d, 9d, 2d), BezierAlgorithms.BezierCoefficients(1, points.Item1, points.Item2, points.Item3, points.Item4));
    }

    [Fact]
    public void DirectCubicCharacterizationMatchesCurveOverloads()
    {
        var points = (new Coord2(0d, 0d), new Coord2(1d, 3d), new Coord2(2d, -2d), new Coord2(4d, 1d));
        var curve = Curve<Coord2>.FromPoints(points.Item1, (points.Item2, points.Item3), points.Item4);
        Assert.Equal(BezierAlgorithms.CharacterizeCurve(curve), BezierAlgorithms.CharacterizeCubicBezier(points.Item1, points.Item2, points.Item3, points.Item4));
        Assert.Equal(BezierAlgorithms.FeaturesForCurve(curve, 0.01d), BezierAlgorithms.FeaturesForCubicBezier(points.Item1, points.Item2, points.Item3, points.Item4, 0.01d));
    }

    private static TTarget ConvertCurve<TTarget, TSource>(TSource source)
        where TTarget : IBezierCurveFactory<TTarget, Coord2>
        where TSource : IBezierCurve<TSource, Coord2>
        => TTarget.FromCurve(source);

    private readonly struct FactoryCurve : IBezierCurveFactory<FactoryCurve, Coord2>
    {
        private FactoryCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        public FactoryCurve Clone() => this;

        public static FactoryCurve FromPoints(Coord2 startPoint,
            (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(startPoint, controlPoints, endPoint);
    }
}
