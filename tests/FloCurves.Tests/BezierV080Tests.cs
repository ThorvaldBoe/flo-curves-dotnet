using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class BezierV080Tests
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
    [Fact]
    public void TinyCurveMatchesTheUpstreamPointLengthDefinition()
    {
        var tiny = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1e-7d, 0d), new Coord2(2e-7d, 0d)), new Coord2(3e-7d, 0d));
        var tinyLoop = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1e-7d, 1e-7d), new Coord2(-1e-7d, 1e-7d)), new Coord2(0d, 0d));
        var longCurve = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1d, 0d), new Coord2(2d, 0d)), new Coord2(3d, 0d));
        var atLengthThreshold = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(0d, 0d), new Coord2(0d, 0d)), new Coord2(1e-6d, 0d));
        var justBeyondEndpointThreshold = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(0d, 0d), new Coord2(0d, 0d)), new Coord2(1.0001e-6d, 0d));
        var closedButLongControlPolygon = Curve<Coord2>.FromPoints(new Coord2(0d, 0d), (new Coord2(1e-6d, 0d), new Coord2(0d, 0d)), new Coord2(0d, 0d));

        Assert.True(tiny.IsTiny());
        Assert.True(tinyLoop.IsTiny());
        Assert.False(longCurve.IsTiny());
        Assert.True(atLengthThreshold.IsTiny());
        Assert.False(justBeyondEndpointThreshold.IsTiny());
        Assert.False(closedButLongControlPolygon.IsTiny());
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
