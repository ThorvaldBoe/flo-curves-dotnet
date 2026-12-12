using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.Internal;

namespace FloCurves.Tests;

public class NearestPointV080Tests
{
    [Fact]
    public void RustFloatSignumPreservesSignedZeroAndNaNFloatToIntCasting()
    {
        Assert.Equal(1d, RustFloatMath.Signum(0d));
        Assert.Equal(-1d, RustFloatMath.Signum(BitConverter.Int64BitsToDouble(long.MinValue)));
        Assert.True(double.IsNaN(RustFloatMath.Signum(double.NaN)));
        Assert.Equal(0, RustFloatMath.SignumAsInt(double.NaN));
    }

    [Fact]
    public void RustFloatMinAndMaxIgnoreOneNaNOperand()
    {
        Assert.Equal(5d, RustFloatMath.Min(double.NaN, 5d));
        Assert.Equal(5d, RustFloatMath.Min(5d, double.NaN));
        Assert.Equal(5d, RustFloatMath.Max(double.NaN, 5d));
        Assert.Equal(5d, RustFloatMath.Max(5d, double.NaN));
        Assert.True(double.IsNaN(RustFloatMath.Min(double.NaN, double.NaN)));
        Assert.True(double.IsNaN(RustFloatMath.Max(double.NaN, double.NaN)));
    }

    [Fact]
    public void RustFloatTotalCompareOrdersSignedZerosInfinitiesAndNanPayloads()
    {
        var expected = new[]
        {
            BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000002UL)),
            BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001UL)),
            double.NegativeInfinity,
            -1d,
            BitConverter.Int64BitsToDouble(long.MinValue),
            0d,
            1d,
            double.PositiveInfinity,
            BitConverter.Int64BitsToDouble(0x7ff8000000000001L),
            BitConverter.Int64BitsToDouble(0x7ff8000000000002L)
        };
        var actual = expected.Reverse()
            .OrderBy(value => value, Comparer<double>.Create(RustFloatMath.TotalCompare))
            .ToArray();

        Assert.Equal(expected.Select(BitConverter.DoubleToInt64Bits), actual.Select(BitConverter.DoubleToInt64Bits));
        for (var index = 0; index < actual.Length - 1; index++)
            Assert.True(RustFloatMath.TotalCompare(actual[index], actual[index + 1]) < 0);
    }

    [Fact]
    public void NewtonRaphsonParameterClampMapsNaNToZeroLikeRust()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 0d));

        var result = BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate(
            curve, new Coord2(double.NaN, 2d), 0.5d, 12);

        Assert.Equal(0d, result);
    }

    [Fact]
    public void FlatnessUsesRustSignumForSignedZero()
    {
        var points = new[]
        {
            new BezierNearestPoint.Point(0d, 0d),
            new BezierNearestPoint.Point(1d, -0d),
            new BezierNearestPoint.Point(2d, 0d),
            new BezierNearestPoint.Point(3d, 0d)
        };

        Assert.False(BezierNearestPoint.FlatEnough(points));
    }

    [Fact]
    public void FlatnessIgnoresNaNDistanceLikeRustFloatMaximum()
    {
        var points = new[]
        {
            new BezierNearestPoint.Point(0d, 0d),
            new BezierNearestPoint.Point(double.NaN, 1d / 3d),
            new BezierNearestPoint.Point(2d, 2d / 3d),
            new BezierNearestPoint.Point(3d, 1d)
        };

        Assert.True(BezierNearestPoint.FlatEnough(points));
    }

    [Fact]
    public void RootFinderFindsClosestPointOnStraightCurve()
    {
        var line = (new Coord2(0d, 0d), new Coord2(10d, 7d));
        var curve = Curve<Coord2>.FromPoints(line.Item1,
            (new Coord2(10d / 3d, 7d / 3d), new Coord2(20d / 3d, 14d / 3d)), line.Item2);
        var t = BezierAlgorithms.NearestPointOnCurve(curve, new Coord2(1d, 5d));
        var expected = 45d / 149d;
        Assert.InRange(Math.Abs(t - expected), 0d, 1e-7d);
        Assert.InRange(Math.Abs(curve.PointAtPos(t).DistanceTo(new Coord2(1d, 5d)) - Math.Sqrt(1849d / 149d)), 0d, 1e-6d);
    }

    [Theory]
    [InlineData(100d, 130d)]
    [InlineData(-10d, 100d)]
    [InlineData(240d, 220d)]
    public void RootFinderReturnsAClosestParameterForInteriorAndEndpointCases(double x, double y)
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var point = new Coord2(x, y);
        var t = BezierAlgorithms.NearestPointOnCurve(curve, point);
        Assert.InRange(t, 0d, 1d);
        var nearest = curve.PointAtPos(t);
        var sampledMinimum = Enumerable.Range(0, 10001)
            .Select(index => curve.PointAtPos(index / 10000d).DistanceTo(point))
            .Min();
        Assert.True(nearest.DistanceTo(point) <= sampledMinimum + 1e-5d);
    }

    [Fact]
    public void NewtonRefinementClampsEndpointSolutions()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var t = BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate(curve, new Coord2(-10d, 100d), 0d, 12);
        Assert.Equal(0d, t);
    }

    [Fact]
    public void NewtonRaphsonMatchesPinnedStraightLineSourceAssertion()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d), (new(10d / 3d, 7d / 3d), new(20d / 3d, 14d / 3d)), new(10d, 7d));
        var query = new Coord2(1d, 5d);
        var nearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, query));
        var walked = FindNearestPointByWalking(curve, query);
        var projected = new Coord2(450d / 149d, 315d / 149d);

        Assert.True(walked.DistanceTo(nearest) < 0.1d);
        Assert.True(projected.DistanceTo(nearest) < 0.1d);
    }

    [Fact]
    public void NewtonRaphsonMatchesPinnedInteriorCurveSourceAssertion()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var query = new Coord2(100d, 130d);
        var nearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, query));
        var walked = FindNearestPointByWalking(curve, query);

        Assert.True(walked.DistanceTo(nearest) < 0.1d);
    }

    [Fact]
    public void NewtonRaphsonMatchesPinnedStartEndpointSourceAssertion()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var query = new Coord2(-10d, 100d);
        var nearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, query));
        var walked = FindNearestPointByWalking(curve, query);

        Assert.True(walked.DistanceTo(nearest) < 0.1d);
    }

    [Fact]
    public void NewtonRaphsonMatchesPinnedEndEndpointSourceAssertion()
    {
        var curve = Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d));
        var query = new Coord2(240d, 220d);
        var nearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, query));
        var walked = FindNearestPointByWalking(curve, query);

        Assert.True(walked.DistanceTo(nearest) < 0.1d);
    }

    [Fact]
    public void RootFinderAndNewtonMatchPinnedFarEndpointSourceAssertions()
    {
        var curve = Curve<Coord2>.FromPoints(new(259d, 322d), (new(272d, 329d), new(297d, 341d)), new(350d, 397d));
        var query = new Coord2(240d, 220d);
        var walked = FindNearestPointByWalking(curve, query);
        var rootFinderNearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurve(curve, query));
        var newtonNearest = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, query));

        Assert.True(walked.DistanceTo(rootFinderNearest) < 0.1d);
        Assert.True(walked.DistanceTo(newtonNearest) < 0.1d);
    }

    [Fact]
    public void RootFinderMatchesPinnedOffCurveFixtureNine()
    {
        var curve = Curve<Coord2>.FromPoints(new(269.1d, 317.7d), (new(280.1d, 332.7d), new(316.4d, 414.1d)), new(322.4d, 415d));
        var point = new Coord2(371.76500000000004d, 322.565d);

        AssertNearestPointIsWithinSamplingTolerance(curve, point);
    }

    [Fact]
    public void RootFinderMatchesPinnedOffCurveFixtureSeven()
    {
        var curve = Curve<Coord2>.FromPoints(new(269.1d, 317.7d), (new(280.1d, 332.7d), new(316.4d, 414.1d)), new(322.4d, 415d));
        var point = new Coord2(296d, 367d);

        var t = BezierAlgorithms.NearestPointOnCurve(curve, point);
        var nearest = curve.PointAtPos(t);

        Assert.InRange(Math.Abs(t - 0.46760848261424243d), 0d, 1e-15d);
        Assert.InRange(Math.Abs(nearest.X - 295.4423105484258d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(nearest.Y - 367.2790285548721d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(nearest.DistanceTo(point) - 0.62359799456956366d), 0d, 1e-14d);
    }

    [Fact]
    public void RootFinderMatchesPinnedOffCurveFixtureTen()
    {
        var curve = Curve<Coord2>.FromPoints(new(613.1741629120686d, 691.31977047597d),
            (new(666.1741629120686d, 709.31977047597d), new(678.1381074976954d, 703.253746282104d)),
            new(684.1381074976954d, 728.253746282104d));
        var point = new Coord2(644d, 767d);

        AssertNearestPointIsWithinSamplingTolerance(curve, point);
    }

    [Fact]
    public void NewtonRefinementMatchesPinnedFarEndpointFixture()
    {
        var curve = Curve<Coord2>.FromPoints(new(259d, 322d), (new(272d, 329d), new(297d, 341d)), new(350d, 397d));
        var point = new Coord2(240d, 220d);
        var t = BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, point);
        var nearest = curve.PointAtPos(t);
        var sampledMinimum = Enumerable.Range(0, 10001)
            .Select(index => curve.PointAtPos(index / 10000d).DistanceTo(point))
            .Min();

        Assert.True(nearest.DistanceTo(point) <= sampledMinimum + 0.1d);
    }

    [Fact]
    public void RootFinderPassesPinnedPointGridFixture()
    {
        var curve = Curve<Coord2>.FromPoints(new(613.1741629120686d, 691.31977047597d),
            (new(666.1741629120686d, 709.31977047597d), new(678.1381074976954d, 703.253746282104d)),
            new(684.1381074976954d, 728.253746282104d));

        for (var y = 0d; y < 1000d; y += 10d)
        for (var x = 0d; x < 1000d; x += 10d)
        {
            var point = new Coord2(x, y);
            var actual = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurve(curve, point));
            var walked = FindNearestPointByWalking(curve, point);
            Assert.True(actual.DistanceTo(point) <= walked.DistanceTo(point) + 1e-12d,
                $"Nearest point at ({x}, {y}) was farther than the walked reference: actual={actual.DistanceTo(point)}, walked={walked.DistanceTo(point)}");
        }
    }

    [Fact]
    public void RootFinderPassesPinnedFarAwayPointSweeps()
    {
        AssertFarAwayPointSweep(
            Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d)),
            BezierAlgorithms.NearestPointOnCurve);
        AssertFarAwayPointSweep(
            Curve<Coord2>.FromPoints(new(259d, 322d), (new(272d, 329d), new(297d, 341d)), new(350d, 397d)),
            BezierAlgorithms.NearestPointOnCurve);
        AssertFarAwayPointSweep(
            Curve<Coord2>.FromPoints(new(269.1d, 317.7d), (new(280.1d, 332.7d), new(316.4d, 414.1d)), new(322.4d, 415d)),
            BezierAlgorithms.NearestPointOnCurve);
    }

    [Fact]
    public void NewtonRefinementPassesPinnedFarAwayPointSweeps()
    {
        AssertFarAwayPointSweep(
            Curve<Coord2>.FromPoints(new(10d, 100d), (new(90d, 30d), new(40d, 140d)), new(220d, 220d)),
            BezierAlgorithms.NearestPointOnCurveNewtonRaphson);
        AssertFarAwayPointSweep(
            Curve<Coord2>.FromPoints(new(259d, 322d), (new(272d, 329d), new(297d, 341d)), new(350d, 397d)),
            BezierAlgorithms.NearestPointOnCurveNewtonRaphson);
    }

    [Fact]
    public void FeatureSeededNewtonHandlesPinnedLoopQueries()
    {
        var curve = Curve<Coord2>.FromPoints(new(549.2899780273438d, 889.4202270507813d),
            (new(553.4288330078125d, 893.8638305664063d), new(542.5203247070313d, 889.04931640625d)),
            new(548.051025390625d, 891.1853637695313d));

        for (var y = 887d; y <= 895d; y += 2d)
        for (var x = 540d; x <= 556d; x += 2d)
        {
            var point = new Coord2(x, y);
            var actual = curve.PointAtPos(BezierAlgorithms.NearestPointOnCurveNewtonRaphson(curve, point));
            var walked = FindNearestPointByWalking(curve, point);
            Assert.True(actual.DistanceTo(point) <= walked.DistanceTo(point) + 0.1d,
                $"Loop nearest result was worse than the walked reference at ({x}, {y})");
        }
    }

    [Fact]
    public void RootFinderSelectsTheEarlierOfTwoInteriorMinimumBasins()
    {
        // Published flo_curves 0.8.0 archive oracle; the later basin is a local, but not global, minimum.
        var curve = Curve<Coord2>.FromPoints(new(3d, 0d), (new(5d, 1d), new(5d, 6d)), new(3d, -2d));
        var query = new Coord2(5d, 0d);

        var t = BezierAlgorithms.NearestPointOnCurve(curve, query);
        var nearest = curve.PointAtPos(t);
        var competingBasin = curve.PointAtPos(0.8764d);

        Assert.InRange(Math.Abs(t - 0.17352609192969226d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(nearest.X - 3.86048872409580124d), 0d, 1e-11d);
        Assert.InRange(Math.Abs(nearest.Y - 0.79308728163919973d), 0d, 1e-11d);
        Assert.True(nearest.DistanceTo(query) < competingBasin.DistanceTo(query));
    }

    [Fact]
    public void RootFinderSelectsTheLaterOfTwoInteriorMinimumBasins()
    {
        // Published flo_curves 0.8.0 archive oracle; the earlier basin is a local, but not global, minimum.
        var curve = Curve<Coord2>.FromPoints(new(-2d, 5d), (new(-5d, 5d), new(3d, -4d)), new(-5d, 6d));
        var query = new Coord2(-4d, 0d);

        var t = BezierAlgorithms.NearestPointOnCurve(curve, query);
        var nearest = curve.PointAtPos(t);
        var competingBasin = curve.PointAtPos(0.529d);

        Assert.InRange(Math.Abs(t - 0.76736465075120797d), 0d, 1e-12d);
        Assert.InRange(Math.Abs(nearest.X - (-1.67454240385250919d)), 0d, 1e-11d);
        Assert.InRange(Math.Abs(nearest.Y - 1.75321311951695957d), 0d, 1e-11d);
        Assert.True(nearest.DistanceTo(query) < competingBasin.DistanceTo(query));
    }

    private static void AssertNearestPointIsWithinSamplingTolerance(Curve<Coord2> curve, Coord2 point)
    {
        var t = BezierAlgorithms.NearestPointOnCurve(curve, point);
        var nearest = curve.PointAtPos(t);
        var sampledMinimum = Enumerable.Range(0, 10001)
            .Select(index => curve.PointAtPos(index / 10000d).DistanceTo(point))
            .Min();

        Assert.True(nearest.DistanceTo(point) <= sampledMinimum + 0.1d);
    }

    private static Coord2 FindNearestPointByWalking(Curve<Coord2> curve, Coord2 point)
    {
        var nearest = curve.StartPoint;
        var minDistance = double.PositiveInfinity;
        foreach (var section in CurveWalking.WalkCurveEvenly(curve, 0.1d, 0.01d))
        {
            var candidate = curve.PointAtPos(section.TForT(0.5d));
            var distance = candidate.DistanceTo(point);
            if (distance < minDistance) (nearest, minDistance) = (candidate, distance);
        }
        return nearest;
    }

    private static void AssertFarAwayPointSweep(Curve<Coord2> curve, Func<Curve<Coord2>, Coord2, double> nearestParameter)
    {
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var (control1, control2) = curve.ControlPoints;
        var qn1 = (control1 - start) * 3d;
        var qn2 = (control2 - control1) * 3d;
        var qn3 = (end - control2) * 3d;
        var baseline = end - start;
        var offset = new Coord2(100d, 0d);

        for (var index = 0; index <= 100; index++)
        {
            var t = index / 100d;
            var testPoint = start + baseline * t + offset;
            var nearestT = nearestParameter(curve, testPoint);
            var nearest = curve.PointAtPos(nearestT);
            var iterNearest = FindNearestPointByWalking(curve, testPoint);

            if (iterNearest.DistanceTo(nearest) < 0.1d) continue;

            var tangent = BezierAlgorithms.DeCasteljau3(nearestT, qn1, qn2, qn3).ToUnitVector();
            var pointOffset = (testPoint - nearest).ToUnitVector();
            Assert.True(Math.Abs(tangent.Dot(pointOffset)) < 0.001d || nearestT <= 0d || nearestT >= 1d,
                $"Nearest result was not perpendicular at sweep t={t}, curve parameter={nearestT}");
            Assert.True(nearest.DistanceTo(testPoint) < iterNearest.DistanceTo(testPoint) + 0.001d,
                $"Nearest result was worse than the walked reference at sweep t={t}");
        }
    }
}
