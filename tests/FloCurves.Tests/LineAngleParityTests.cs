using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class LineAngleParityTests
{
    [Fact]
    public void ClockwiseAngleBetweenLinesMatchesUpstreamConvention()
    {
        var east = new FloCurves.V0_3_1.Line.Line<Coord2>(new(0d, 0d), new(1d, 0d));
        var north = new FloCurves.V0_3_1.Line.Line<Coord2>(new(0d, 0d), new(0d, 1d));
        Assert.Equal(0d, east.Angle(), 10);
        Assert.Equal(Math.PI / 2d, north.Angle(), 10);
        Assert.Equal(3d * Math.PI / 2d, east.AngleTo(north), 10);

        var southeast = new FloCurves.V0_8_0.Line.Line<Coord2>(new(0d, 0d), new(1d, -1d));
        Assert.Equal(7d * Math.PI / 4d, southeast.Angle(), 10);
    }

    [Fact]
    public void RayHelpersUseUpstreamFiniteAndInfiniteConventions()
    {
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryLineRayIntersection(
            new Coord2(0d, 0d), new Coord2(2d, 0d), new Coord2(1d, 1d), new Coord2(1d, 0d), out var hit));
        Assert.Equal(new Coord2(1d, 0d), hit);
        Assert.True(FloCurves.V0_3_1.Line.LineOperations.TryRayIntersection(
            new Coord2(0d, 0d), new Coord2(1d, 0d), new Coord2(2d, 1d), new Coord2(2d, 2d), out var crossing));
        Assert.Equal(new Coord2(2d, 0d), crossing);
        Assert.False(FloCurves.V0_8_0.Line.LineOperations.TryRayIntersection(
            new Coord2(0d, 0d), new Coord2(1d, 0d), new Coord2(0d, 1d), new Coord2(1d, 1d), out _));
    }
}
