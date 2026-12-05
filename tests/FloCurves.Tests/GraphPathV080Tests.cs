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

    [Fact]
    public void CollideSplitsCrossingEdgesAndSharesEachIntersectionPoint()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(9d, 4d)).LineTo(new(9d, 9d)).LineTo(new(4d, 9d)).LineTo(new(4d, 4d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(firstPath, 1);
        var second = GraphPath<Coord2, int>.FromPath(secondPath, 2);

        var result = first.CollideOrMerge(second, 0.1d);

        Assert.True(result.HadCollisions);
        Assert.Equal(10, result.Graph.NumPoints);
        Assert.Equal(12, result.Graph.AllEdgeRefs().Count);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 1 && edge.EndPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 2 && edge.EndPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 1 && edge.EndPoint.DistanceTo(new Coord2(4d, 5d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 2 && edge.EndPoint.DistanceTo(new Coord2(4d, 5d)) < 0.1d);
        foreach (var point in new[] { new Coord2(5d, 4d), new Coord2(4d, 5d) })
        {
            var pointIndex = Enumerable.Range(0, result.Graph.NumPoints)
                .Single(index => result.Graph.PointPosition(index).DistanceTo(point) < 0.1d);
            Assert.Equal(new[] { 1, 2 }, result.Graph.EdgesForPoint(pointIndex).Select(edge => edge.Label).Order());
        }
        foreach (var edgeRef in result.Graph.AllEdgeRefs())
        {
            var edge = result.Graph.GetEdge(edgeRef);
            var following = result.Graph.GetEdge(result.Graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }
    }

    [Fact]
    public void CollideOrMergeReportsDisjointPathsWithoutInventingIntersections()
    {
        var distantPath = BezierPathBuilder<Coord2>.Start(new(20d, 20d))
            .LineTo(new(22d, 20d)).LineTo(new(22d, 22d)).LineTo(new(20d, 22d)).LineTo(new(20d, 20d)).Build();
        var result = GraphPath<Coord2, int>.FromPath(Square(), 1)
            .CollideOrMerge(GraphPath<Coord2, int>.FromPath(distantPath, 2), 0.01d);

        Assert.False(result.HadCollisions);
        Assert.Equal(8, result.Graph.NumPoints);
        Assert.Equal(8, result.Graph.AllEdgeRefs().Count);
    }
}
