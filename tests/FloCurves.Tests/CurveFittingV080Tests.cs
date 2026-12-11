using System.Globalization;
using FloCurves;
using FloCurves.Geometry;
using Bezier = FloCurves.V0_8_0.Bezier;
using Curve = FloCurves.V0_8_0.Bezier.Curve<FloCurves.Coord2>;
using Fitting = FloCurves.V0_8_0.Bezier.CurveFitting;

namespace FloCurves.Tests;

public class CurveFittingV0_8_0Tests
{
    [Fact]
    public void PublishedArchiveBasicFitProducesFifteenAccurateSegments()
    {
        var source = Curve.FromPoints(new(412d, 500d),
            (new Coord2(442d, 520d), new Coord2(163d, 504d)), new(308d, 665d));
        var fitted = FitSamplesFrom(source, 0.01d);
        Assert.Equal(15, fitted.Count);
        AssertFitsWithin(source, fitted, 0.02d);
    }

    [Fact]
    public void PublishedArchiveDegenerateFitProducesThirteenAccurateSegments()
    {
        var source = Curve.FromPoints(new(412d, 500d),
            (new Coord2(412d, 500d), new Coord2(163d, 504d)), new(308d, 665d));
        var fitted = FitSamplesFrom(source, 0.01d);
        Assert.Equal(13, fitted.Count);
        AssertFitsWithin(source, fitted, 0.02d);
    }

    [Fact]
    public void PublishedArchiveStraightLineFitProducesOneAccurateSegment()
    {
        var start = new Coord2(412d, 500d);
        var end = new Coord2(308d, 665d);
        var direction = end - start;
        var source = Curve.FromPoints(start,
            (start + direction * 0.3333d, start + direction * 0.6666d), end);
        var fitted = FitSamplesFrom(source, 0.01d);
        Assert.Single(fitted);
        AssertFitsWithin(source, fitted, 0.001d);
    }

    [Fact]
    public void PublishedArchiveSquareFitProducesTwentyFiveSegmentsAlongTheBoundary()
    {
        var points = Enumerable.Range(0, 101).Select(index =>
        {
            var position = index % 25 / 25d * 100d;
            if (index < 25) return new Coord2(100d + position, 100d);
            if (index < 50) return new Coord2(200d, 100d + position);
            if (index < 75) return new Coord2(200d - position, 200d);
            return new Coord2(100d, 200d - position);
        }).ToArray();
        var fitted = Fitting.FitCurve<Coord2>(points, 0.01d)!;
        Assert.Equal(25, fitted.Count);
        foreach (var curve in fitted)
        for (var step = 0; step <= 20; step++)
        {
            var point = curve.PointAtPos(step / 20d);
            var distanceToSide = Math.Min(Math.Min(Math.Abs(point.X - 100d), Math.Abs(point.X - 200d)),
                Math.Min(Math.Abs(point.Y - 100d), Math.Abs(point.Y - 200d)));
            Assert.True(distanceToSide < 0.01d, $"Fitted point {point} left the square boundary.");
        }
    }

    private static IReadOnlyList<Curve> FitSamplesFrom(Curve source, double maxError)
    {
        var points = Enumerable.Range(0, 101)
            .Select(index => source.PointAtPos(index / 100d)).ToArray();
        return Fitting.FitCurve<Coord2>(points, maxError)!;
    }

    private static void AssertFitsWithin(Curve source,
        IReadOnlyList<Curve> fitted, double tolerance)
    {
        foreach (var curve in fitted)
        for (var step = 0; step <= 20; step++)
        {
            var distance = Bezier.Curve2DExtensions.DistanceTo<Curve, Coord2>(source, curve.PointAtPos(step / 20d));
            Assert.True(distance < tolerance, $"Fitted point exceeded tolerance: {distance} >= {tolerance}.");
        }
    }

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
    public void ClosedCurveFitMatchesPinnedRustForInsufficientAndTwoPointInputs()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "fit-curve-loop-degenerate-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var results = rows.Where(row => row[0] == "result").ToDictionary(row => row[1]);
        Assert.Equal("none", results["empty"][2]);
        Assert.Equal("none", results["one"][2]);
        Assert.Null(Fitting.FitCurveLoop<Coord2>(Array.Empty<Coord2>(), 0.01d));
        Assert.Null(Fitting.FitCurveLoop<Coord2>([new Coord2(2d, 3d)], 0.01d));

        var points = new[] { new Coord2(2d, 3d), new Coord2(8d, 9d) };
        Assert.Equal("1", results["two"][2]);
        var expected = Assert.Single(rows.Where(row => row[0] == "curve" && row[1] == "two"));
        var fitted = Assert.Single(Fitting.FitCurveLoop<Coord2>(points, 0.01d)!);
        AssertPointNear(expected, 3, fitted.StartPoint);
        AssertPointNear(expected, 5, fitted.ControlPoints.Control1);
        AssertPointNear(expected, 7, fitted.ControlPoints.Control2);
        AssertPointNear(expected, 9, fitted.EndPoint);

        static void AssertPointNear(string[] row, int offset, Coord2 actual)
        {
            Assert.InRange(Math.Abs(double.Parse(row[offset], CultureInfo.InvariantCulture) - actual.X), 0d, 1e-12d);
            Assert.InRange(Math.Abs(double.Parse(row[offset + 1], CultureInfo.InvariantCulture) - actual.Y), 0d, 1e-12d);
        }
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

