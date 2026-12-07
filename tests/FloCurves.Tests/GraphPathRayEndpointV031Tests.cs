using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayEndpointV031Tests
{
    [Fact]
    public void RayAtEndpointOfOutwardBowingCurveKeepsTwoHits()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d)).LineTo(new(2d, 3d))
            .CurveTo((new(1d, 3d), new(1d, 2d)), new(2d, 2d))
            .LineTo(new(1d, 2d)).Build();

        Assert.Equal(2, HitCount(path));
    }

    [Fact]
    public void RayAtEndpointOfInwardBowingCurveKeepsTwoHits()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d)).LineTo(new(2d, 3d))
            .CurveTo((new(3d, 3d), new(3d, 2d)), new(2d, 2d))
            .LineTo(new(1d, 2d)).Build();

        Assert.Equal(2, HitCount(path));
    }

    private static int HitCount(BezierPath<Coord2> path)
        => GraphPath<Coord2, int>.FromPath(path, 0)
            .RayCollisions(new(2d, 0d), new(2d, 1d)).Count;
}
