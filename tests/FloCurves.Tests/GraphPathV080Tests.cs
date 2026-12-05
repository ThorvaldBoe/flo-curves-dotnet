using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathV080Tests
{
    private static BezierPath<Coord2> Square() => BezierPathBuilder<Coord2>.Start(new(0d, 0d))
        .LineTo(new(0d, 2d)).LineTo(new(2d, 2d)).LineTo(new(2d, 0d)).LineTo(new(0d, 0d)).Build();

    [Fact]
    public void FromPathBuildsClockwiseClosedGraphAndPreservesLabels()
    {
        var graph = GraphPath<Coord2, string>.FromPath(Square(), "outline");

        Assert.Equal(4, graph.NumPoints);
        Assert.Equal(4, graph.AllEdgeRefs().Count);
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition(0));
        Assert.All(graph.AllEdges(), edge => Assert.Equal("outline", edge.Label));
        Assert.Equal(new Coord2(0d, 0d), graph.GetEdge(graph.AllEdgeRefs()[^1]).EndPoint);
    }

    [Fact]
    public void CounterClockwiseInputIsReversedAndReverseTraversalCanContinue()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 0d)).LineTo(new(2d, 2d)).LineTo(new(0d, 2d)).LineTo(new(0d, 0d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 7);

        Assert.Equal(new Coord2(0d, 0d), graph.GetEdge(graph.AllEdgeRefs()[0]).StartPoint);
        var firstReverse = graph.ReverseEdgesForPoint(0).Single();
        Assert.True(firstReverse.IsReversed);
        Assert.Equal(new Coord2(0d, 0d), firstReverse.StartPoint);
        Assert.Equal(new Coord2(2d, 0d), firstReverse.EndPoint);
        Assert.Equal(new Coord2(2d, 0d), graph.GetEdge(graph.FollowingEdgeRef(firstReverse.EdgeRef)).StartPoint);
    }

    [Fact]
    public void EmptyPathProducesAnEmptyGraph()
    {
        var graph = GraphPath<Coord2, int>.FromPath(BezierPath<Coord2>.FromPoints(new(1d, 1d), Array.Empty<PathSegment<Coord2>>()), 1);
        Assert.Equal(0, graph.NumPoints);
        Assert.Empty(graph.AllEdges());
    }

    [Fact]
    public void MergeAppendsIndependentPointAndEdgeSetsWithoutChangingInputs()
    {
        var first = GraphPath<Coord2, string>.FromPath(Square(), "first");
        var secondPath = BezierPathBuilder<Coord2>.Start(new(10d, 10d))
            .LineTo(new(10d, 12d)).LineTo(new(12d, 12d)).LineTo(new(12d, 10d)).LineTo(new(10d, 10d)).Build();
        var second = GraphPath<Coord2, string>.FromPath(secondPath, "second");

        var merged = first.Merge(second);

        Assert.Equal(8, merged.NumPoints);
        Assert.Equal(8, merged.AllEdgeRefs().Count);
        Assert.Equal(4, first.NumPoints);
        Assert.Equal(4, second.NumPoints);
        Assert.Equal("first", merged.GetEdge(new GraphEdgeRef(0, 0)).Label);
        Assert.Equal("second", merged.GetEdge(new GraphEdgeRef(4, 0)).Label);
        Assert.Equal(new Coord2(10d, 10d), merged.GetEdge(new GraphEdgeRef(4, 0)).StartPoint);
        Assert.Equal(new Coord2(10d, 10d), merged.GetEdge(new GraphEdgeRef(7, 0)).EndPoint);
    }

    [Fact]
    public void FromMergedPathsAppendsEachInputInOrder()
    {
        IBezierPath<Coord2> first = Square();
        IBezierPath<Coord2> second = BezierPathBuilder<Coord2>.Start(new(10d, 10d))
            .LineTo(new(10d, 12d)).LineTo(new(12d, 12d)).LineTo(new(12d, 10d)).LineTo(new(10d, 10d)).Build();

        var merged = GraphPath<Coord2, int>.FromMergedPaths(new[] { (first, 1), (second, 2) });

        Assert.Equal(8, merged.NumPoints);
        Assert.Equal(new[] { 1, 1, 1, 1, 2, 2, 2, 2 }, merged.AllEdges().Select(edge => edge.Label));
    }
}
