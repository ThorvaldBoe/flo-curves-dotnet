using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class ExteriorPathOrderV031Tests
{
    [Fact]
    public void ExteriorPathsPreservesThePinnedSingleRectangleStartAndEndpointOrder()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d))
            .Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SetEdgeKindConnected(graph.EdgesForPoint(0).First().EdgeRef, GraphPathEdgeKind.Exterior);

        var exterior = Assert.Single(graph.ExteriorPaths());

        Assert.Equal(new Coord2(1d, 1d), exterior.StartPoint);
        Assert.Equal(new[]
        {
            new Coord2(1d, 5d),
            new Coord2(5d, 5d),
            new Coord2(5d, 1d),
            new Coord2(1d, 1d)
        }, exterior.Segments.Select(segment => segment.EndPoint));
    }

    [Fact]
    public void ExteriorPathsPreservesPinnedOrderForMultipleRectangles()
    {
        var first = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d))
            .Build();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(11d, 1d))
            .LineTo(new Coord2(11d, 5d))
            .LineTo(new Coord2(15d, 5d))
            .LineTo(new Coord2(15d, 1d))
            .LineTo(new Coord2(11d, 1d))
            .Build();
        var graph = GraphPath<Coord2, int>.FromMergedPaths([(first, 0), (second, 0)]);
        graph.SetEdgeKindConnected(graph.EdgesForPoint(0).First().EdgeRef, GraphPathEdgeKind.Exterior);
        graph.SetEdgeKindConnected(graph.EdgesForPoint(4).First().EdgeRef, GraphPathEdgeKind.Exterior);

        var exterior = graph.ExteriorPaths();

        Assert.Equal(2, exterior.Count);
        Assert.Equal(new Coord2(1d, 1d), exterior[0].StartPoint);
        Assert.Equal(new[]
        {
            new Coord2(1d, 5d),
            new Coord2(5d, 5d),
            new Coord2(5d, 1d),
            new Coord2(1d, 1d)
        }, exterior[0].Segments.Select(segment => segment.EndPoint));
        Assert.Equal(new Coord2(11d, 1d), exterior[1].StartPoint);
        Assert.Equal(new[]
        {
            new Coord2(11d, 5d),
            new Coord2(15d, 5d),
            new Coord2(15d, 1d),
            new Coord2(11d, 1d)
        }, exterior[1].Segments.Select(segment => segment.EndPoint));
    }
}
