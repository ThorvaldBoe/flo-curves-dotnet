using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayEndpointV080Tests
{
    private static BezierPath<Coord2> LineEndpointFixture(int variation)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d));
        if (variation == 3) builder.LineTo(new(1.999d, 3d));
        else builder.LineTo(new(2d, 3d));

        var nearVertex = variation switch
        {
            1 => new Coord2(2.001d, 2d),
            2 => new Coord2(2.000999d, 2d),
            _ => new Coord2(2d, 2d)
        };
        return builder.LineTo(nearVertex).LineTo(new(1d, 2d)).Build();
    }

    private static int HitCount(BezierPath<Coord2> path)
    {
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        return graph.RayCollisions(new(2d, 0d), new(2d, 1d)).Count;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RayAtLineStartAndEndVerticesKeepsTwoHits(int variation)
    {
        var hits = HitCount(LineEndpointFixture(variation));
        Assert.Equal(2, hits);
        Assert.Equal(0, hits % 2);
    }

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
}
