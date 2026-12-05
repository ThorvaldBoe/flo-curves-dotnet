using FloCurves;
using FloCurves.Geometry;
using Line = FloCurves.V0_3_1.Line.Line<FloCurves.Coord2>;
using Ops = FloCurves.V0_3_1.Line.LineOperations;

namespace FloCurves.Tests;

public class LineExtendedV0_3_1Tests
{
    [Fact]
    public void CoefficientQueriesMatchThePinnedSourceFixtures()
    {
        var line = new Line(new(2d, 3d), new(7d, 6d));
        for (var index = 0; index <= 16; index++)
        {
            var point = line.PointAtPos(index / 16d);
            Assert.InRange(Math.Abs(line.Coefficients().A * point.X + line.Coefficients().B * point.Y + line.Coefficients().C), 0d, 0.001d);
            Assert.InRange(Math.Abs(line.UnnormalizedCoefficients().A * point.X + line.UnnormalizedCoefficients().B * point.Y + line.UnnormalizedCoefficients().C), 0d, 0.001d);
        }
        Assert.InRange(Math.Abs(line.Coefficients().XForY(3d) - 2d), 0d, 0.001d);
        Assert.InRange(Math.Abs(line.Coefficients().XForY(6d) - 7d), 0d, 0.001d);
        Assert.InRange(Math.Abs(line.Coefficients().YForX(2d) - 3d), 0d, 0.001d);
        Assert.InRange(Math.Abs(line.Coefficients().YForX(7d) - 6d), 0d, 0.001d);
        var perpendicular = line.Coefficients().ToPerpendicularLine(new Coord2(-1d, -2d));
        Assert.InRange(Math.Abs(perpendicular.DistanceTo(new Coord2(2d, 3d))), 0d, 0.001d);
        Assert.InRange(Math.Abs(perpendicular.DistanceTo(new Coord2(-1d, -2d))), 0d, 0.001d);
    }

    [Fact]
    public void NearestPointAndParameterExtendBeyondSegmentEndpoints()
    {
        var horizontal = new Line(new(0d, 30d), new(1d, 30d));
        Assert.InRange(horizontal.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(100d, 30d)), 0d, 0.01d);
        Assert.Equal(100d, horizontal.NearestPos(new Coord2(100d, 20d)), 8);
        var vertical = new Line(new(30d, 0d), new(30d, 1d));
        Assert.InRange(vertical.NearestPoint(new Coord2(100d, 20d)).DistanceTo(new Coord2(30d, 20d)), 0d, 0.01d);

        var diagonal = new Line(new(4d, 5d), new(7d, 9d));
        var atThirtyPercent = diagonal.PointAtPos(0.3d);
        var perpendicular = new Line(atThirtyPercent, new(atThirtyPercent.X - 4d, atThirtyPercent.Y + 3d));
        var sourcePoint = perpendicular.PointAtPos(2d);
        Assert.InRange(diagonal.NearestPoint(sourcePoint).DistanceTo(atThirtyPercent), 0d, 0.01d);
        Assert.InRange(Math.Abs(diagonal.NearestPos(sourcePoint) - 0.3d), 0d, 0.01d);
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
    }
}

