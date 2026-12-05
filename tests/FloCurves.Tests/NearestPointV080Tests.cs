using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class NearestPointV080Tests
{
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
    public void RootFinderMatchesPinnedOffCurveFixtureNine()
    {
        var curve = Curve<Coord2>.FromPoints(new(269.1d, 317.7d), (new(280.1d, 332.7d), new(316.4d, 414.1d)), new(322.4d, 415d));
        var point = new Coord2(371.76500000000004d, 322.565d);

        AssertNearestPointIsWithinSamplingTolerance(curve, point);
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

    private static void AssertNearestPointIsWithinSamplingTolerance(Curve<Coord2> curve, Coord2 point)
    {
        var t = BezierAlgorithms.NearestPointOnCurve(curve, point);
        var nearest = curve.PointAtPos(t);
        var sampledMinimum = Enumerable.Range(0, 10001)
            .Select(index => curve.PointAtPos(index / 10000d).DistanceTo(point))
            .Min();

        Assert.True(nearest.DistanceTo(point) <= sampledMinimum + 0.1d);
    }
}
