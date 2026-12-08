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

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RayHittingBothEndpointsOfLineKeepsTwoHitsLikePinnedRustCase(int sourceCase)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d));
        builder = sourceCase switch
        {
            1 => builder.LineTo(new(2d, 3d)).LineTo(new(2d, 2d)),
            2 => builder.LineTo(new(2d, 3d)).LineTo(new(2.001d, 2d)),
            3 => builder.LineTo(new(2d, 3d)).LineTo(new(2.000999d, 2d)),
            4 => builder.LineTo(new(1.999d, 3d)).LineTo(new(2d, 2d)),
            _ => throw new ArgumentOutOfRangeException(nameof(sourceCase))
        };
        var path = builder.LineTo(new(1d, 2d)).Build();
        var hits = GraphPath<Coord2, int>.FromPath(path, 0)
            .RayCollisions(new(2d, 0d), new(2d, 1d));

        Assert.Equal(2, hits.Count);
        Assert.Equal(0, hits.Count % 2);
    }

    private static int HitCount(BezierPath<Coord2> path)
        => GraphPath<Coord2, int>.FromPath(path, 0)
            .RayCollisions(new(2d, 0d), new(2d, 1d)).Count;
}
