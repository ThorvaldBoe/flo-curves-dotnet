using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class LineV031Tests
{
    [Fact]
    public void CoefficientsProjectPointsAndReportDistance()
    {
        var line = new FloCurves.V0_3_1.Line.Line<Coord2>(new(0d, 0d), new(10d, 0d));
        var (a, b, c) = line.Coefficients();
        Assert.Equal((0d, 1d, 0d), (a, b, c));
        Assert.Equal(0d, line.DistanceTo(new Coord2(4d, 0d)), 10);
        Assert.Equal(3d, line.DistanceTo(new Coord2(4d, 3d)), 10);
        Assert.Equal(0.4d, line.PosForPoint(new Coord2(4d, 3d)), 10);

        var vertical = new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(2d, 9d));
        Assert.Equal(1d, vertical.DistanceTo(new Coord2(3d, 4d)), 10);
        Assert.Equal(-2d, vertical.DistanceTo(new Coord2(0d, 0d)), 10);
        var diagonal = new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(5d, 9d));
        Assert.Equal(0d, diagonal.DistanceTo(new Coord2(3.5d, 6d)), 10);
        Assert.Equal(0.4472d, diagonal.DistanceTo(new Coord2(3d, 4d)), 3);
    }

    [Fact]
    public void DegenerateLineCoefficientNormalizationMatchesPinnedImplementation()
    {
        var point = new Coord2(3d, -2d);
        var line = new FloCurves.V0_3_1.Line.Line<Coord2>(point, point);
        var unnormalized = line.UnnormalizedCoefficients();

        Assert.Equal((0d, 0d, 0d), (unnormalized.A, unnormalized.B, unnormalized.C));
        Assert.Equal(0d, unnormalized.A);
        Assert.Equal(0d, unnormalized.B);
        Assert.Equal(0d, unnormalized.C);

        // The Rust documentation promises zero coefficients, but normalization
        // divides the zero tuple by a zero magnitude and yields NaNs.
        var normalized = line.Coefficients();
        Assert.True(double.IsNaN(normalized.A));
        Assert.True(double.IsNaN(normalized.B));
        Assert.True(double.IsNaN(normalized.C));
    }

    [Fact]
    public void CoefficientsContainEveryPinnedLineSampleAndPreserveSignedDistance()
    {
        var lines = new[]
        {
            (new Coord2(2d, 3d), new Coord2(7d, 6d)),
            (new Coord2(7d, 6d), new Coord2(2d, 3d)),
            (new Coord2(2d, 3d), new Coord2(7d, 3d)),
            (new Coord2(2d, 3d), new Coord2(2d, 6d)),
            (new Coord2(2d, 3d), new Coord2(5d, 9d))
        };

        foreach (var (start, end) in lines)
        {
            var line = new FloCurves.V0_3_1.Line.Line<Coord2>(start, end);
            var coefficients = line.Coefficients();
            for (var sample = 0; sample <= 16; sample++)
            {
                var point = line.PointAtPos(sample / 16d);
                Assert.InRange(Math.Abs(coefficients.A * point.X + coefficients.B * point.Y + coefficients.C), 0d, 0.001d);
            }
        }

        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(8d, 3d)).DistanceTo(new(4d, 3d))), 0d, 0.001d);
        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(2d, 9d)).DistanceTo(new(2d, 5d))), 0d, 0.001d);
        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(5d, 9d)).DistanceTo(new(3.5d, 6d))), 0d, 0.001d);
        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(8d, 3d)).DistanceTo(new(3d, 0d)) + 3d), 0d, 0.001d);
        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(2d, 9d)).DistanceTo(new(0d, 0d)) + 2d), 0d, 0.001d);
        Assert.InRange(Math.Abs(new FloCurves.V0_3_1.Line.Line<Coord2>(new(2d, 3d), new(5d, 9d)).DistanceTo(new(3d, 4d)) - 0.4472d), 0d, 0.001d);
    }

    [Fact]
    public void LineIntersectionAndRectangleClippingRespectBounds()
    {
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(
            new Coord2(0d, 0d), new Coord2(4d, 4d), new Coord2(0d, 4d), new Coord2(4d, 0d), out var hit));
        Assert.Equal(new Coord2(2d, 2d), hit);
        Assert.False(FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(
            new Coord2(0d, 0d), new Coord2(1d, 0d), new Coord2(2d, -1d), new Coord2(2d, 1d), out _));
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryClipToBounds(
            new Coord2(-1d, 2d), new Coord2(5d, 2d), new Coord2(0d, 0d), new Coord2(4d, 4d), out var clipped));
        Assert.Equal(new Coord2(0d, 2d), clipped.Start);
        Assert.Equal(new Coord2(4d, 2d), clipped.End);
    }

    [Fact]
    public void FiniteLineIntersectionsMatchThePinnedPointsAndMiss()
    {
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(
            new Coord2(-1d, 0d), new Coord2(1d, 0d), new Coord2(0d, 1d), new Coord2(0d, -1d), out var origin));
        Assert.InRange(origin.DistanceTo(new Coord2(0d, 0d)), 0d, 0.01d);

        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(
            new Coord2(10d, 20d), new Coord2(50d, 60d), new Coord2(10d, 45d), new Coord2(50d, 35d), out var other));
        Assert.InRange(other.DistanceTo(new Coord2(30d, 40d)), 0d, 0.01d);

        Assert.False(FloCurves.V0_3_1.Line.LineOperations.TryLineIntersection(
            new Coord2(12d, 13d), new Coord2(24d, 30d), new Coord2(1d, 1d), new Coord2(0d, -1d), out _));
    }

    [Fact]
    public void RectangleClippingMatchesPinnedInsideAndEndpointOrderCases()
    {
        var min = new Coord2(1d, 1d);
        var max = new Coord2(10d, 10d);
        var cases = new[]
        {
            (Start: new Coord2(5d, 3d), End: new Coord2(7d, 9d), Expected: true, ClipStart: new Coord2(5d, 3d), ClipEnd: new Coord2(7d, 9d)),
            (Start: new Coord2(-10d, 4d), End: new Coord2(20d, 4d), Expected: true, ClipStart: new Coord2(1d, 4d), ClipEnd: new Coord2(10d, 4d)),
            (Start: new Coord2(5d, 4d), End: new Coord2(20d, 4d), Expected: true, ClipStart: new Coord2(5d, 4d), ClipEnd: new Coord2(10d, 4d)),
            (Start: new Coord2(20d, 4d), End: new Coord2(5d, 4d), Expected: true, ClipStart: new Coord2(10d, 4d), ClipEnd: new Coord2(5d, 4d)),
            (Start: new Coord2(5d, 4d), End: new Coord2(5d, 20d), Expected: true, ClipStart: new Coord2(5d, 4d), ClipEnd: new Coord2(5d, 10d)),
            (Start: new Coord2(11d, 9.5d), End: new Coord2(20d, 9d), Expected: false, ClipStart: default(Coord2), ClipEnd: default(Coord2)),
            (Start: new Coord2(-11d, 9.5d), End: new Coord2(-20d, 9d), Expected: false, ClipStart: default(Coord2), ClipEnd: default(Coord2)),
            (Start: new Coord2(9d, 0d), End: new Coord2(20d, 9d), Expected: false, ClipStart: default(Coord2), ClipEnd: default(Coord2))
        };

        foreach (var fixture in cases)
        {
            var intersects = FloCurves.V0_3_1.Line.LineOperations.TryClipToBounds(
                fixture.Start, fixture.End, min, max, out var clipped);
            Assert.Equal(fixture.Expected, intersects);
            if (!fixture.Expected) continue;
            Assert.InRange(clipped.Start.DistanceTo(fixture.ClipStart), 0d, 0.01d);
            Assert.InRange(clipped.End.DistanceTo(fixture.ClipEnd), 0d, 0.01d);
        }
    }

    [Fact]
    public void RectangleClippingMatchesRustFloatBoundsWhenOneEndpointIsNaN()
    {
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryClipToBounds(
            new Coord2(0d, 2d), new Coord2(5d, 2d), new Coord2(double.NaN, 0d), new Coord2(4d, 4d), out var clipped));
        Assert.Equal(new Coord2(4d, 2d), clipped.Start);
        Assert.Equal(new Coord2(4d, 2d), clipped.End);
    }

    [Fact]
    public void SegmentConvertsToCubicWithExpectedControls()
    {
        var curve = new FloCurves.V0_3_1.Line.Line<Coord2>(new(10d, 20d), new(40d, 30d)).ToBezierCurve();
        Assert.Equal(new Coord2(10d, 20d), curve.StartPoint);
        Assert.Equal(new Coord2(40d, 30d), curve.EndPoint);
        Assert.InRange(curve.ControlPoints.Control1.DistanceTo(new Coord2(19.999d, 23.333d)), 0d, 0.00001d);
        Assert.InRange(curve.ControlPoints.Control2.DistanceTo(new Coord2(29.998d, 26.666d)), 0d, 0.00001d);
    }
}




