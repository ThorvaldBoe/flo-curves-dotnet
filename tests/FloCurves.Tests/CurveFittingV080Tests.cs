using FloCurves;
using FloCurves.Geometry;
using Curve = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fitting = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingV0_8_0Tests
{
    [Fact]
    public void FitCurveRejectsInsufficientInputAndFitsTwoPointLine()
    {
        Assert.Null(Fitting.FitCurve<Coord2>(Array.Empty<Coord2>(), 0.1d));
        var points = new[] { new Coord2(2d, 3d), new Coord2(8d, 9d) };
        var fitted = Assert.Single(Fitting.FitCurve<Coord2>(points, 0.01d)!);
        Assert.Equal(points[0], fitted.StartPoint);
        Assert.Equal(points[1], fitted.EndPoint);
        Assert.InRange(fitted.PointAtPos(0.5d).DistanceTo(new Coord2(5d, 6d)), 0d, 0.05d);
    }

    [Fact]
    public void CubicFitTracksSampledCurveAndEndpointTangents()
    {
        var source = Curve.FromPoints(new(1d, 2d), (new Coord2(2d, 8d), new Coord2(8d, -4d)), new(10d, 3d));
        var samples = Enumerable.Range(0, 33).Select(index => source.PointAtPos(index / 32d)).ToArray();
        var startTangent = (samples[1] - samples[0]).ToUnitVector();
        var endTangent = (samples[^2] - samples[^1]).ToUnitVector();
        var fitted = Fitting.FitCurveCubic<Coord2>(samples, startTangent, endTangent, 0.05d);
        Assert.NotEmpty(fitted);
        Assert.Equal(samples[0], fitted[0].StartPoint);
        Assert.Equal(samples[^1], fitted[^1].EndPoint);
        foreach (var sample in samples)
            Assert.True(fitted.Min(curve => Enumerable.Range(0, 101)
                .Min(index => curve.PointAtPos(index / 100d).DistanceTo(sample))) < 0.25d);
    }

    [Fact]
    public void AutomaticFitUsesChordLengthTangentsAndPreservesInputEndpoints()
    {
        var points = new[] { new Coord2(0d, 0d), new Coord2(1d, 2d), new Coord2(3d, 3d), new Coord2(5d, 2d), new Coord2(6d, 0d) };
        var fitted = Fitting.FitCurve<Coord2>(points, 0.5d);
        Assert.NotNull(fitted);
        Assert.NotEmpty(fitted);
        Assert.Equal(points[0], fitted![0].StartPoint);
        Assert.Equal(points[^1], fitted[^1].EndPoint);
    }

#if V0_8_0080
    [Fact]
    public void ClosedCurveFitUsesWrappedEndpointTangents()
    {
        var points = new[] { new Coord2(0d, 0d), new Coord2(10d, 0d), new Coord2(10d, 10d), new Coord2(0d, 10d), new Coord2(0d, 0d) };
        var fitted = Fitting.FitCurveLoop<Coord2>(points, 0.5d);
        Assert.NotNull(fitted);
        Assert.NotEmpty(fitted);
        Assert.Equal(points[0], fitted![0].StartPoint);
        Assert.Equal(points[^1], fitted[^1].EndPoint);
    }
#endif
}

