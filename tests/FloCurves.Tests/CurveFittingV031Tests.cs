using FloCurves;
using FloCurves.Geometry;
using Curve = FloCurves.V0_3_1.Bezier.Curve<FloCurves.Coord2>;
using Fitting = FloCurves.V0_3_1.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingV0_3_1Tests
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

    [Fact]
    public void BuiltInAndFactoryFittingOverloadsConstructEquivalentCurves()
    {
        var points = new[]
        {
            new Coord2(1d, 2d), new Coord2(2d, 8d), new Coord2(4d, 10d),
            new Coord2(7d, 7d), new Coord2(10d, 3d)
        };

        var automaticBuiltIn = Fitting.FitCurve<Coord2>(points, 0.25d)!;
        var automaticFactory = Fitting.FitCurve<FactoryCurve, Coord2>(points, 0.25d)!;
        AssertEquivalent(automaticBuiltIn, automaticFactory);

        var startTangent = new Coord2(0.15d, 0.99d);
        var endTangent = new Coord2(0.85d, -0.52d);
        var cubicBuiltIn = Fitting.FitCurveCubic<Coord2>(points, startTangent, endTangent, 0.25d);
        var cubicFactory = Fitting.FitCurveCubic<FactoryCurve, Coord2>(points, startTangent, endTangent, 0.25d);
        AssertEquivalent(cubicBuiltIn, cubicFactory);
    }

    [Fact]
    public void FactoryFitFromPointsMatchesTheMappedVisionCortexCall()
    {
        var points = new[]
        {
            new Coord2(0d, 0d), new Coord2(8d, 18d), new Coord2(16d, 31d),
            new Coord2(24d, 34d), new Coord2(32d, 29d), new Coord2(40d, 15d), new Coord2(48d, 1d)
        };

        var builtIn = Fitting.FitCurve<Coord2>(points, 0.75d)!;
        var throughFactory = FitFromPoints<FactoryCurve>(points, 0.75d)!;

        AssertEquivalent(builtIn, throughFactory);
    }

    private static IReadOnlyList<TCurve>? FitFromPoints<TCurve>(IReadOnlyList<Coord2> points, double maxError)
        where TCurve : FloCurves.V0_3_1.Bezier.IBezierCurveFactory<TCurve, Coord2>
        => TCurve.FitFromPoints(points, maxError);

    [Fact]
    public void DirectCubicFitRejectsZeroAndOneInputPoints()
    {
        var startTangent = new Coord2(1d, 0d);
        var endTangent = new Coord2(-1d, 0d);
        var inputs = new IReadOnlyList<Coord2>[]
        {
            Array.Empty<Coord2>(),
            [new Coord2(1d, 2d)]
        };

        foreach (var points in inputs)
        {
            Assert.Throws<ArgumentException>(() =>
                Fitting.FitCurveCubic<Coord2>(points, startTangent, endTangent, 0.1d));
            Assert.Throws<ArgumentException>(() =>
                Fitting.FitCurveCubic<FactoryCurve, Coord2>(points, startTangent, endTangent, 0.1d));
        }
    }

    private static void AssertEquivalent(IReadOnlyList<Curve> expected, IReadOnlyList<FactoryCurve> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            Assert.IsType<FactoryCurve>(actual[index]);
            Assert.Equal(expected[index].StartPoint, actual[index].StartPoint);
            Assert.Equal(expected[index].ControlPoints, actual[index].ControlPoints);
            Assert.Equal(expected[index].EndPoint, actual[index].EndPoint);
        }
    }

    private readonly struct FactoryCurve : FloCurves.V0_3_1.Bezier.IBezierCurveFactory<FactoryCurve, Coord2>
    {
        public Coord2 StartPoint { get; }
        public (Coord2 Control1, Coord2 Control2) ControlPoints { get; }
        public Coord2 EndPoint { get; }

        private FactoryCurve(Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

        public FactoryCurve Clone() => this;

        public static FactoryCurve FromPoints(
            Coord2 startPoint, (Coord2 Control1, Coord2 Control2) controlPoints, Coord2 endPoint)
            => new(startPoint, controlPoints, endPoint);
    }
}
