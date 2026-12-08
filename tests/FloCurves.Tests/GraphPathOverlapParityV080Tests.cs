using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathOverlapParityV080Tests
{
    [Fact]
    public void CollinearControlPointsUseThePinnedSignedSmallDistancePredicate()
    {
        var start = new Coord2(0d, 0d);
        var end = new Coord2(1d, 0d);

        var positiveOffset = GraphPathRayCollisions.CurvesOverlap(
            start, (new(0.25d, 0.005d), new(0.75d, 0.005d)), end,
            start, (new(0.25d, 0.007d), new(0.75d, 0.007d)), end);
        var negativeOffset = GraphPathRayCollisions.CurvesOverlap(
            start, (new(0.25d, -0.02d), new(0.75d, -0.02d)), end,
            start, (new(0.25d, 2d), new(0.75d, -0.02d)), end);

        Assert.False(positiveOffset);
        Assert.True(negativeOffset);
    }
}