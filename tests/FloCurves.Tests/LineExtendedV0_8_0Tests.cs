using FloCurves;
using FloCurves.Geometry;
using Line = FloCurves.V0_8_0.Line.Line<FloCurves.Coord2>;
using Ops = FloCurves.V0_8_0.Line.LineOperations;

namespace FloCurves.Tests;

public class LineExtendedV0_8_0Tests
{
    [Fact]
    public void CoefficientQueriesMatchThePinnedSourceFixtures()
    {
        var line = new Line(new(2d, 3d), new(7d, 6d));
        for (var index = 0; index <= 16; index++)
        {
            var point = line.PointAtPos(index / 16d);
            Assert.True(Math.Abs(line.Coefficients().A * point.X + line.Coefficients().B * point.Y + line.Coefficients().C) < 0.001d);
            Assert.True(Math.Abs(line.UnnormalizedCoefficients().A * point.X + line.UnnormalizedCoefficients().B * point.Y + line.UnnormalizedCoefficients().C) < 0.001d);
        }
        Assert.True(Math.Abs(line.Coefficients().XForY(3d) - 2d) < 0.001d);
        Assert.True(Math.Abs(line.Coefficients().XForY(6d) - 7d) < 0.001d);
        Assert.True(Math.Abs(line.Coefficients().YForX(2d) - 3d) < 0.001d);
        Assert.True(Math.Abs(line.Coefficients().YForX(7d) - 6d) < 0.001d);
        for (var index = 0; index <= 16; index++)
        {
            var point = line.PointAtPos(index / 16d);
            Assert.True(Math.Abs(line.Coefficients().XForY(point.Y) - point.X) < 0.001d);
            Assert.True(Math.Abs(line.Coefficients().YForX(point.X) - point.Y) < 0.001d);
        }
        var perpendicular = line.Coefficients().ToPerpendicularLine(new Coord2(-1d, -2d));
        Assert.True(Math.Abs(perpendicular.DistanceTo(new Coord2(2d, 3d))) < 0.001d);
        Assert.True(Math.Abs(perpendicular.DistanceTo(new Coord2(-1d, -2d))) < 0.001d);
    }

    [Fact]
    public void CoefficientResidualsMatchFivePinnedLineOrientations()
    {
        var lines = new[]
        {
            new Line(new(2d, 3d), new(7d, 6d)),
            new Line(new(7d, 6d), new(2d, 3d)),
            new Line(new(2d, 3d), new(7d, 3d)),
            new Line(new(2d, 3d), new(2d, 6d)),
            new Line(new(2d, 3d), new(2d, 6d))
        };

        foreach (var candidate in lines)
        for (var index = 0; index <= 16; index++)
        {
            var point = candidate.PointAtPos(index / 16d);
            var coefficients = candidate.Coefficients();
            Assert.True(Math.Abs(coefficients.A * point.X + coefficients.B * point.Y + coefficients.C) < 0.001d);
        }
    }

    [Fact]
    public void DegenerateLineCoefficientsMatchThePinnedImplementation()
    {
        var point = new Coord2(3d, -2d);
        var line = new Line(point, point);
        var unnormalized = line.UnnormalizedCoefficients();

        Assert.True(unnormalized.IsPoint);
        Assert.Equal(0d, unnormalized.A);
        Assert.Equal(0d, unnormalized.B);
        Assert.Equal(0d, unnormalized.C);

        // Both pinned Rust baselines document (0,0,0), but their implementation
        // divides that tuple by a zero normalization factor.
        var normalized = line.Coefficients();
        Assert.True(double.IsNaN(normalized.A));
        Assert.True(double.IsNaN(normalized.B));
        Assert.True(double.IsNaN(normalized.C));
    }

    [Fact]
    public void WhichSideUsesThePinnedOrientationSignConvention()
    {
        var eastbound = new Line(new(0d, 0d), new(1d, 0d));
        Assert.Equal(-1, eastbound.WhichSide(new Coord2(0d, 1d)));
        Assert.Equal(1, eastbound.WhichSide(new Coord2(0d, -1d)));
        // Rust f64::signum returns +1 for positive zero, so the source's
        // documented zero result is not what this implementation returns.
        Assert.Equal(1, eastbound.WhichSide(new Coord2(5d, 0d)));

        var northbound = new Line(new(0d, 0d), new(0d, 1d));
        Assert.Equal(1, northbound.WhichSide(new Coord2(1d, 0d)));
        Assert.Equal(-1, northbound.WhichSide(new Coord2(-1d, 0d)));
    }

    [Fact]
    public void NearestPointAndParameterExtendBeyondSegmentEndpoints()
    {
        // Covers nearest_x_axis_aligned_1/_2 and nearest_y_axis_aligned_1/_2.
        var horizontalAtOrigin = new Line(new(0d, 0d), new(1d, 0d));
        Assert.True(horizontalAtOrigin.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(100d, 0d)) < 0.01d);
        var horizontal = new Line(new(0d, 30d), new(1d, 30d));
        Assert.True(horizontal.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(100d, 30d)) < 0.01d);
        Assert.Equal(100d, horizontal.NearestPos(new Coord2(100d, 20d)), 8);
        var verticalAtOrigin = new Line(new(0d, 0d), new(0d, 1d));
        Assert.True(verticalAtOrigin.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(0d, 20d)) < 0.01d);
        var vertical = new Line(new(30d, 0d), new(30d, 1d));
        Assert.True(vertical.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(30d, 20d)) < 0.01d);

        // Covers nearest_on_line, nearest_origin and nearest_origin_t.
        var diagonal = new Line(new(4d, 5d), new(7d, 9d));
        Assert.True(diagonal.NearestPoint(diagonal.StartPoint).DistanceTo(diagonal.StartPoint) < 0.01d);
        var perpendicularThroughOrigin = new Line(new(4d, 5d), new(0d, 8d));
        var fromOrigin = perpendicularThroughOrigin.PointAtPos(2d);
        Assert.True(diagonal.NearestPoint(fromOrigin).DistanceTo(diagonal.StartPoint) < 0.01d);
        Assert.True(Math.Abs(diagonal.NearestPos(fromOrigin)) < 0.01d);

        var atThirtyPercent = diagonal.PointAtPos(0.3d);
        var perpendicular = new Line(atThirtyPercent, new(atThirtyPercent.X - 4d, atThirtyPercent.Y + 3d));
        var sourcePoint = perpendicular.PointAtPos(2d);
        Assert.True(diagonal.NearestPoint(sourcePoint).DistanceTo(atThirtyPercent) < 0.01d);
        Assert.True(Math.Abs(diagonal.NearestPos(sourcePoint) - 0.3d) < 0.01d);
    }

    [Fact]
    public void NearestPointMatchesThePinnedDenseParameterScan()
    {
        // Port of line/nearest.rs::nearest_1 and its -2.0..=3.0 scan at 0.01 increments.
        var line = new Line(new(0d, 0d), new(10d, 7d));
        var point = new Coord2(1d, 5d);
        var closest = line.NearestPoint(point);
        var scanT = 0d;
        var minimumDistance = double.MaxValue;

        for (var step = -200; step <= 300; step++)
        {
            var t = step / 100d;
            var distance = line.PointAtPos(t).DistanceTo(point);
            if (distance < minimumDistance)
            {
                minimumDistance = distance;
                scanT = t;
            }
        }

        Assert.InRange(closest.DistanceTo(line.PointAtPos(scanT)), 0d, 0.1d);
    }

    [Fact]
    public void LineAndRayIntersectionsMatchPinnedFixtures()
    {
        Assert.True(Ops.TryLineRayIntersection<Coord2>(new(10d, 20d), new(50d, 60d), new(10d, 45d), new(14d, 44d), out var hit));
        Assert.InRange(hit.DistanceTo(new Coord2(30d, 40d)), 0d, 0.01d);
        Assert.True(Ops.TryRayIntersection<Coord2>(new(10d, 20d), new(50d, 60d), new(10d, 45d), new(14d, 44d), out var rayCrossing));
        Assert.InRange(rayCrossing.DistanceTo(new Coord2(30d, 40d)), 0d, 0.01d);
        Assert.False(Ops.TryLineIntersection<Coord2>(new(12d, 13d), new(24d, 30d), new(1d, 1d), new(0d, -1d), out _));
    }

    [Fact]
    public void LineRayIntersectionKeepsThePinnedFiniteLineOnlyParameterCheck()
    {
        // The ray points upward from (0,1), so (0,0) lies behind its origin.
        // Rust 0.8.0 checks only the finite line parameter and still returns that hit.
        Assert.True(Ops.TryLineRayIntersection<Coord2>(
            new(-1d, 0d), new(1d, 0d), new(0d, 1d), new(0d, 2d), out var hit));
        Assert.Equal(new Coord2(0d, 0d), hit);
    }

    [Fact]
    public void RayIntersectionUsesThePinnedNearParallelDivisorThreshold()
    {
        Assert.False(Ops.TryRayIntersection<Coord2>(
            new(0d, 0d), new(1d, 0d), new(0d, 1e-12d), new(1d, 0d), out _));

        Assert.True(Ops.TryRayIntersection<Coord2>(
            new(0d, 0d), new(1d, 0d), new(0d, 3e-12d), new(1d, 0d), out var intersection));
        Assert.Equal(1d, intersection.X);
        Assert.Equal(0d, intersection.Y);
    }

    [Fact]
    public void ClippingSupportsReversedSegmentsAndBoundsAndRejectsOutsideSegments()
    {
        var boundsMin = new Coord2(1d, 1d); var boundsMax = new Coord2(10d, 10d);
        Assert.True(Ops.TryClipToBounds(new(20d, 4d), new(5d, 4d), boundsMin, boundsMax, out var reverse));
        Assert.InRange(reverse.Start.DistanceTo(new Coord2(10d, 4d)), 0d, 0.01d);
        Assert.InRange(reverse.End.DistanceTo(new Coord2(5d, 4d)), 0d, 0.01d);
        Assert.True(Ops.TryClipToBounds(new(-10d, 4d), new(20d, 4d), boundsMax, boundsMin, out var reversedBounds));
        Assert.InRange(reversedBounds.Start.DistanceTo(new Coord2(1d, 4d)), 0d, 0.01d);
        Assert.InRange(reversedBounds.End.DistanceTo(new Coord2(10d, 4d)), 0d, 0.01d);
        Assert.False(Ops.TryClipToBounds(new(11d, 9.5d), new(20d, 9d), boundsMin, boundsMax, out _));
        Assert.False(Ops.TryClipToBounds(new(9d, 0d), new(20d, 9d), boundsMin, boundsMax, out _));

        Assert.True(Ops.TryClipToBounds(new(5d, 3d), new(7d, 9d), boundsMin, boundsMax, out var inside));
        Assert.True(inside.Start.DistanceTo(new Coord2(5d, 3d)) < 0.01d);
        Assert.True(inside.End.DistanceTo(new Coord2(7d, 9d)) < 0.01d);
        Assert.True(Ops.TryClipToBounds(new(5d, 4d), new(20d, 4d), boundsMin, boundsMax, out var horizontal));
        Assert.True(horizontal.Start.DistanceTo(new Coord2(5d, 4d)) < 0.01d);
        Assert.True(horizontal.End.DistanceTo(new Coord2(10d, 4d)) < 0.01d);
        Assert.True(Ops.TryClipToBounds(new(5d, 4d), new(5d, 20d), boundsMin, boundsMax, out var vertical));
        Assert.True(vertical.Start.DistanceTo(new Coord2(5d, 4d)) < 0.01d);
        Assert.True(vertical.End.DistanceTo(new Coord2(5d, 10d)) < 0.01d);
        Assert.False(Ops.TryClipToBounds(new(-11d, 9.5d), new(-20d, 9d), boundsMin, boundsMax, out _));
    }
}

