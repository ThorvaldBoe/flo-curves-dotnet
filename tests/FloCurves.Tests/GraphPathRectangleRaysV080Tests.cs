using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRectangleRaysV080Tests
{
    [Fact]
    public void OverlappingRectangleRayKeepsAnEvenHitCountAfterSelfCollision()
    {
        var graph = GraphPath<Coord2, int>.FromPath(OverlappingRectangle(), 1);
        graph.SelfCollide(0.01d);

        var hits = graph.RayCollisions(new Coord2(3d, 0d), new Coord2(3d, 5d));

        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void EveryLoopedRectangleEdgeNormalKeepsAnEvenHitCountAfterSelfCollision()
    {
        var graph = GraphPath<Coord2, int>.FromPath(LoopedRectangle(), 1);
        graph.SelfCollide(0.01d);

        var hitCounts = graph.AllEdges().Select(edge =>
        {
            var curve = edge.ToCurve();
            var target = curve.PointAtPos(0.5d);
            var normal = curve.NormalAtPos(0.5d);
            return graph.RayCollisions(target, target + normal).Count;
        }).ToArray();

        Assert.NotEmpty(hitCounts);
        Assert.All(hitCounts, count => Assert.Equal(0, count % 2));
    }

    private static BezierPath<Coord2> OverlappingRectangle()
        => BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(5d, 3d))
            .LineTo(new Coord2(7d, 5d))
            .LineTo(new Coord2(5d, 7d))
            .LineTo(new Coord2(3d, 5d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d))
            .Build();

    private static BezierPath<Coord2> LoopedRectangle()
        => BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(3d, 1d))
            .LineTo(new Coord2(3d, 5d))
            .LineTo(new Coord2(2d, 5d))
            .LineTo(new Coord2(2d, 1d))
            .LineTo(new Coord2(3d, 1d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(2d, 5d))
            .LineTo(new Coord2(2d, 1d))
            .LineTo(new Coord2(3d, 1d))
            .LineTo(new Coord2(3d, 5d))
            .LineTo(new Coord2(2d, 5d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d))
            .Build();
}