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
    }

    [Fact]
    public void FiniteLineIntersectionsMatchPinnedFixtures()
    {
        Assert.True(Ops.TryLineIntersection<Coord2>(new(10d, 20d), new(50d, 60d), new(10d, 45d), new(50d, 35d), out var hit));
        Assert.InRange(hit.DistanceTo(new Coord2(30d, 40d)), 0d, 0.01d);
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

