using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using System.Reflection;

namespace FloCurves.Tests;

public class GraphPathV080Tests
{
    [Fact]
    public void GraphPathImplementsGeoForItsCoordinateType()
    {
        var graph = new GraphPath<Coord2, int>();
        IGeo<Coord2> geo = graph;

        Assert.Same(graph, geo);
    }

    [Fact]
    public void PublicGraphPathIndicesAndCollisionCountsMatchNativeRustWidths()
    {
        var graphType = typeof(GraphPath<Coord2, int>);
        var edgeType = typeof(GraphEdge<Coord2, int>);

        Assert.Equal(typeof(nuint), graphType.GetProperty(nameof(GraphPath<Coord2, int>.NumPoints))!.PropertyType);
        Assert.NotNull(graphType.GetMethod(nameof(GraphPath<Coord2, int>.PointPosition), [typeof(nuint)]));
        Assert.NotNull(graphType.GetMethod(nameof(GraphPath<Coord2, int>.EdgeRefsForPoint), [typeof(nuint)]));
        Assert.NotNull(graphType.GetMethod(nameof(GraphPath<Coord2, int>.EdgesForPoint), [typeof(nuint)]));
        Assert.NotNull(graphType.GetMethod(nameof(GraphPath<Coord2, int>.ReverseEdgesForPoint), [typeof(nuint)]));
        Assert.Null(graphType.GetMethod(nameof(GraphPath<Coord2, int>.PointPosition), [typeof(int)]));
        Assert.Null(graphType.GetMethod(nameof(GraphPath<Coord2, int>.EdgeRefsForPoint), [typeof(int)]));
        Assert.Null(graphType.GetMethod(nameof(GraphPath<Coord2, int>.EdgesForPoint), [typeof(int)]));
        Assert.Null(graphType.GetMethod(nameof(GraphPath<Coord2, int>.ReverseEdgesForPoint), [typeof(int)]));
        Assert.Equal(typeof(nuint), edgeType.GetProperty(nameof(GraphEdge<Coord2, int>.StartPointIndex))!.PropertyType);
        Assert.Equal(typeof(nuint), edgeType.GetProperty(nameof(GraphEdge<Coord2, int>.EndPointIndex))!.PropertyType);
        Assert.Equal(typeof(long?), typeof(GraphPathRayCasting).GetMethod(nameof(GraphPathRayCasting.EdgeCollisionCount))!.ReturnType);
    }

    private static BezierPath<Coord2> Square() => BezierPathBuilder<Coord2>.Start(new(0d, 0d))
        .LineTo(new(0d, 2d)).LineTo(new(2d, 2d)).LineTo(new(2d, 0d)).LineTo(new(0d, 0d)).Build();

    [Fact]
    public void FromPathBuildsClockwiseClosedGraphAndPreservesLabels()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);

        Assert.Equal((nuint)4, graph.NumPoints);
        Assert.Equal(4, graph.AllEdgeRefs().Count);
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition((nuint)0));
        Assert.All(graph.AllEdges(), edge => Assert.Equal(1, edge.Label));
        Assert.Equal(new Coord2(0d, 0d), graph.GetEdge(graph.AllEdgeRefs()[^1]).EndPoint);
    }

    [Fact]
    public void FromPathPreservesCubicForwardAndReverseEdgeControls()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(10d, 11d))
            .CurveTo((new(15d, 16d), new(17d, 18d)), new(19d, 20d))
            .CurveTo((new(21d, 22d), new(23d, 24d)), new(25d, 26d))
            .Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 4);

        Assert.Equal((nuint)3, graph.NumPoints);
        Assert.Equal(3, graph.AllEdgeRefs().Count);

        static void AssertEdge(
            GraphEdge<Coord2, int> edge,
            Coord2 start,
            Coord2 end,
            Coord2 control1,
            Coord2 control2)
        {
            Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind);
            Assert.Equal(4, edge.Label);
            Assert.Equal(start, edge.StartPoint);
            Assert.Equal(end, edge.EndPoint);
            Assert.InRange(edge.ControlPoints.Control1.DistanceTo(control1), 0d, 1e-12d);
            Assert.InRange(edge.ControlPoints.Control2.DistanceTo(control2), 0d, 1e-12d);
        }

        AssertEdge(graph.EdgesForPoint((nuint)0).Single(),
            new(10d, 11d), new(19d, 20d), new(15d, 16d), new(17d, 18d));
        AssertEdge(graph.EdgesForPoint((nuint)1).Single(),
            new(19d, 20d), new(25d, 26d), new(21d, 22d), new(23d, 24d));
        var closingEdge = graph.EdgesForPoint((nuint)2).Single();
        Assert.Equal(GraphPathEdgeKind.Uncategorised, closingEdge.Kind);
        Assert.Equal(4, closingEdge.Label);
        Assert.Equal(new Coord2(25d, 26d), closingEdge.StartPoint);
        Assert.Equal(new Coord2(10d, 11d), closingEdge.EndPoint);

        AssertEdge(graph.ReverseEdgesForPoint((nuint)0).Single(),
            new(10d, 11d), new(25d, 26d), new(19.9d, 20.9d), new(14.95d, 15.95d));
        AssertEdge(graph.ReverseEdgesForPoint((nuint)1).Single(),
            new(19d, 20d), new(10d, 11d), new(17d, 18d), new(15d, 16d));
        AssertEdge(graph.ReverseEdgesForPoint((nuint)2).Single(),
            new(25d, 26d), new(19d, 20d), new(23d, 24d), new(21d, 22d));
    }

    [Fact]
    public void CounterClockwiseInputIsReversedAndReverseTraversalCanContinue()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(2d, 0d)).LineTo(new(2d, 2d)).LineTo(new(0d, 2d)).LineTo(new(0d, 0d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 7);

        Assert.Equal(new Coord2(0d, 0d), graph.GetEdge(graph.AllEdgeRefs()[0]).StartPoint);
        var firstReverse = graph.ReverseEdgesForPoint((nuint)0).Single();
        Assert.True(firstReverse.IsReversed);
        Assert.Equal(new Coord2(0d, 0d), firstReverse.StartPoint);
        Assert.Equal(new Coord2(2d, 0d), firstReverse.EndPoint);

        var actual = new[]
        {
            (Name: "forward", Edge: graph.GetEdge(graph.AllEdgeRefs().First())),
            (Name: "reverse", Edge: firstReverse),
            (Name: "reverse_following", Edge: graph.GetEdge(graph.FollowingEdgeRef(firstReverse.EdgeRef)))
        };
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graph-following-edge-0.8.0.csv"));
        Assert.Equal(actual.Length, fixture.Length);
        for (var index = 0; index < actual.Length; index++)
        {
            var fields = fixture[index].Split(',');
            var (name, edge) = actual[index];
            Assert.Equal("edge", fields[0]);
            Assert.Equal(name, fields[1]);
            Assert.Equal(bool.Parse(fields[2]), edge.IsReversed);
            Assert.Equal((nuint)int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture), edge.StartPointIndex);
            Assert.Equal((nuint)int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture), edge.EndPointIndex);
            Assert.Equal(int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture), edge.Label);
            var values = new[] { edge.StartPoint.X, edge.StartPoint.Y, edge.EndPoint.X, edge.EndPoint.Y };
            for (var coordinate = 0; coordinate < values.Length; coordinate++)
            {
                var expected = double.Parse(fields[coordinate + 6], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(values[coordinate] - expected), 0d, 1e-12d);
            }
        }
    }

    [Fact]
    public void EmptyPathProducesAnEmptyGraph()
    {
        var graph = GraphPath<Coord2, int>.FromPath(BezierPath<Coord2>.FromPoints(new(1d, 1d), Array.Empty<PathSegment<Coord2>>()), 1);
        Assert.Equal((nuint)0, graph.NumPoints);
        Assert.Empty(graph.AllEdges());
    }

    [Fact]
    public void MergeAppendsIndependentPointAndEdgeSetsWithoutChangingInputs()
    {
        var first = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var secondPath = BezierPathBuilder<Coord2>.Start(new(10d, 10d))
            .LineTo(new(10d, 12d)).LineTo(new(12d, 12d)).LineTo(new(12d, 10d)).LineTo(new(10d, 10d)).Build();
        var second = GraphPath<Coord2, int>.FromPath(secondPath, 2);

        var merged = first.Merge(second);

        Assert.Equal((nuint)8, merged.NumPoints);
        Assert.Equal(8, merged.AllEdgeRefs().Count);
        Assert.Equal((nuint)4, first.NumPoints);
        Assert.Equal((nuint)4, second.NumPoints);
        Assert.Equal(1, merged.GetEdge(new GraphEdgeRef(0, 0)).Label);
        Assert.Equal(2, merged.GetEdge(new GraphEdgeRef(4, 0)).Label);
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

        Assert.Equal((nuint)8, merged.NumPoints);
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
        Assert.Equal((nuint)10, result.Graph.NumPoints);
        Assert.Equal(12, result.Graph.AllEdgeRefs().Count);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 1 && edge.EndPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 2 && edge.EndPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 1 && edge.EndPoint.DistanceTo(new Coord2(4d, 5d)) < 0.1d);
        Assert.Contains(result.Graph.AllEdges(), edge => edge.Label == 2 && edge.EndPoint.DistanceTo(new Coord2(4d, 5d)) < 0.1d);
        foreach (var point in new[] { new Coord2(5d, 4d), new Coord2(4d, 5d) })
        {
            var pointIndex = Enumerable.Range(0, checked((int)result.Graph.NumPoints))
                .Single(index => result.Graph.PointPosition((nuint)index).DistanceTo(point) < 0.1d);
            Assert.Equal(new[] { 1, 2 }, result.Graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Label).Order());
        }
        foreach (var edgeRef in result.Graph.AllEdgeRefs())
        {
            var edge = result.Graph.GetEdge(edgeRef);
            var following = result.Graph.GetEdge(result.Graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }

        var resultClone = result.Clone();
        Assert.NotSame(result, resultClone);
        Assert.NotSame(result.Graph, resultClone.Graph);
        Assert.Equal(result.HadCollisions, resultClone.HadCollisions);
        var clonedEdgeRef = resultClone.Graph.AllEdgeRefs().First();
        var originalLabel = result.Graph.EdgeLabel(clonedEdgeRef);
        resultClone.Graph.SetEdgeLabel(clonedEdgeRef, 99);
        Assert.Equal(originalLabel, result.Graph.EdgeLabel(clonedEdgeRef));
        Assert.Equal(99, resultClone.Graph.EdgeLabel(clonedEdgeRef));
    }

    [Fact]
    public void CollidingPinnedOverlappingRectanglesProducesTwelveEdges()
    {
        // Port of arithmetic_add.rs::rectangle_add_graph_path.
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(3d, 3d))
            .LineTo(new(7d, 3d)).LineTo(new(7d, 7d)).LineTo(new(3d, 7d)).LineTo(new(3d, 3d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(firstPath, 1);
        var second = GraphPath<Coord2, int>.FromPath(secondPath, 2);

        var collided = first.Collide(second, 0.01d);

        Assert.Equal((nuint)10, collided.NumPoints);
        Assert.Equal(12, collided.AllEdges().Count());
        AssertGraphMatchesPinnedOracle(collided,
            "graph-rectangle-add-graph-path-0.8.0-windows.csv",
            "graph-rectangle-add-graph-path-0.8.0-linux.csv");
    }

    [Fact]
    public void CollideTwoRectanglesMatchesPinnedRustGraphOracle()
    {
        // Port of graph_path_tests.rs::collide_two_rectangles.
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(9d, 4d)).LineTo(new(9d, 9d)).LineTo(new(4d, 9d)).LineTo(new(4d, 4d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)10, graph.NumPoints);
        Assert.Equal(12, graph.AllEdgeRefs().Count);
        var degrees = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Select(index => graph.EdgesForPoint((nuint)index).Count()).ToArray();
        Assert.All(degrees, degree => Assert.InRange(degree, 1, 2));
        Assert.Equal(2, degrees.Count(degree => degree == 2));
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        foreach (var intersection in new[] { new Coord2(4d, 5d), new Coord2(5d, 4d) })
        {
            var pointIndex = Enumerable.Range(0, checked((int)graph.NumPoints))
                .Single(index => graph.PointPosition((nuint)index).DistanceTo(intersection) < 0.1d);
            Assert.Equal(new[] { 1, 2 }, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Label).Order());
        }
        AssertGraphMatchesPinnedOracle(graph,
            "graph-collide-two-rectangles-0.8.0-windows.csv",
            "graph-collide-two-rectangles-0.8.0-linux.csv");
    }

    [Fact]
    public void CollidingCirclesPreservesOriginalSlotsAndLinksBothIntersectionPoints()
    {
        var first = GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 4d), 1);
        var second = GraphPath<Coord2, int>.FromPath(Circle(12.9d, 5d, 4d), 2);
        var graph = first.Collide(second, 0.01d);

        Assert.Equal((nuint)10, graph.NumPoints);
        for (var pointIndex = 0; pointIndex < 4; pointIndex++)
            Assert.Single(graph.EdgesForPoint((nuint)pointIndex));

        var intersectionPoint = graph.EdgesForPoint((nuint)0).Single().EndPointIndex;
        Assert.True(intersectionPoint > 3);
        var intersectionEdges = graph.EdgesForPoint((nuint)intersectionPoint).ToArray();
        Assert.Equal(2, intersectionEdges.Length);

        bool IsIntersection(nuint pointIndex) => graph.EdgesForPoint((nuint)pointIndex).Count() > 1;
        Assert.Contains(intersectionEdges, edge => !IsIntersection(edge.EndPointIndex));
        var followingIntersection = intersectionEdges.Single(edge => IsIntersection(edge.EndPointIndex));
        var secondIntersectionEdges = graph.EdgesForPoint(followingIntersection.EndPointIndex).ToArray();

        Assert.Contains(secondIntersectionEdges, edge => edge.EndPointIndex <= 3);
        Assert.Contains(secondIntersectionEdges, edge => edge.EndPointIndex == intersectionPoint);
        AssertGraphMatchesPinnedOracle(graph,
            "graph-collide-circles-0.8.0-windows.csv",
            "graph-collide-circles-0.8.0-linux.csv");

        var fixtureName = OperatingSystem.IsWindows()
            ? "graph-collide-circles-0.8.0-windows.csv"
            : "graph-collide-circles-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = fixture.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][1], System.Globalization.CultureInfo.InvariantCulture));
            var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            var actualIndex = Array.IndexOf(edgeRefs, following);
            if (followingRows[edgeIndex][2] == "none")
                Assert.Equal(-1, actualIndex);
            else
                Assert.Equal(int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture), actualIndex);
        }
    }

    [Theory]
    [InlineData(false, "graph-multiple-collisions-forward-0.8.0-windows.csv", "graph-multiple-collisions-forward-0.8.0-linux.csv")]
    [InlineData(true, "graph-multiple-collisions-opposite-0.8.0-windows.csv", "graph-multiple-collisions-opposite-0.8.0-linux.csv")]
    public void CollidePreservesEveryIntersectionAlongMultipleCrossingEdges(bool opposite,
        string windowsFixture, string linuxFixture)
    {
        static BezierPath<Coord2> Polygon(params Coord2[] points)
        {
            var builder = BezierPathBuilder<Coord2>.Start(points[0]);
            foreach (var point in points.Skip(1)) builder.LineTo(point);
            return builder.Build();
        }

        var first = Polygon(new(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(1d, 1d));
        var second = opposite
            ? Polygon(new(4d, 0d), new(4d, 6d), new(2d, 6d), new(2d, 0d), new(4d, 0d))
            : Polygon(new(2d, 0d), new(2d, 6d), new(4d, 6d), new(4d, 0d), new(2d, 0d));
        var graph = GraphPath<Coord2, int>.FromPath(first, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(second, 2), 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count());
        Assert.Equal(4, Enumerable.Range(0, checked((int)graph.NumPoints)).Count(index => graph.EdgesForPoint((nuint)index).Count() == 2));
        AssertGraphMatchesPinnedOracle(graph, windowsFixture, linuxFixture);
    }
    [Fact]
    public void CollideOrMergeReportsDisjointPathsWithoutInventingIntersections()
    {
        var distantPath = BezierPathBuilder<Coord2>.Start(new(20d, 20d))
            .LineTo(new(22d, 20d)).LineTo(new(22d, 22d)).LineTo(new(20d, 22d)).LineTo(new(20d, 20d)).Build();
        var result = GraphPath<Coord2, int>.FromPath(Square(), 1)
            .CollideOrMerge(GraphPath<Coord2, int>.FromPath(distantPath, 2), 0.01d);

        Assert.False(result.HadCollisions);
        Assert.Equal((nuint)8, result.Graph.NumPoints);
        Assert.Equal(8, result.Graph.AllEdgeRefs().Count);
    }

    [Fact]
    public void SelfCollideFindsInteriorPathCrossing()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SelfCollide(0.01d);

        Assert.Equal((nuint)7, graph.NumPoints);
        Assert.Single(Enumerable.Range(0, checked((int)graph.NumPoints)).Where(index => graph.EdgesForPoint((nuint)index).Count() > 1));
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            var following = graph.GetEdge(graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-simple-path-0.8.0-windows.csv",
            "graph-self-collide-simple-path-0.8.0-linux.csv");
    }

    [Fact]
    public void CollidingRectangleWithIdenticalRectanglePreservesBothLabelsAndOrphanSlots()
    {
        // Port of graph_path_tests.rs::collide_rectangle_with_self.
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(rectangle, 2), 0.1d);

        Assert.Equal((nuint)8, graph.NumPoints);
        Assert.Equal(8, graph.AllEdgeRefs().Count);
        var connectedPoints = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Select(index => graph.EdgesForPoint((nuint)index).Count()).ToArray();
        Assert.Equal(4, connectedPoints.Count(degree => degree > 0));
        Assert.All(connectedPoints, degree => Assert.True(degree is 0 or 2));
        Assert.Equal(4, graph.AllEdges().Count(edge => edge.Label == 1));
        Assert.Equal(4, graph.AllEdges().Count(edge => edge.Label == 2));
        AssertGraphMatchesPinnedOracle(graph,
            "graph-collide-rectangle-self-0.8.0-windows.csv",
            "graph-collide-rectangle-self-0.8.0-linux.csv");
    }

    [Fact]
    public void CollideJoinsCoincidentEndpointNodesAndKeepsTheirOriginalSlots()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(3d, 5d))
            .LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(3d, 3d))
            .LineTo(new(7d, 3d)).LineTo(new(7d, 7d)).LineTo(new(3d, 7d))
            .LineTo(new(3d, 5d)).LineTo(new(3d, 3d)).Build();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var slots = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Where(index => graph.PointPosition((nuint)index).DistanceTo(new Coord2(3d, 5d)) < 0.01d).ToArray();
        Assert.Equal(2, slots.Length);
        var outgoing = slots.SelectMany(index => graph.EdgesForPoint((nuint)index)).ToArray();
        Assert.Equal(2, outgoing.Length);
        Assert.Single(outgoing.Select(edge => edge.StartPointIndex).Distinct());
        Assert.Equal(new[] { 1, 2 }, outgoing.Select(edge => edge.Label).Order());
        AssertGraphMatchesPinnedOracle(graph,
            "graph-collide-shared-point-0.8.0-windows.csv",
            "graph-collide-shared-point-0.8.0-linux.csv");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void CollideRectanglesWithPreDividedVertexHitsMatchesPinnedRustCases(int caseIndex)
    {
        static BezierPath<Coord2> Polygon(params Coord2[] points)
        {
            var builder = BezierPathBuilder<Coord2>.Start(points[0]);
            foreach (var point in points.Skip(1)) builder.LineTo(point);
            return builder.Build();
        }

        var firstHasVertexAtHit = caseIndex != 2;
        var secondHasVertexAtHit = caseIndex != 1;
        var first = Polygon(firstHasVertexAtHit
            ? [new(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(2d, 1d), new(1d, 1d)]
            : [new(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(1d, 1d)]);
        var second = Polygon(secondHasVertexAtHit
            ? [new(4d, 0d), new(4d, 6d), new(2d, 6d), new(2d, 1d), new(2d, 0d), new(4d, 0d)]
            : [new(4d, 0d), new(4d, 6d), new(2d, 6d), new(2d, 0d), new(4d, 0d)]);
        var accuracy = caseIndex == 2 ? 0.02d : 0.05d;

        var graph = GraphPath<Coord2, int>.FromPath(first, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(second, 2), accuracy);

        Assert.InRange(graph.NumPoints, (nuint)12, (nuint)13);
        var degrees = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Select(index => graph.EdgesForPoint((nuint)index).Count()).ToArray();
        Assert.All(degrees, degree => Assert.InRange(degree, 0, 2));
        if (graph.NumPoints == 13) Assert.InRange(degrees.Count(degree => degree == 0), 0, 1);

        static bool Near(Coord2 firstPoint, Coord2 secondPoint) => firstPoint.DistanceTo(secondPoint) < 0.1d;
        void AssertIntersection(Coord2 position, Coord2 firstNeighbor, Coord2? firstNeighborAlternative,
            Coord2 secondNeighbor, Coord2? secondNeighborAlternative)
        {
            var node = Assert.Single(Enumerable.Range(0, checked((int)graph.NumPoints)).Where(index =>
                Near(graph.PointPosition((nuint)index), position) && graph.EdgesForPoint((nuint)index).Count() == 2));
            var edges = graph.EdgesForPoint((nuint)node).ToArray();
            Assert.Contains(edges, edge => Near(edge.EndPoint, firstNeighbor)
                || (firstNeighborAlternative is { } alternate && Near(edge.EndPoint, alternate)));
            Assert.Contains(edges, edge => Near(edge.EndPoint, secondNeighbor)
                || (secondNeighborAlternative is { } alternate && Near(edge.EndPoint, alternate)));
        }

        AssertIntersection(new(2d, 1d), new(2d, 0d), new(2d, 5d), new(1d, 1d), null);
        AssertIntersection(new(4d, 1d), new(2d, 1d), null, new(4d, 5d), new(4d, 0d));
        AssertIntersection(new(2d, 5d), new(2d, 1d), new(2d, 6d), new(4d, 5d), null);
        AssertIntersection(new(4d, 5d), new(5d, 5d), null, new(4d, 6d), new(4d, 1d));
        Assert.Equal(4, degrees.Count(degree => degree == 2));
        var (windowsFixture, linuxFixture) = caseIndex switch
        {
            0 => ("graph-collision-at-same-point-0.8.0-windows.csv", "graph-collision-at-same-point-0.8.0-linux.csv"),
            1 => ("graph-collision-exactly-on-edge-src-0.8.0-windows.csv", "graph-collision-exactly-on-edge-src-0.8.0-linux.csv"),
            2 => ("graph-collision-exactly-on-edge-tgt-0.8.0-windows.csv", "graph-collision-exactly-on-edge-tgt-0.8.0-linux.csv"),
            _ => throw new ArgumentOutOfRangeException(nameof(caseIndex))
        };
        AssertGraphMatchesPinnedOracle(graph, windowsFixture, linuxFixture);
    }

    [Fact]
    public void SelfCollideSplitsMultipleCrossingsAndCollapsesNearCoincidentEnds()
    {
        static GraphPath<Coord2, int> Build(double lowPoint)
        {
            var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
                .LineTo(new(1d, 5d)).LineTo(new(3d, lowPoint)).LineTo(new(5d, 5d))
                .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
            return GraphPath<Coord2, int>.FromPath(path, 1);
        }

        var crossing = Build(0d);
        crossing.SelfCollide(0.01d);
        Assert.Equal(9, crossing.AllEdgeRefs().Count);

        var nearTouching = Build(0.999d);
        nearTouching.SelfCollide(0.01d);
        Assert.Equal(6, nearTouching.AllEdgeRefs().Count);
        Assert.DoesNotContain(nearTouching.AllEdges(), edge => edge.StartPoint.DistanceTo(edge.EndPoint) < 0.001d);
    }

    [Fact]
    public void CollideIdenticalRectanglesRetainsFourMergedAndFourOrphanedPoints()
    {
        var first = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var second = GraphPath<Coord2, int>.FromPath(Square(), 2);

        var graph = first.Collide(second, 0.1d);

        Assert.Equal((nuint)8, graph.NumPoints);
        Assert.Equal(new[] { 2, 2, 2, 2, 0, 0, 0, 0 },
            Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.EdgesForPoint((nuint)index).Count()));
    }

    [Fact]
    public void TripleIdenticalRectangleCollisionPreservesTheLargerTieClusterOrder()
    {
        var first = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var second = GraphPath<Coord2, int>.FromPath(Square(), 2);
        var third = GraphPath<Coord2, int>.FromPath(Square(), 3);

        var graph = first.Collide(second, 0.1d).Collide(third, 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(new[] { 3, 3, 3, 3, 0, 0, 0, 0, 0, 0, 0, 0 },
            Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.EdgesForPoint((nuint)index).Count()));
        var corners = new[]
        {
            new Coord2(0d, 0d), new Coord2(0d, 2d), new Coord2(2d, 2d), new Coord2(2d, 0d)
        };
        for (var pathIndex = 0; pathIndex < 3; pathIndex++)
        for (var cornerIndex = 0; cornerIndex < corners.Length; cornerIndex++)
            Assert.Equal(corners[cornerIndex], graph.PointPosition((nuint)(pathIndex * corners.Length + cornerIndex)));

        var actual = graph.AllEdgeRefs().Select(edgeRef =>
        {
            var edge = graph.GetEdge(edgeRef);
            return (edge.StartPointIndex, edge.EndPointIndex, edge.Label);
        }).ToArray();
        var expected = Enumerable.Range(0, 4)
            .SelectMany(point => Enumerable.Range(1, 3).Select(label =>
                ((nuint)point, (nuint)((point + 1) % 4), label)))
            .ToArray();
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FourIdenticalRectanglesPreserveTheExactTieClusterOrder()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);
        for (var label = 2; label <= 4; label++)
            graph = graph.Collide(GraphPath<Coord2, int>.FromPath(Square(), label), 0.1d);

        Assert.Equal((nuint)16, graph.NumPoints);
        Assert.Equal(Enumerable.Repeat(4, 4).Concat(Enumerable.Repeat(0, 12)),
            Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.EdgesForPoint((nuint)index).Count()));
        var corners = new[]
        {
            new Coord2(0d, 0d), new Coord2(0d, 2d), new Coord2(2d, 2d), new Coord2(2d, 0d)
        };
        for (var pathIndex = 0; pathIndex < 4; pathIndex++)
        for (var cornerIndex = 0; cornerIndex < corners.Length; cornerIndex++)
            Assert.Equal(corners[cornerIndex], graph.PointPosition((nuint)(pathIndex * corners.Length + cornerIndex)));

        var actual = graph.AllEdgeRefs().Select(edgeRef =>
        {
            var edge = graph.GetEdge(edgeRef);
            return (edge.StartPointIndex, edge.EndPointIndex, edge.Label);
        }).ToArray();
        var expected = Enumerable.Range(0, 4)
            .SelectMany(point => Enumerable.Range(1, 4).Select(label =>
                ((nuint)point, (nuint)((point + 1) % 4), label)))
            .ToArray();
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void CollideSplitsSeveralCrossingsOnTheSameEdgesInParameterOrder()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(2d, 0d))
            .LineTo(new(2d, 6d)).LineTo(new(4d, 6d)).LineTo(new(4d, 0d)).LineTo(new(2d, 0d)).Build();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
        var expectedIntersections = new[]
        {
            new Coord2(2d, 5d), new Coord2(2d, 1d), new Coord2(4d, 5d), new Coord2(4d, 1d)
        };
        var actualIntersections = Enumerable.Range(8, 4).Select(index => graph.PointPosition((nuint)index)).ToArray();
        for (var index = 0; index < expectedIntersections.Length; index++)
            Assert.True(expectedIntersections[index].DistanceTo(actualIntersections[index]) < 1e-9d,
                $"Intersection {index} was {actualIntersections[index]}, expected {expectedIntersections[index]}.");
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            Assert.Equal(edge.EndPointIndex, graph.GetEdge(graph.FollowingEdgeRef(edgeRef)).StartPointIndex);
        }
    }

    [Fact]
    public void CollideSplitsMultipleCrossingsWhenPathDirectionsAreOpposed()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 0d))
            .LineTo(new(4d, 6d)).LineTo(new(2d, 6d)).LineTo(new(2d, 0d)).LineTo(new(4d, 0d)).Build();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
        var expectedIntersections = new[]
        {
            new Coord2(2d, 5d), new Coord2(2d, 1d), new Coord2(4d, 5d), new Coord2(4d, 1d)
        };
        var actualIntersections = Enumerable.Range(8, 4).Select(index => graph.PointPosition((nuint)index)).ToArray();
        for (var index = 0; index < expectedIntersections.Length; index++)
            Assert.True(expectedIntersections[index].DistanceTo(actualIntersections[index]) < 1e-9d,
                $"Intersection {index} was {actualIntersections[index]}, expected {expectedIntersections[index]}.");
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            Assert.Equal(edge.EndPointIndex, graph.GetEdge(graph.FollowingEdgeRef(edgeRef)).StartPointIndex);
        }
    }

    [Fact]
    public void SelfCollideJoinsDuplicateCenterPointsInTheFirstLoopOrientation()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3d, 3d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(3d, 3d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SelfCollide(0.01d);

        var enteringEdges = graph.AllEdges()
            .Where(edge => edge.EndPoint.DistanceTo(new Coord2(3d, 3d)) < 0.01d).ToArray();

        Assert.Equal(2, enteringEdges.Length);
        Assert.All(enteringEdges, edge => Assert.Equal(enteringEdges[0].EndPointIndex, edge.EndPointIndex));
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-shared-point-1-0.8.0-windows.csv",
            "graph-self-collide-shared-point-1-0.8.0-linux.csv");
    }

    [Fact]
    public void SelfCollideJoinsDuplicateCenterPointsInTheSecondLoopOrientation()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3d, 3d)).LineTo(new(5d, 1d))
            .LineTo(new(5d, 5d)).LineTo(new(3d, 3d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SelfCollide(0.01d);

        var enteringEdges = graph.AllEdges()
            .Where(edge => edge.EndPoint.DistanceTo(new Coord2(3d, 3d)) < 0.01d).ToArray();

        Assert.Equal(2, enteringEdges.Length);
        Assert.All(enteringEdges, edge => Assert.Equal(enteringEdges[0].EndPointIndex, edge.EndPointIndex));
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-shared-point-2-0.8.0-windows.csv",
            "graph-self-collide-shared-point-2-0.8.0-linux.csv");
    }

    [Fact]
    public void SelfCollideSplitsAllCrossingsInTheFirstNearbyLineFixture()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3d, 0d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        Assert.Equal(5, graph.AllEdgeRefs().Count());
        graph.SelfCollide(0.01d);
        Assert.Equal(9, graph.AllEdgeRefs().Count());
        var expectedIntersections = new[] { new Coord2(2.6d, 1d), new Coord2(3.4d, 1d) };
        for (var index = 0; index < expectedIntersections.Length; index++)
            Assert.True(expectedIntersections[index].DistanceTo(graph.PointPosition((nuint)(5 + index))) < 1e-9d,
                $"Intersection {index} was {graph.PointPosition((nuint)(5 + index))}, expected {expectedIntersections[index]}.");
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-lines-1-0.8.0-windows.csv",
            "graph-self-collide-lines-1-0.8.0-linux.csv");
    }

    [Fact]
    public void SelfCollideSplitsAllCrossingsInTheSecondNearbyLineFixture()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3d, 0.985d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        Assert.Equal(5, graph.AllEdgeRefs().Count());
        graph.SelfCollide(0.01d);
        Assert.Equal(9, graph.AllEdgeRefs().Count());
        var expectedIntersections = new[]
        {
            new Coord2(2.9925280199252802d, 1d), new Coord2(3.00747198007472d, 1d)
        };
        for (var index = 0; index < expectedIntersections.Length; index++)
            Assert.True(expectedIntersections[index].DistanceTo(graph.PointPosition((nuint)(5 + index))) < 1e-7d,
                $"Intersection {index} was {graph.PointPosition((nuint)(5 + index))}, expected {expectedIntersections[index]}.");
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-lines-2-0.8.0-windows.csv",
            "graph-self-collide-lines-2-0.8.0-linux.csv");
    }

    [Fact]
    public void SelfCollideAvoidsAZeroLengthEdgeForANearTouchingLineFixture()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3d, 0.999d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        Assert.Equal(5, graph.AllEdgeRefs().Count());
        graph.SelfCollide(0.01d);

        Assert.DoesNotContain(graph.AllEdges(), edge => edge.StartPoint.DistanceTo(edge.EndPoint) < 0.001d);
        Assert.Equal(6, graph.AllEdgeRefs().Count());
        AssertGraphMatchesPinnedOracle(graph,
            "graph-self-collide-lines-3-0.8.0-windows.csv",
            "graph-self-collide-lines-3-0.8.0-linux.csv");
    }

    [Fact]
    public void SetEdgeKindConnectedMarksAWholeSimpleLoopAndResetClearsIt()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var edgeRefs = graph.AllEdgeRefs();

        graph.SetEdgeKindConnected(edgeRefs[0], GraphPathEdgeKind.Interior);
        Assert.All(edgeRefs, edge => Assert.Equal(GraphPathEdgeKind.Interior, graph.EdgeKind(edge)));
        graph.SetEdgeLabel(edgeRefs[2], 8);
        Assert.Equal(8, graph.GetEdge(edgeRefs[2]).Label);
        Assert.Equal(1, graph.GetEdge(edgeRefs[0].Reversed()).Label);

        graph.ResetEdgeKinds();
        Assert.All(edgeRefs, edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, graph.EdgeKind(edge)));
    }

    [Fact]
    public void HealExteriorGapsFillsOneMissingLoopEdge()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var edges = graph.AllEdgeRefs().ToArray();

        graph.SetEdgeKind(edges[0], GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(edges[2], GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(edges[3], GraphPathEdgeKind.Exterior);

        Assert.Equal(GraphPathEdgeKind.Uncategorised, graph.EdgeKind(edges[1]));
        Assert.True(graph.HealExteriorGaps());
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(edges[1]));
    }

    [Fact]
    public void HealExteriorGapsFillsTwoAdjacentMissingLoopEdges()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var edges = graph.AllEdgeRefs().ToArray();

        graph.SetEdgeKind(edges[0], GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(edges[3], GraphPathEdgeKind.Exterior);

        Assert.Equal(GraphPathEdgeKind.Uncategorised, graph.EdgeKind(edges[1]));
        Assert.Equal(GraphPathEdgeKind.Uncategorised, graph.EdgeKind(edges[2]));
        Assert.True(graph.HealExteriorGaps());
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(edges[1]));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(edges[2]));
    }

    [Fact]
    public void EdgeHasGapMatchesPinnedForwardAndReverseClassifications()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SetEdgeKind(new GraphEdgeRef(0, 0), GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(new GraphEdgeRef(2, 0), GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(new GraphEdgeRef(3, 0), GraphPathEdgeKind.Exterior);

        var edgeHasGap = typeof(GraphPath<Coord2, int>).GetMethod("EdgeHasGap",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(edgeHasGap);
        bool Check(GraphEdgeRef edge) => Assert.IsType<bool>(edgeHasGap.Invoke(graph, [edge]));

        Assert.True(Check(new GraphEdgeRef(0, 0)));
        Assert.False(Check(new GraphEdgeRef(1, 0)));
        Assert.True(Check(new GraphEdgeRef(2, 0).Reversed()));
    }

    [Fact]
    public void SetEdgeKindConnectedStopsAtIntersectionBranches()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(9d, 4d)).LineTo(new(9d, 9d)).LineTo(new(4d, 9d)).LineTo(new(4d, 4d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        graph.SetEdgeKindConnected(new GraphEdgeRef(0, 0), GraphPathEdgeKind.Exterior);

        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(0, 0)));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(1, 0)));
        var collisionPoint = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Single(index => graph.PointPosition((nuint)index).DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(graph.EdgesForPoint((nuint)collisionPoint), edge => edge.Kind == GraphPathEdgeKind.Uncategorised);
        Assert.Contains(graph.EdgesForPoint((nuint)collisionPoint), edge => edge.Kind == GraphPathEdgeKind.Exterior);
    }

    private static BezierPath<Coord2> Circle(double centerX, double centerY, double radius)
    {
        static (double X, double Y) Rotate(double x, double y, double angle)
        {
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            return (x * cos + y * sin, x * -sin + y * cos);
        }

        const double sectionAngle = Math.PI / 2d;
        var segments = new PathSegment<Coord2>[4];
        var startPoint = default(Coord2);
        for (var index = 0; index < segments.Length; index++)
        {
            var startAngle = Math.PI / 4d + sectionAngle * index;
            var endAngle = startAngle + sectionAngle;
            var theta = endAngle - startAngle;
            var halfTheta = theta / 2d;
            var x0 = Math.Cos(halfTheta);
            var y0 = Math.Sin(halfTheta);
            var x1 = (4d - x0) / 3d;
            var y1 = ((1d - x0) * (3d - x0)) / (3d * y0);
            var x2 = x1;
            var y2 = -y1;
            var x3 = x0;
            var y3 = -y0;

            var angle = -(Math.PI / 2d - halfTheta);
            angle = angle + startAngle;
            (x0, y0) = Rotate(x0, y0, angle);
            (x1, y1) = Rotate(x1, y1, angle);
            (x2, y2) = Rotate(x2, y2, angle);
            (x3, y3) = Rotate(x3, y3, angle);

            x0 = x0 * radius; y0 = y0 * radius;
            x1 = x1 * radius; y1 = y1 * radius;
            x2 = x2 * radius; y2 = y2 * radius;
            x3 = x3 * radius; y3 = y3 * radius;
            x0 = x0 + centerX; y0 = y0 + centerY;
            x1 = x1 + centerX; y1 = y1 + centerY;
            x2 = x2 + centerX; y2 = y2 + centerY;
            x3 = x3 + centerX; y3 = y3 + centerY;

            var start = new Coord2(x0, y0);
            if (index == 0) startPoint = start;
            segments[index] = new(new Coord2(x1, y1), new Coord2(x2, y2), new Coord2(x3, y3));
        }
        return BezierPath<Coord2>.FromPoints(startPoint, segments);
    }
    private static GraphPath<Coord2, int> TwoDoughnutGraph(double accuracy)
    {
        var firstDoughnut = GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 4d), 0)
            .Merge(GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 3.9d), 0));
        var secondDoughnut = GraphPath<Coord2, int>.FromPath(Circle(9d, 5d, 4d), 0)
            .Merge(GraphPath<Coord2, int>.FromPath(Circle(9d, 5d, 3.9d), 0));
        return firstDoughnut.Collide(secondDoughnut, accuracy);
    }

    [Fact]
    public void RayCollisionsAcrossTwoDoughnutsStayEvenAcrossThePinnedAngleSweep()
    {
        var graph = TwoDoughnutGraph(0.01d);

        for (var index = 0; index < 3600; index++)
        {
            // This preserves the pinned Rust expression, whose two divisions by 360 make a one-degree sweep.
            var angle = ((index / 3600d) / 360d) * 2d * Math.PI;
            var rayStart = new Coord2(9d + 5d * Math.Sin(angle), 5d + 5d * Math.Cos(angle));
            var rayEnd = new Coord2(5d - 5d * Math.Sin(angle), 5d - 5d * Math.Cos(angle));

            Assert.Equal(0, graph.RayCollisions(rayStart, rayEnd).Count % 2);
        }
    }

    [Fact]
    public void RayCollisionsAcrossTwoDoughnutsStayEvenAcrossTheFullCircle()
    {
        var graph = TwoDoughnutGraph(0.01d);

        for (var index = 0; index < 3600; index++)
        {
            var angle = (index / 3600d) * 2d * Math.PI;
            var rayStart = new Coord2(9d + 5d * Math.Sin(angle), 5d + 5d * Math.Cos(angle));
            var rayEnd = new Coord2(5d - 5d * Math.Sin(angle), 5d - 5d * Math.Cos(angle));

            Assert.Equal(0, graph.RayCollisions(rayStart, rayEnd).Count % 2);
        }
    }

    [Fact]
    public void RayNearTheIntersectionOfTwoDoughnutsProducesEvenCollisionCount()
    {
        var graph = TwoDoughnutGraph(0.1d);
        var hits = graph.RayCollisions(
            new(7.000584357101389d, 8.342524209216537d),
            new(6.941479643691172d, 8.441210096108172d));

        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void RayAwayFromRectangleReturnsNoCollisions()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromPath(rectangle, new PathLabel(0));

        Assert.Empty(graph.RayCollisions(new(0d, 0d), new(0d, 10d)));
    }

    [Fact]
    public void RayFromOriginThroughRectangleCornersStartsAtTheNearCorner()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 0);
        var hits = graph.RayCollisions(new(0d, 0d), new(6d, 6d));

        Assert.NotEmpty(hits);
        var firstEdge = graph.GetEdge(hits[0].Collision.Edge);
        Assert.Equal(new Coord2(1d, 1d), firstEdge.StartPoint);
        Assert.InRange(hits[0].CurveT, 0d, 0.01d);
    }

    [Fact]
    public void RayFromFarCornerBackwardsStartsAtTheNearFarCorner()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 0);
        var hits = graph.RayCollisions(new(6d, 6d), new(0d, 0d));

        Assert.NotEmpty(hits);
        var firstEdge = graph.GetEdge(hits[0].Collision.Edge);
        Assert.InRange(firstEdge.StartPoint.DistanceTo(new Coord2(5d, 5d)), 0d, 0.1d);
        Assert.InRange(hits[0].CurveT, 0d, 0.01d);
    }

    [Fact]
    public void RayThroughExactRectangleCornerReportsThatVertexOnce()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 0);
        var hits = graph.RayCollisions(new(0d, 0d), new(1d, 1d));
        var cornerHits = hits.Where(hit => hit.Position.DistanceTo(new Coord2(1d, 1d)) < 0.1d).ToArray();

        Assert.Single(cornerHits);
    }

    [Fact]
    public void RayCollisionsAreOrderedAlongTheLineAndTaggedAsSingleEdges()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var hits = graph.RayCollisions(new(-1d, 1d), new(3d, 1d));

        Assert.Equal(2, hits.Count);
        Assert.All(hits, hit => Assert.False(hit.Collision.IsIntersection));
        Assert.True(hits[0].Position.X < hits[1].Position.X);
        Assert.InRange(hits[0].Position.DistanceTo(new Coord2(0d, 1d)), 0d, 0.001d);
        Assert.InRange(hits[1].Position.DistanceTo(new Coord2(2d, 1d)), 0d, 0.001d);
    }

    [Fact]
    public void RayCollisionsDiscardAPathCornerThatTheLineOnlyTouches()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);
        var hits = graph.RayCollisions(new(-1d, 1d), new(1d, -1d));

        Assert.Empty(hits);
    }

    [Fact]
    public void RayCollisionsTreatACollinearBoundaryAsNoInteriorCrossing()
    {
        var graph = GraphPath<Coord2, int>.FromPath(Square(), 1);
        Assert.Empty(graph.RayCollisions(new(-1d, 0d), new(3d, 0d)));
    }

    [Fact]
    public void RayCollisionsMarkHitsAtCrossGraphBranchesAsIntersections()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 2d))
            .LineTo(new(4d, 3d)).LineTo(new(7d, 3d)).LineTo(new(7d, 2d)).LineTo(new(4d, 2d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var hits = graph.RayCollisions(new(0d, 0d), new(5d, 3d));
        var atIntersection = hits.Where(hit => hit.Position.DistanceTo(new Coord2(5d, 3d)) < 0.1d).ToArray();

        Assert.Equal(2, atIntersection.Length);
        Assert.All(atIntersection, hit => Assert.True(hit.Collision.IsIntersection));
    }

    [Fact]
    public void RayAlongAConcaveBoundarySeamStillEntersTheShape()
    {
        var concavePath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(6d, 7d))
            .LineTo(new(3d, 7d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(concavePath, 0);

        var seamHits = graph.RayCollisions(new(5d, 0d), new(5d, 5d));
        var nearbyHits = graph.RayCollisions(new(4.9d, 0d), new(4.9d, 5d));

        Assert.Equal(2, seamHits.Count);
        Assert.Equal(2, nearbyHits.Count);
        Assert.InRange(seamHits[0].Position.DistanceTo(new Coord2(5d, 1d)), 0d, 1e-12d);
        Assert.InRange(seamHits[1].Position.DistanceTo(new Coord2(5d, 7d)), 0d, 1e-12d);
        Assert.Equal(0.2d, seamHits[0].LineT, 12);
        Assert.Equal(1.4d, seamHits[1].LineT, 12);
        Assert.All(seamHits, hit => Assert.False(hit.Collision.IsIntersection));

        Assert.InRange(nearbyHits[0].Position.DistanceTo(new Coord2(4.9d, 1d)), 0d, 1e-12d);
        Assert.InRange(nearbyHits[1].Position.DistanceTo(new Coord2(4.9d, 7d)), 0d, 1e-12d);
        Assert.Equal(0.2d, nearbyHits[0].LineT, 12);
        Assert.Equal(1.4d, nearbyHits[1].LineT, 12);
        Assert.All(nearbyHits, hit => Assert.False(hit.Collision.IsIntersection));
    }

    [Fact]
    public void RayCollisionsMarkBothSelfIntersectionVerticesInsideCrossingShape()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SelfCollide(0.01d);

        var hits = graph.RayCollisions(new(0d, 3d), new(1d, 3d));

        Assert.Equal(4, hits.Count);
        Assert.True(hits[1].Collision.IsIntersection);
        Assert.True(hits[2].Collision.IsIntersection);
    }

    [Fact]
    public void RayCrossingAGraphIntersectionKeepsSingleEdgeBeforeIntersectionHit()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(6d, 4d)).LineTo(new(6d, 6d)).LineTo(new(4d, 6d)).LineTo(new(4d, 4d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var hits = graph.RayCollisions(new(5d, 6d), new(5d, 5d));

        Assert.Equal(2, hits.Count);
        Assert.False(hits[0].Collision.IsIntersection);
        Assert.True(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayAlongAConvexBoundarySeamDoesNotCountAsEnteringTheShape()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        Assert.Empty(graph.RayCollisions(new(5d, 0d), new(5d, 5d)));
        var nearbyHits = graph.RayCollisions(new(4.9d, 0d), new(4.9d, 5d));
        Assert.Equal(2, nearbyHits.Count);
    }

    [Fact]
    public void RayAlongABranchingSeamProducesOnlyTheRealShapeCrossings()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(3d, 3d))
            .LineTo(new(7d, 3d)).LineTo(new(7d, 7d)).LineTo(new(3d, 7d)).LineTo(new(3d, 3d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var hits = graph.RayCollisions(new(5d, 0d), new(5d, 5d));

        Assert.Equal(2, hits.Count);
        Assert.InRange(hits[0].Position.DistanceTo(new Coord2(5d, 3d)), 0d, 0.1d);
        Assert.InRange(hits[1].Position.DistanceTo(new Coord2(5d, 7d)), 0d, 0.1d);
    }

    [Fact]
    public void RayClassificationMarksASinglePerimeterExterior()
    {
        var graph = GraphPath<Coord2, PathLabel>.FromPath(Square(), new PathLabel(0));

        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => count != 0));

        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Exterior, edge.Kind));
    }

    [Fact]
    public void RayClassificationHandlesSeparateLabeledPerimeters()
    {
        IBezierPath<Coord2> first = Square();
        IBezierPath<Coord2> second = BezierPathBuilder<Coord2>.Start(new(10d, 10d))
            .LineTo(new(10d, 12d)).LineTo(new(12d, 12d)).LineTo(new(12d, 10d)).LineTo(new(10d, 10d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths(new[] { (first, new PathLabel(0)), (second, new PathLabel(1)) });

        graph.SetEdgeKindsByRayCasting(crossings => crossings.Take(2).Any(count => (count & 1) != 0));

        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Exterior, edge.Kind));
    }

    [Fact]
    public void RayClassificationFindsUnionBoundaryAndInteriorOverlapEdges()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(9d, 4d)).LineTo(new(9d, 9d)).LineTo(new(4d, 9d)).LineTo(new(4d, 4d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromPath(firstPath, new PathLabel(0))
            .Collide(GraphPath<Coord2, PathLabel>.FromPath(secondPath, new PathLabel(1)), 0.1d);

        graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 || (crossings[1] & 1) != 0);

        Assert.Contains(graph.AllEdges(), edge => edge.Kind == GraphPathEdgeKind.Exterior);
        Assert.Contains(graph.AllEdges(), edge => edge.Kind == GraphPathEdgeKind.Interior);
    }

    [Fact]
    public void RayTangentToSeparatedCircleIsFilteredOut()
    {
        var first = GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 4d), 0);
        var graph = first.Collide(GraphPath<Coord2, int>.FromPath(Circle(20d, 5d, 4d), 1), 0.01d);

        Assert.Empty(graph.RayCollisions(new(24d, 0d), new(24d, 1d)));
    }

    [Fact]
    public void RayJustInsideSeparatedCircleProducesTwoHits()
    {
        var first = GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 4d), 0);
        var graph = first.Collide(GraphPath<Coord2, int>.FromPath(Circle(20d, 5d, 4d), 1), 0.01d);

        Assert.Equal(2, graph.RayCollisions(new(23.99d, 0d), new(23.99d, 1d)).Count);
    }

    [Fact]
    public void RayCastAtTinyLineOneHitsTheShortEdgeInOrder()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(2.9945d, 5d)).LineTo(new(3.0055d, 5d))
            .LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var hits = graph.RayCollisions(new(3d, 0d), new(3d, 1d));

        Assert.Equal(2, hits.Count);
        var shortEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)2, shortEdge.StartPointIndex);
        Assert.Equal((nuint)3, shortEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayCastAtTinyLineTwoFindsTheSameEdgeAcrossNearbyRayOffsets()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(2.9835d, 5d)).LineTo(new(2.9945d, 5d))
            .LineTo(new(3.0055d, 5d)).LineTo(new(3.0165d, 5d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        for (var index = 0; index < 10; index++)
        {
            var x = 2.9945d + (index / 10d) * 0.01d;
            var hits = graph.RayCollisions(new(x, 0d), new(x, 1d));

            Assert.Equal(2, hits.Count);
            var shortEdge = graph.GetEdge(hits[1].Collision.Edge);
            Assert.Equal((nuint)3, shortEdge.StartPointIndex);
            Assert.Equal((nuint)4, shortEdge.EndPointIndex);
            Assert.False(hits[1].Collision.IsIntersection);
        }
    }

    [Fact]
    public void RayCastAtTinyLineThreeFindsTheEdgeAtItsEndpoint()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(2.9835d, 5d)).LineTo(new(2.9945d, 5d))
            .LineTo(new(3.0055d, 5d)).LineTo(new(3.0165d, 5d)).LineTo(new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var hits = graph.RayCollisions(new(3.0055d, 0d), new(3.0055d, 1d));

        Assert.Equal(2, hits.Count);
        var shortEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)4, shortEdge.StartPointIndex);
        Assert.Equal((nuint)5, shortEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayCastAtTinyLineFourHandlesAShortZigzag()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(3.0055d, 5d)).LineTo(new(2.9945d, 4.99d))
            .LineTo(new(3.0055d, 4.99d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d))
            .LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var hits = graph.RayCollisions(new(3d, 0d), new(3d, 1d));

        Assert.Equal(4, hits.Count);
        var shortEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)3, shortEdge.StartPointIndex);
        Assert.Equal((nuint)4, shortEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayCastAtTinyLineFiveStaysStableAlongAVeryLongPath()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(10000d, 5d)).LineTo(new(10000.02d, 5d))
            .LineTo(new(20000d, 5d)).LineTo(new(20000d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        foreach (var x in new[] { 9999.99d, 9999.999d, 10000.001d, 10000.0195d, 10000.01999d, 10000.0201d })
            Assert.Equal(2, graph.RayCollisions(new(x, 0d), new(x, 1d)).Count);
    }

    [Fact]
    public void RayCastAtTinyLineSixReturnsAnEvenFourHitCount()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(525.2388916015625d, 931.7135009765625d))
            .CurveTo((new(525.4012451171875d, 931.7196044921875d), new(525.5686645507813d, 931.7201538085938d)), new(525.7626342773438d, 931.6915893554688d))
            .CurveTo((new(526.2460327148438d, 931.761962890625d), new(526.3161010742188d, 931.8532104492188d)), new(526.6378173828125d, 931.9375610351563d))
            .CurveTo((new(529.997314453125d, 935.0886840820313d), new(508.8724365234375d, 903.5847778320313d)), new(508.7933654785156d, 901.745849609375d))
            .LineTo(new(700d, 900d)).LineTo(new(1d, 900d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        var hits = graph.RayCollisions(
            new(543.606689453125d, 925.3496704101563d), new(553.524658203125d, 921.505126953125d));

        Assert.Equal(4, hits.Count);
        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void RayCollisionsOrderIdenticalRectangleEdgesByConsistentPathLabelPairs()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(rectangle, 1);
        var graph = first.Collide(GraphPath<Coord2, int>.FromPath(rectangle, 2), 0.1d);
        var hits = graph.RayCollisions(new(3d, 0d), new(3d, 10d));

        Assert.Equal(4, hits.Count);
        var edges = hits.Select(hit => graph.GetEdge(hit.Collision.Edge)).ToArray();

        Assert.Equal(edges[0].StartPointIndex, edges[1].StartPointIndex);
        Assert.Equal(edges[0].EndPointIndex, edges[1].EndPointIndex);
        Assert.Equal(edges[2].StartPointIndex, edges[3].StartPointIndex);
        Assert.Equal(edges[2].EndPointIndex, edges[3].EndPointIndex);
        Assert.NotEqual(edges[0].StartPointIndex, edges[2].StartPointIndex);
        Assert.NotEqual(edges[0].Label, edges[1].Label);
        Assert.NotEqual(edges[2].Label, edges[3].Label);
        Assert.NotEqual(edges[0].Label, edges[2].Label);
    }

    [Fact]
    public void RayClassificationOrdersCoincidentEdgesConsistentlyForUnion()
    {
        var graph = GraphPath<Coord2, PathLabel>.FromPath(Square(), new PathLabel(0))
            .Collide(GraphPath<Coord2, PathLabel>.FromPath(Square(), new PathLabel(1)), 0.1d);

        graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 || (crossings[1] & 1) != 0);

        Assert.Contains(graph.AllEdges(), edge => edge.Kind == GraphPathEdgeKind.Exterior);
        Assert.Contains(graph.AllEdges(), edge => edge.Kind == GraphPathEdgeKind.Interior);
    }

    [Fact]
    public void CollidePreservesBothEdgesAlongAnOverlappingEndpointSeam()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 4d))
            .LineTo(new(5d, 4d)).LineTo(new(5d, 8d)).LineTo(new(1d, 8d)).LineTo(new(1d, 4d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(5d, 1d))
            .LineTo(new(9d, 1d)).LineTo(new(9d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(firstPath, 0);
        var second = GraphPath<Coord2, int>.FromPath(secondPath, 1);

        var result = first.Collide(second, 0.1d);

        Assert.Equal(10, result.AllEdgeRefs().Count());
        var seamEdges = result.AllEdges().Where(edge =>
        {
            var startsAtLower = edge.StartPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d;
            var endsAtUpper = edge.EndPoint.DistanceTo(new Coord2(5d, 5d)) < 0.1d;
            var startsAtUpper = edge.StartPoint.DistanceTo(new Coord2(5d, 5d)) < 0.1d;
            var endsAtLower = edge.EndPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d;
            return (startsAtLower && endsAtUpper) || (startsAtUpper && endsAtLower);
        }).ToArray();
        Assert.Equal(2, seamEdges.Length);
        Assert.Contains(seamEdges, edge => edge.StartPoint.DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(seamEdges, edge => edge.StartPoint.DistanceTo(new Coord2(5d, 5d)) < 0.1d);
        AssertGraphMatchesPinnedOracle(result,
            "graph-edge-ends-1-0.8.0-windows.csv",
            "graph-edge-ends-1-0.8.0-linux.csv");
    }

    [Fact]
    public void CollideSplitsNearCoincidentCurvedPathEndsIntoTwoAdditionalEdges()
    {
        var source1 = BezierPathBuilder<Coord2>.Start(new(272d, 496d))
            .CurveTo((new(373.33d, 496d), new(378.66d, 496d)), new(384d, 496d))
            .CurveTo((new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d))
            .CurveTo((new(384d, 356.7d), new(355.29d, 328d)), new(320d, 328d))
            .CurveTo((new(284.7d, 328d), new(256d, 356.7d)), new(256d, 392d))
            .CurveTo((new(256d, 485.33d), new(256d, 490.66d)), new(256d, 496d))
            .Build();
        var source2 = BezierPathBuilder<Coord2>.Start(new(384d, 352d))
            .CurveTo((new(384d, 394.68d), new(384d, 437.34d)), new(384d, 480d))
            .CurveTo((new(384d, 491.7d), new(387.1d, 502.6d)), new(392.6d, 512d))
            .CurveTo((new(475.08d, 512d), new(557.54d, 512d)), new(640d, 512d))
            .CurveTo((new(640d, 440.18d), new(640d, 368.39d)), new(640d, 296.6d))
            .CurveTo((new(640d, 288.39d), new(640d, 280.19d)), new(640d, 272d))
            .CurveTo((new(640d, 210.1d), new(589.9d, 160d)), new(528d, 160d))
            .CurveTo((new(466.09d, 160d), new(416d, 210.1d)), new(416d, 272d))
            .CurveTo((new(416d, 280.2d), new(416d, 288.4d)), new(416d, 296.6d))
            .CurveTo((new(396.89d, 307.6d), new(384d, 328.29d)), new(384d, 352d))
            .Build();
        var first = GraphPath<Coord2, PathLabel>.FromPath(source1, new PathLabel(0));
        var second = GraphPath<Coord2, PathLabel>.FromPath(source2, new PathLabel(1));

        var result = first.Collide(second, 0.1d);

        Assert.Equal(first.AllEdgeRefs().Count() + second.AllEdgeRefs().Count() + 2,
            result.AllEdgeRefs().Count());
        var sharedCurveEdges = result.AllEdges().Where(edge =>
            Math.Abs(edge.StartPoint.X - 384d) < 0.1d && Math.Abs(edge.EndPoint.X - 384d) < 0.1d
            && Math.Abs(Math.Min(edge.StartPoint.Y, edge.EndPoint.Y) - 392d) < 0.1d
            && Math.Abs(Math.Max(edge.StartPoint.Y, edge.EndPoint.Y) - 480d) < 0.1d).ToArray();
        Assert.Equal(2, sharedCurveEdges.Length);
        Assert.Contains(sharedCurveEdges, edge => edge.StartPoint.Y < edge.EndPoint.Y);
        Assert.Contains(sharedCurveEdges, edge => edge.StartPoint.Y > edge.EndPoint.Y);
    }

    [Fact]
    public void CollideSplitsAndRetainsAReversedNonCollinearCubicSubcurve()
    {
        // The first arc is B(t) = (t, t^3); the second uses B(1.5 - 2t),
        // so its middle half is the same non-collinear cubic in reverse.
        var sharedArc = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();
        var extendedReverseArc = BezierPathBuilder<Coord2>.Start(new(1.5d, 3.375d))
            .CurveTo((new(5d / 6d, -1.125d), new(1d / 6d, 0.375d)), new(-0.5d, -0.125d))
            .LineTo(new(-2d, 4d)).LineTo(new(2d, 4d)).LineTo(new(1.5d, 3.375d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(sharedArc, 0);
        var second = GraphPath<Coord2, int>.FromPath(extendedReverseArc, 1);

        var result = first.Collide(second, 0.01d);

        Assert.Equal(first.AllEdgeRefs().Count() + second.AllEdgeRefs().Count() + 2,
            result.AllEdgeRefs().Count());
        var sharedEdges = result.AllEdges().Where(edge =>
            edge.StartPoint.DistanceTo(new Coord2(0d, 0d)) < 0.01d
            && edge.EndPoint.DistanceTo(new Coord2(1d, 1d)) < 0.01d
            || edge.StartPoint.DistanceTo(new Coord2(1d, 1d)) < 0.01d
            && edge.EndPoint.DistanceTo(new Coord2(0d, 0d)) < 0.01d).ToArray();
        Assert.Equal(2, sharedEdges.Length);
        Assert.All(sharedEdges, edge =>
            Assert.True(edge.PointAtPos(0.5d).DistanceTo(new Coord2(0.5d, 0.125d)) < 1e-9d));
    }

    [Fact]
    public void CollideSplitsASameDirectionCubicSubcurveAtNonBinaryParameters()
    {
        var sharedArc = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();
        var extendedArc = BezierPathBuilder<Coord2>.Start(new(-0.4d, -0.064d))
            .CurveTo((new(4d / 15d, 0.256d), new(14d / 15d, -1.024d)), new(1.6d, 4.096d))
            .LineTo(new(2d, 5d)).LineTo(new(-2d, 5d)).LineTo(new(-0.4d, -0.064d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(sharedArc, 0);
        var second = GraphPath<Coord2, int>.FromPath(extendedArc, 1);

        var result = first.Collide(second, 0.01d);

        Assert.Equal(first.AllEdgeRefs().Count() + second.AllEdgeRefs().Count() + 2,
            result.AllEdgeRefs().Count());
        var sharedEdges = result.AllEdges().Where(edge =>
            edge.StartPoint.DistanceTo(new Coord2(0d, 0d)) < 0.01d
            && edge.EndPoint.DistanceTo(new Coord2(1d, 1d)) < 0.01d
            || edge.StartPoint.DistanceTo(new Coord2(1d, 1d)) < 0.01d
            && edge.EndPoint.DistanceTo(new Coord2(0d, 0d)) < 0.01d).ToArray();
        Assert.Equal(2, sharedEdges.Length);
        Assert.All(sharedEdges, edge =>
            Assert.True(edge.PointAtPos(0.5d).DistanceTo(new Coord2(0.5d, 0.125d)) < 1e-8d));
    }

    [Fact]
    public void CollideSplitsASameDirectionCubicSubcurveAtBinaryParametersLikePinnedRust()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(-0.5d, -0.125d))
            .CurveTo((new(1d / 6d, 0.375d), new(5d / 6d, -1.125d)), new(1.5d, 3.375d))
            .LineTo(new(2d, 5d)).LineTo(new(-2d, 5d)).LineTo(new(-0.5d, -0.125d)).Build();
        var result = GraphPath<Coord2, int>.FromPath(firstPath, 0)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 1), 0.01d);

        AssertGraphMatchesPinnedOracle(result,
            "graph-same-direction-binary-cubic-overlap-0.8.0.csv",
            "graph-same-direction-binary-cubic-overlap-0.8.0.csv");
    }


    [Fact]
    public void CollideSplitsAReversedCubicSubcurveAtNonBinaryParametersLikePinnedRust()
    {
        var sharedArc = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();
        var extendedReverseArc = BezierPathBuilder<Coord2>.Start(new(1.6d, 4.096d))
            .CurveTo((new(14d / 15d, -1.024d), new(4d / 15d, 0.256d)), new(-0.4d, -0.064d))
            .LineTo(new(-2d, 5d)).LineTo(new(2d, 5d)).LineTo(new(1.6d, 4.096d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(sharedArc, 0);
        var second = GraphPath<Coord2, int>.FromPath(extendedReverseArc, 1);
        var result = first.Collide(second, 0.01d);
        var fixture = OperatingSystem.IsWindows()
            ? "graph-reverse-nonbinary-0.8.0-windows.csv"
            : "graph-reverse-nonbinary-0.8.0-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var counts = lines[0].Split(',');

        Assert.Equal(3, counts.Length);
        Assert.Equal((nuint)int.Parse(counts[1]), result.NumPoints);
        Assert.Equal(int.Parse(counts[2]), result.AllEdgeRefs().Count());

        var points = lines.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(result.NumPoints, (nuint)points.Length);
        var pointMismatches = new List<string>();
        for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
        {
            var fields = points[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1]));
            var expected = fields.Skip(2).Select(value => double.Parse(value,
                System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actual = result.PointPosition((nuint)pointIndex);
            if (Math.Abs(actual.X - expected[0]) > 1e-6d) pointMismatches.Add($"Point {pointIndex} X: expected {expected[0]:R}, got {actual.X:R}.");
            if (Math.Abs(actual.Y - expected[1]) > 1e-6d) pointMismatches.Add($"Point {pointIndex} Y: expected {expected[1]:R}, got {actual.Y:R}.");
        }

        var outputMismatches = pointMismatches;

        var expectedEdges = lines.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1]))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < checked((int)result.NumPoints); pointIndex++)
        {
            var actualEdges = result.EdgesForPoint((nuint)pointIndex).ToArray();
            var rows = expectedEdges.TryGetValue(pointIndex, out var expectedForPoint) ? expectedForPoint : [];
            Assert.Equal(rows.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < rows.Length; edgeIndex++)
            {
                var fields = rows[edgeIndex];
                Assert.Equal(8, fields.Length);
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1]), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2]), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3]), edge.Label);
                var expected = fields.Skip(4).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var controls = edge.ControlPoints;
                var actual = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }
    }

    [Fact]
    public void CurvedEdgeEndsCaseTwoMatchesPinnedRustGraph()
    {
        var source1 = BezierPathBuilder<Coord2>.Start(new(272d, 496d))
            .CurveTo((new(373.33d, 496d), new(378.66d, 496d)), new(384d, 496d))
            .CurveTo((new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d))
            .CurveTo((new(384d, 356.7d), new(355.29d, 328d)), new(320d, 328d))
            .CurveTo((new(284.7d, 328d), new(256d, 356.7d)), new(256d, 392d))
            .CurveTo((new(256d, 485.33d), new(256d, 490.66d)), new(256d, 496d))
            .Build();
        var source2 = BezierPathBuilder<Coord2>.Start(new(384d, 352d))
            .CurveTo((new(384d, 394.68d), new(384d, 437.34d)), new(384d, 480d))
            .CurveTo((new(384d, 491.7d), new(387.1d, 502.6d)), new(392.6d, 512d))
            .CurveTo((new(475.08d, 512d), new(557.54d, 512d)), new(640d, 512d))
            .CurveTo((new(640d, 440.18d), new(640d, 368.39d)), new(640d, 296.6d))
            .CurveTo((new(640d, 288.39d), new(640d, 280.19d)), new(640d, 272d))
            .CurveTo((new(640d, 210.1d), new(589.9d, 160d)), new(528d, 160d))
            .CurveTo((new(466.09d, 160d), new(416d, 210.1d)), new(416d, 272d))
            .CurveTo((new(396.89d, 307.6d), new(384d, 328.29d)), new(384d, 352d))
            .Build();
        var first = GraphPath<Coord2, int>.FromPath(source1, 0);
        var second = GraphPath<Coord2, int>.FromPath(source2, 1);

        var result = first.Collide(second, 0.1d);

        Assert.Equal((nuint)14, result.NumPoints);
        Assert.Equal(16, result.AllEdgeRefs().Count());
        AssertGraphMatchesPinnedOracle(result,
            "graph-edge-end-collision-2-0.8.0-windows.csv",
            "graph-edge-end-collision-2-0.8.0-linux.csv");
    }

    [Fact]
    public void SubtractMultiplePartialOverlapKeepsTheCutPathEdgeExterior()
    {
        // Port of arithmetic_sub.rs::subtract_multiple_partial_overlap.
        IBezierPath<Coord2>[] baseShape =
        [
            BezierPathBuilder<Coord2>.Start(new(88d, 208d))
                .CurveTo((new(192d, 208d), new(88d, 208d)), new(192d, 208d))
                .CurveTo((new(277.35d, 208d), new(362.67d, 208d)), new(448d, 208d))
                .CurveTo((new(448d, 201.76d), new(448d, 195.53d)), new(448d, 189.3d))
                .CurveTo((new(429.39d, 182.69d), new(416d, 164.9d)), new(416d, 144d))
                .CurveTo((new(416d, 66.66d), new(416d, 45.33d)), new(416d, 24d))
                .CurveTo((new(416d, 10.69d), new(426.7d, 0d)), new(440d, 0d))
                .CurveTo((new(605.33d, 0d), new(610.66d, 0d)), new(616d, 0d))
                .CurveTo((new(629.29d, 0d), new(640d, 10.69d)), new(640d, 24d))
                .CurveTo((new(640d, 117.33d), new(640d, 130.66d)), new(640d, 144d))
                .CurveTo((new(640d, 164.89d), new(626.59d, 182.69d)), new(608d, 189.3d))
                .CurveTo((new(608d, 278.21d), new(608d, 367.1d)), new(608d, 456d))
                .CurveTo((new(608d, 486.89d), new(582.9d, 512d)), new(552d, 512d))
                .CurveTo((new(189.32d, 512d), new(138.66d, 512d)), new(88d, 512d))
                .Build(),
            BezierPathBuilder<Coord2>.Start(new(448d, 224d))
                .CurveTo((new(362.64d, 224d), new(277.32d, 224d)), new(192d, 224d))
                .CurveTo((new(192d, 314.68d), new(192d, 405.34d)), new(192d, 496d))
                .CurveTo((new(208d, 496d), new(224d, 496d)), new(240d, 496d))
                .CurveTo((new(240d, 461.32d), new(240d, 426.66d)), new(240d, 392d))
                .CurveTo((new(240d, 347.79d), new(275.79d, 312d)), new(320d, 312d))
                .CurveTo((new(364.2d, 312d), new(400d, 347.79d)), new(400d, 392d))
                .CurveTo((new(400d, 426.67d), new(400d, 461.33d)), new(400d, 496d))
                .CurveTo((new(416d, 496d), new(432d, 496d)), new(448d, 496d))
                .CurveTo((new(448d, 405.31d), new(448d, 314.65d)), new(448d, 224d))
                .Build(),
            BezierPathBuilder<Coord2>.Start(new(272d, 496d))
                .CurveTo((new(373.33d, 496d), new(378.66d, 496d)), new(384d, 496d))
                .CurveTo((new(384d, 450.66d), new(384d, 421.33d)), new(384d, 392d))
                .CurveTo((new(384d, 356.7d), new(355.29d, 328d)), new(320d, 328d))
                .CurveTo((new(284.7d, 328d), new(256d, 356.7d)), new(256d, 392d))
                .CurveTo((new(256d, 485.33d), new(256d, 490.66d)), new(256d, 496d))
                .Build(),
            BezierPathBuilder<Coord2>.Start(new(528d, 16d))
                .CurveTo((new(450.66d, 16d), new(445.33d, 16d)), new(440d, 16d))
                .CurveTo((new(435.6d, 16d), new(432d, 19.6d)), new(432d, 24d))
                .CurveTo((new(432d, 117.33d), new(432d, 130.66d)), new(432d, 144d))
                .CurveTo((new(432d, 161.69d), new(446.29d, 176d)), new(464d, 176d))
                .CurveTo((new(506.67d, 176d), new(549.33d, 176d)), new(592d, 176d))
                .CurveTo((new(609.7d, 176d), new(624d, 161.69d)), new(624d, 144d))
                .CurveTo((new(624d, 66.66d), new(624d, 45.33d)), new(624d, 24d))
                .CurveTo((new(624d, 19.6d), new(620.4d, 16d)), new(616d, 16d))
                .Build()
        ];
        IBezierPath<Coord2>[] cutoutShape =
        [
            BezierPathBuilder<Coord2>.Start(new(384d, 352d))
                .CurveTo((new(384d, 394.68d), new(384d, 437.34d)), new(384d, 480d))
                .CurveTo((new(384d, 491.7d), new(387.1d, 502.6d)), new(392.6d, 512d))
                .CurveTo((new(475.08d, 512d), new(557.54d, 512d)), new(640d, 512d))
                .CurveTo((new(640d, 440.18d), new(640d, 368.39d)), new(640d, 296.6d))
                .CurveTo((new(640d, 288.39d), new(640d, 280.19d)), new(640d, 272d))
                .CurveTo((new(640d, 210.1d), new(589.9d, 160d)), new(528d, 160d))
                .CurveTo((new(466.09d, 160d), new(416d, 210.1d)), new(416d, 272d))
                .CurveTo((new(416d, 280.2d), new(416d, 288.4d)), new(416d, 296.6d))
                .CurveTo((new(396.89d, 307.6d), new(384d, 328.29d)), new(384d, 352d))
                .Build()
        ];

        var merged = GraphPath<Coord2, PathLabel>.FromMergedPaths(baseShape.Select(path => (path, new PathLabel(0))));
        var finalGraph = merged.Collide(
            GraphPath<Coord2, PathLabel>.FromMergedPaths(cutoutShape.Select(path => (path, new PathLabel(1)))), 0.1d);
        finalGraph.SetExteriorBySubtracting();
        finalGraph.HealExteriorGaps();

        var start = new Coord2(256d, 392d);
        var end = new Coord2(256d, 496d);
        Assert.Contains(finalGraph.AllEdges(), edge =>
            edge.StartPoint == start && edge.EndPoint == end && edge.Kind == GraphPathEdgeKind.Exterior);
    }
    [Fact]
    public void ThreeIrregularRectanglesWithTiedMinimumXMatchPinnedRustGraph()
    {
        static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
            => BezierPathBuilder<Coord2>.Start(new(left, bottom))
                .LineTo(new(left, top)).LineTo(new(right, top)).LineTo(new(right, bottom))
                .LineTo(new(left, bottom)).Build();

        var first = GraphPath<Coord2, int>.FromPath(Rectangle(0d, 4d, 6d, 0d), 10);
        var second = GraphPath<Coord2, int>.FromPath(Rectangle(0d, 6d, 4d, 1d), 20);
        var third = GraphPath<Coord2, int>.FromPath(Rectangle(0d, 5d, 5d, 2d), 30);
        var result = first.Collide(second, 0.01d).Collide(third, 0.01d);

        AssertGraphMatchesPinnedOracle(result,
            "graph-three-rect-tie-cluster-0.8.0.csv",
            "graph-three-rect-tie-cluster-0.8.0.csv");
    }
    [Theory]
    [InlineData(0, 1, 2, "012")]
    [InlineData(0, 2, 1, "021")]
    [InlineData(1, 0, 2, "102")]
    [InlineData(1, 2, 0, "120")]
    [InlineData(2, 0, 1, "201")]
    [InlineData(2, 1, 0, "210")]
    public void ThreeClosedTrianglePathsWithTiedCrossingsMatchPinnedRustGraph(
        int firstIndex, int secondIndex, int thirdIndex, string order)
    {
        static (Coord2 V, Coord2 N) Direction(int index) => index switch
        {
            0 => (new Coord2(1d, 0d), new Coord2(0d, 1d)),
            1 => (new Coord2(0.5d, 0.8660254037844386d), new Coord2(-0.8660254037844386d, 0.5d)),
            2 => (new Coord2(-0.5d, 0.8660254037844386d), new Coord2(-0.8660254037844386d, -0.5d)),
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };

        static BezierPath<Coord2> Triangle(int index)
        {
            var (v, n) = Direction(index);
            var start = new Coord2(-4d * v.X, -4d * v.Y);
            return BezierPathBuilder<Coord2>.Start(start)
                .LineTo(new Coord2(4d * v.X, 4d * v.Y))
                .LineTo(new Coord2(4d * n.X, 4d * n.Y))
                .LineTo(start)
                .Build();
        }

        var paths = new[] { Triangle(0), Triangle(1), Triangle(2) };
        var labels = new[] { 11, 22, 33 };
        var graph = GraphPath<Coord2, int>.FromPath(paths[firstIndex], labels[firstIndex])
            .Collide(GraphPath<Coord2, int>.FromPath(paths[secondIndex], labels[secondIndex]), 0.01d)
            .Collide(GraphPath<Coord2, int>.FromPath(paths[thirdIndex], labels[thirdIndex]), 0.01d);

        AssertGraphMatchesPinnedOracle(graph,
            $"graph-three-triangle-tie-{order}-0.8.0-windows.csv",
            $"graph-three-triangle-tie-{order}-0.8.0-linux.csv");
    }

    public static IEnumerable<object[]> FourTriangleTieOrders
        => from first in Enumerable.Range(0, 4)
           from second in Enumerable.Range(0, 4).Where(index => index != first)
           from third in Enumerable.Range(0, 4).Where(index => index != first && index != second)
           let fourth = 6 - first - second - third
           select new object[] { first, second, third, fourth, $"{first}{second}{third}{fourth}" };

    [Theory]
    [MemberData(nameof(FourTriangleTieOrders))]
    public void FourClosedTrianglePathsWithConcurrentTiedCrossingsMatchPinnedRustGraph(
        int firstIndex, int secondIndex, int thirdIndex, int fourthIndex, string order)
    {
        static (Coord2 V, Coord2 N) Direction(int index) => index switch
        {
            0 => (new Coord2(1d, 0d), new Coord2(0d, 1d)),
            1 => (new Coord2(0.7071067811865476d, 0.7071067811865476d),
                new Coord2(-0.7071067811865476d, 0.7071067811865476d)),
            2 => (new Coord2(0d, 1d), new Coord2(-1d, 0d)),
            3 => (new Coord2(-0.7071067811865476d, 0.7071067811865476d),
                new Coord2(-0.7071067811865476d, -0.7071067811865476d)),
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };

        static BezierPath<Coord2> Triangle(int index)
        {
            var (v, n) = Direction(index);
            var start = new Coord2(-4d * v.X, -4d * v.Y);
            return BezierPathBuilder<Coord2>.Start(start)
                .LineTo(new Coord2(4d * v.X, 4d * v.Y))
                .LineTo(new Coord2(4d * n.X, 4d * n.Y))
                .LineTo(start)
                .Build();
        }

        var paths = Enumerable.Range(0, 4).Select(Triangle).ToArray();
        var labels = new[] { 11, 22, 33, 44 };
        var graph = GraphPath<Coord2, int>.FromPath(paths[firstIndex], labels[firstIndex])
            .Collide(GraphPath<Coord2, int>.FromPath(paths[secondIndex], labels[secondIndex]), 0.01d)
            .Collide(GraphPath<Coord2, int>.FromPath(paths[thirdIndex], labels[thirdIndex]), 0.01d)
            .Collide(GraphPath<Coord2, int>.FromPath(paths[fourthIndex], labels[fourthIndex]), 0.01d);

        var windowsFixture = $"graph-four-triangle-tie-{order}-0.8.0-windows.csv";
        var linuxFixture = order == "3012"
            ? $"graph-four-triangle-tie-{order}-0.8.0-linux.csv"
            : windowsFixture;
        AssertGraphMatchesPinnedOracle(graph, windowsFixture, linuxFixture);
    }

    [Theory]
    [InlineData("01234")]
    [InlineData("43210")]
    [InlineData("02413")]
    [InlineData("31420")]
    public void FiveClosedTrianglePathsWithConcurrentTiedCrossingsMatchPinnedRustGraph(string order)
    {
        static (Coord2 V, Coord2 N) Direction(int index) => index switch
        {
            0 => (new Coord2(1d, 0d), new Coord2(0d, 1d)),
            1 => (new Coord2(0.8090169943749475d, 0.5877852522924731d),
                new Coord2(-0.5877852522924731d, 0.8090169943749475d)),
            2 => (new Coord2(0.30901699437494745d, 0.9510565162951535d),
                new Coord2(-0.9510565162951535d, 0.30901699437494745d)),
            3 => (new Coord2(-0.30901699437494734d, 0.9510565162951536d),
                new Coord2(-0.9510565162951536d, -0.30901699437494734d)),
            4 => (new Coord2(-0.8090169943749473d, 0.5877852522924732d),
                new Coord2(-0.5877852522924732d, -0.8090169943749473d)),
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };

        static BezierPath<Coord2> Triangle(int index)
        {
            var (v, n) = Direction(index);
            var start = new Coord2(-4d * v.X, -4d * v.Y);
            return BezierPathBuilder<Coord2>.Start(start)
                .LineTo(new Coord2(4d * v.X, 4d * v.Y))
                .LineTo(new Coord2(4d * n.X, 4d * n.Y))
                .LineTo(start)
                .Build();
        }

        var pathOrder = order.Select(value => value - '0').ToArray();
        Assert.Equal(5, pathOrder.Length);
        Assert.Equal(5, pathOrder.Distinct().Count());
        var paths = Enumerable.Range(0, 5).Select(Triangle).ToArray();
        var labels = new[] { 11, 22, 33, 44, 55 };
        var graph = GraphPath<Coord2, int>.FromPath(paths[pathOrder[0]], labels[pathOrder[0]]);
        foreach (var index in pathOrder.Skip(1))
            graph = graph.Collide(GraphPath<Coord2, int>.FromPath(paths[index], labels[index]), 0.01d);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"graph-five-triangle-tie-{order}-0.8.0.csv"));
        var graphWithoutKinds = fixture.Select(line => line.StartsWith("edge,", StringComparison.Ordinal)
            ? string.Join(',', line.Split(',').Take(8))
            : line).ToArray();
        AssertGraphMatchesPinnedOracleLines(graph, graphWithoutKinds);

        var expectedKinds = fixture.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[8]).ToArray());
        foreach (var (pointIndex, kinds) in expectedKinds)
            Assert.Equal(kinds, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Kind.ToString()));
    }

    [Theory]
    [InlineData("012345")]
    [InlineData("543210")]
    [InlineData("024531")]
    public void SixClosedTrianglePathsWithConcurrentTiedCrossingsMatchPinnedRustGraph(string order)
    {
        static (Coord2 V, Coord2 N) Direction(int index) => index switch
        {
            0 => (new Coord2(1d, 0d), new Coord2(0d, 1d)),
            1 => (new Coord2(0.8660254037844387d, 0.5d),
                new Coord2(-0.5d, 0.8660254037844387d)),
            2 => (new Coord2(0.5d, 0.8660254037844386d),
                new Coord2(-0.8660254037844386d, 0.5d)),
            3 => (new Coord2(0d, 1d), new Coord2(-1d, 0d)),
            4 => (new Coord2(-0.5d, 0.8660254037844387d),
                new Coord2(-0.8660254037844387d, -0.5d)),
            5 => (new Coord2(-0.8660254037844386d, 0.5d),
                new Coord2(-0.5d, -0.8660254037844386d)),
            _ => throw new ArgumentOutOfRangeException(nameof(index)),
        };

        static BezierPath<Coord2> Triangle(int index)
        {
            var (v, n) = Direction(index);
            var start = new Coord2(-4d * v.X, -4d * v.Y);
            return BezierPathBuilder<Coord2>.Start(start)
                .LineTo(new Coord2(4d * v.X, 4d * v.Y))
                .LineTo(new Coord2(4d * n.X, 4d * n.Y))
                .LineTo(start)
                .Build();
        }

        var pathOrder = order.Select(value => value - '0').ToArray();
        Assert.Equal(6, pathOrder.Length);
        Assert.Equal(6, pathOrder.Distinct().Count());
        var paths = Enumerable.Range(0, 6).Select(Triangle).ToArray();
        var labels = new[] { 11, 22, 33, 44, 55, 66 };
        var graph = GraphPath<Coord2, int>.FromPath(paths[pathOrder[0]], labels[pathOrder[0]]);
        foreach (var index in pathOrder.Skip(1))
            graph = graph.Collide(GraphPath<Coord2, int>.FromPath(paths[index], labels[index]), 0.01d);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"graph-six-triangle-tie-{order}-0.8.0.csv"));
        var graphWithoutKinds = fixture.Select(line => line.StartsWith("edge,", StringComparison.Ordinal)
            ? string.Join(',', line.Split(',').Take(8))
            : line).ToArray();
        AssertGraphMatchesPinnedOracleLines(graph, graphWithoutKinds);

        var expectedKinds = fixture.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[8]).ToArray());
        foreach (var (pointIndex, kinds) in expectedKinds)
            Assert.Equal(kinds, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Kind.ToString()));
    }

    [Fact]
    public void ThreeDistinctPathsMeetingAtOneInteriorPointMatchPinnedRustGraph()
    {
        static BezierPath<Coord2> Line(Coord2 start, Coord2 end)
            => BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();

        var horizontal = GraphPath<Coord2, int>.FromPath(Line(new(-4d, 0d), new(4d, 0d)), 11);
        var vertical = GraphPath<Coord2, int>.FromPath(Line(new(0d, -4d), new(0d, 4d)), 22);
        var diagonal = GraphPath<Coord2, int>.FromPath(Line(new(-4d, -4d), new(4d, 4d)), 33);
        var graph = horizontal.Collide(vertical, 0.01d).Collide(diagonal, 0.01d);

        Assert.Equal((nuint)11, graph.NumPoints);
        Assert.Equal(12, graph.AllEdgeRefs().Count());
        var junctionIndices = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Where(index => graph.PointPosition((nuint)index).DistanceTo(new Coord2(0d, 0d)) < 1e-9d)
            .ToArray();
        Assert.Equal(5, junctionIndices.Length);
        Assert.Equal(6, junctionIndices.Sum(index => graph.EdgeRefsForPoint((nuint)index).Count()));
        AssertGraphMatchesPinnedOracle(graph,
            "graph-three-way-junction-0.8.0.csv",
            "graph-three-way-junction-0.8.0.csv");
    }

    [Fact]
    public void EdgeCollisionCountIsStableAlongEachSquareEdge()
    {
        var graph = GraphPath<Coord2, PathLabel>.FromPath(Square(), new PathLabel(0));

        foreach (var edge in graph.AllEdgeRefs())
        {
            var counts = new[] { 0.1d, 0.5d, 0.9d }
                .Select(t => graph.EdgeCollisionCount(edge, t))
                .ToArray();

            Assert.All(counts, count => Assert.NotNull(count));
            Assert.All(counts, count => Assert.Equal(counts[0], count));
        }
    }

    [Fact]
    public void EdgeCollisionCountStaysConsistentNearConvergingCurves()
    {
        var rectanglePath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var rectangle = GraphPath<Coord2, PathLabel>.FromPath(rectanglePath, new PathLabel(0));
        var curvedShapePath = BezierPathBuilder<Coord2>.Start(new(-3d, 0.9d))
            .CurveTo((new(1d, 0.9d), new(2d, 1d)), new(5d, 0.9d))
            .LineTo(new(5d, 5d))
            .CurveTo((new(2d, 5d), new(1d, 4.9d)), new(-3d, 5d))
            .LineTo(new(1d, 1d))
            .Build();
        var graph = rectangle.Collide(
            GraphPath<Coord2, PathLabel>.FromPath(curvedShapePath, new PathLabel(1)), 0.01d);

        Assert.Equal((nuint)10, graph.NumPoints);
        var expectedByEdge = new Dictionary<GraphEdgeRef, long>();
        foreach (var edge in graph.AllEdgeRefs())
        {
            // The Rust test seeds its expected count from t=0.5 with unwrap().
            expectedByEdge[edge] = Assert.IsType<long>(graph.EdgeCollisionCount(edge, 0.5d));
        }

        foreach (var t in new[] { 0.1d, 0.9d, 0.01d, 0.99d, 0.001d, 0.999d })
        foreach (var edge in graph.AllEdgeRefs())
        {
            var actual = graph.EdgeCollisionCount(edge, t);
            if (actual is long count) Assert.Equal(expectedByEdge[edge], count);
        }

        Assert.Equal(graph.AllEdgeRefs().Count(), expectedByEdge.Count);
    }

    [Fact]
    public void ExteriorPathsExtractsOneMarkedRectangle()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);
        graph.SetEdgeKindConnected(graph.AllEdgeRefs()[0], GraphPathEdgeKind.Exterior);

        var extracted = graph.ExteriorPaths();

        Assert.Single(extracted);
        AssertPathStarts(extracted[0], new Coord2(1d, 1d), new Coord2(1d, 5d),
            new Coord2(5d, 5d), new Coord2(5d, 1d));
    }

    [Fact]
    public void ExteriorPathsExtractsDisjointLoopsFromLeftToRight()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(11d, 1d))
            .LineTo(new(11d, 5d)).LineTo(new(15d, 5d)).LineTo(new(15d, 1d)).LineTo(new(11d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 0)
            .Merge(GraphPath<Coord2, int>.FromPath(secondPath, 1));
        graph.SetEdgeKindConnected(graph.AllEdgeRefs()[0], GraphPathEdgeKind.Exterior);
        graph.SetEdgeKindConnected(graph.AllEdgeRefs()[4], GraphPathEdgeKind.Exterior);

        var extracted = graph.ExteriorPaths();

        Assert.Equal(2, extracted.Count);
        AssertPathStarts(extracted[0], new Coord2(1d, 1d), new Coord2(1d, 5d),
            new Coord2(5d, 5d), new Coord2(5d, 1d));
        AssertPathStarts(extracted[1], new Coord2(11d, 5d), new Coord2(15d, 5d),
            new Coord2(15d, 1d), new Coord2(11d, 1d));
        Assert.True(extracted.All(path => path.ToCurves().Last().EndPoint.DistanceTo(path.StartPoint) < 0.001d));
    }

    [Fact]
    public void NonCollinearCubicOverlapParameterMatrixMatchesPinnedRustGraphs()
    {
        var fixture = "graph-cubic-overlap-parameter-matrix-0.8.0.csv";
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture)))
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(8, records.Count);
        var basePath = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();

        foreach (var record in records)
        {
            Assert.Equal(6, record.Header.Length);
            var startT = double.Parse(record.Header[2], System.Globalization.CultureInfo.InvariantCulture);
            var endT = double.Parse(record.Header[3], System.Globalization.CultureInfo.InvariantCulture);
            var delta = endT - startT;
            var startY = startT * startT * startT;
            var control1Y = startY + delta * startT * startT;
            var endY = endT * endT * endT;
            var control2Y = endY - delta * endT * endT;
            var extension = BezierPathBuilder<Coord2>.Start(new(startT, startY))
                .CurveTo((new(startT + delta / 3d, control1Y),
                    new(startT + 2d * delta / 3d, control2Y)), new(endT, endY))
                .LineTo(new(2d, 5d)).LineTo(new(-2d, 5d)).LineTo(new(startT, startY)).Build();
            var graph = GraphPath<Coord2, int>.FromPath(basePath, 0)
                .Collide(GraphPath<Coord2, int>.FromPath(extension, 1), 0.01d);

            var graphLines = new[] { $"counts,{record.Header[4]},{record.Header[5]}" }
                .Concat(record.Body).ToArray();
            AssertGraphMatchesPinnedOracleLines(graph, graphLines);
        }
    }

    [Fact]
    public void NonCollinearParabolaOverlapParameterMatrixMatchesPinnedRustGraphs()
    {
        var fixture = "graph-cubic-parabola-overlap-0.8.0.csv";
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture)))
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(8, records.Count);
        var basePath = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 1d / 3d)), new(1d, 1d))
            .LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();

        static double CurveY(double t) => t * t;
        static double CurveDerivativeY(double t) => 2d * t;

        foreach (var record in records)
        {
            Assert.Equal(6, record.Header.Length);
            var startT = double.Parse(record.Header[2], System.Globalization.CultureInfo.InvariantCulture);
            var endT = double.Parse(record.Header[3], System.Globalization.CultureInfo.InvariantCulture);
            var delta = endT - startT;
            var startY = CurveY(startT);
            var endY = CurveY(endT);
            var control1Y = startY + delta / 3d * CurveDerivativeY(startT);
            var control2Y = endY - delta / 3d * CurveDerivativeY(endT);
            var extension = BezierPathBuilder<Coord2>.Start(new(startT, startY))
                .CurveTo((new(startT + delta / 3d, control1Y),
                    new(startT + 2d * delta / 3d, control2Y)), new(endT, endY))
                .LineTo(new(2d, 5d)).LineTo(new(-2d, 5d)).LineTo(new(startT, startY)).Build();
            var graph = GraphPath<Coord2, int>.FromPath(basePath, 0)
                .Collide(GraphPath<Coord2, int>.FromPath(extension, 1), 0.01d);

            var graphLines = new[] { $"counts,{record.Header[4]},{record.Header[5]}" }
                .Concat(record.Body).ToArray();
            AssertGraphMatchesPinnedOracleLines(graph, graphLines);
        }
    }
    [Fact]
    public void NonCollinearInflectionCubicOverlapParameterMatrixMatchesPinnedRustGraphs()
    {
        var fixture = "graph-cubic-inflection-overlap-0.8.0.csv";
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture)))
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(8, records.Count);
        var basePath = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, -1d / 3d), new(2d / 3d, -2d / 3d)), new(1d, 0d))
            .LineTo(new(1d, 1d)).LineTo(new(0d, 1d)).LineTo(new(0d, 0d)).Build();

        static double CurveY(double t) => t * t * t - t;
        static double CurveDerivativeY(double t) => 3d * t * t - 1d;

        foreach (var record in records)
        {
            Assert.Equal(6, record.Header.Length);
            var startT = double.Parse(record.Header[2], System.Globalization.CultureInfo.InvariantCulture);
            var endT = double.Parse(record.Header[3], System.Globalization.CultureInfo.InvariantCulture);
            var delta = endT - startT;
            var startY = CurveY(startT);
            var endY = CurveY(endT);
            var control1Y = startY + delta / 3d * CurveDerivativeY(startT);
            var control2Y = endY - delta / 3d * CurveDerivativeY(endT);
            var extension = BezierPathBuilder<Coord2>.Start(new(startT, startY))
                .CurveTo((new(startT + delta / 3d, control1Y),
                    new(startT + 2d * delta / 3d, control2Y)), new(endT, endY))
                .LineTo(new(2d, 5d)).LineTo(new(-2d, 5d)).LineTo(new(startT, startY)).Build();
            var graph = GraphPath<Coord2, int>.FromPath(basePath, 0)
                .Collide(GraphPath<Coord2, int>.FromPath(extension, 1), 0.01d);

            var graphLines = new[] { $"counts,{record.Header[4]},{record.Header[5]}" }
                .Concat(record.Body).ToArray();
            AssertGraphMatchesPinnedOracleLines(graph, graphLines);
        }
    }

    [Fact]
    public void SeededCubicLoopCollisionMatrixMatchesPinnedRustGraphs()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "graphpath-cubic-matrix-0.8.0-windows.csv"
            : "graphpath-cubic-matrix-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(48, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(14, record.Header.Length);
            var values = record.Header.Skip(2).Take(10)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var firstPath = CubicLoop(values[0], values[1], values[2], values[3], values[4]);
            var secondPath = CubicLoop(values[5], values[6], values[7], values[8], values[9]);
            if (record.Header[12] == "1") firstPath = firstPath.Reversed();
            if (record.Header[13] == "1") secondPath = secondPath.Reversed();
            var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
                .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray());
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));

            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(record.Header[1], followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(int.Parse(followingRows[edgeIndex][3], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
            }
        }

        static BezierPath<Coord2> CubicLoop(double x, double y, double width, double height, double depth)
            => BezierPathBuilder<Coord2>.Start(new(x, y))
                .CurveTo((new(x + width / 3d, y + height), new(x + 2d * width / 3d, y + height)),
                    new(x + width, y))
                .LineTo(new(x + width, y - depth)).LineTo(new(x, y - depth)).LineTo(new(x, y)).Build();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs(bool reverseOperands)
    {
        var fixtureName = reverseOperands && OperatingSystem.IsLinux()
            ? "graphpath-irregular-cubic-matrix-0.8.0-reverse-linux.csv"
            : reverseOperands
                ? "graphpath-irregular-cubic-matrix-0.8.0-reverse-windows.csv"
                : OperatingSystem.IsWindows()
                    ? "graphpath-irregular-cubic-matrix-0.8.0-windows.csv"
                    : "graphpath-irregular-cubic-matrix-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(240, records.Count);
        Assert.Equal(Enumerable.Range(0, 240).Select(caseId => caseId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            records.Select(record => record.Header[1]));
        foreach (var record in records)
        {
            Assert.Equal(80, record.Header.Length);
            var values = record.Header.Skip(4)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(76, values.Length);
            var firstPath = BuildIrregularLoop(values, 0);
            var secondPath = BuildIrregularLoop(values, 38);
            if (record.Header[2] == "1") firstPath = firstPath.Reversed();
            if (record.Header[3] == "1") secondPath = secondPath.Reversed();
            var graph = reverseOperands
                ? GraphPath<Coord2, int>.FromPath(secondPath, 2)
                    .Collide(GraphPath<Coord2, int>.FromPath(firstPath, 1), 0.01d)
                : GraphPath<Coord2, int>.FromPath(firstPath, 1)
                    .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray());
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));

            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(record.Header[1], followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(int.Parse(followingRows[edgeIndex][3], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
            }
        }

        static BezierPath<Coord2> BuildIrregularLoop(double[] values, int offset)
        {
            var builder = BezierPathBuilder<Coord2>.Start(new(values[offset], values[offset + 1]));
            for (var segment = 0; segment < 6; segment++)
            {
                var index = offset + 2 + segment * 6;
                builder = builder.CurveTo(
                    (new(values[index], values[index + 1]), new(values[index + 2], values[index + 3])),
                    new(values[index + 4], values[index + 5]));
            }
            return builder.Build();
        }
    }
    [Fact]
    public void AffineCircleCollisionCasesMatchPinnedRustGraphs()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            OperatingSystem.IsWindows()
                ? "graphpath-affine-circle-0.8.0-windows.csv"
                : "graphpath-affine-circle-0.8.0-linux.csv"));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(4, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(6, record.Header.Length);
            var values = record.Header.Skip(2)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var scale = values[0];
            var offsetX = values[1];
            var offsetY = values[2];
            var accuracy = values[3];
            var firstPath = Circle(offsetX, offsetY, 10d * scale);
            var secondPath = Circle(offsetX + 12d * scale, offsetY, 10d * scale);
            var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
                .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), accuracy);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            var translationUlp = Math.Max(
                Math.Abs(Math.BitIncrement(offsetX) - offsetX),
                Math.Abs(Math.BitIncrement(offsetY) - offsetY));
            var tolerance = Math.Max(2e-8d * scale, 16d * translationUlp);
            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray(), tolerance);
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));
            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(record.Header[1], followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(int.Parse(followingRows[edgeIndex][3], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
            }
        }
    }
    [Fact]
    public void AffineIrregularCubicCollisionCasesMatchPinnedRustGraphs()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            OperatingSystem.IsWindows()
                ? "graphpath-affine-irregular-cubic-0.8.0-windows.csv"
                : "graphpath-affine-irregular-cubic-0.8.0-linux.csv"));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(24, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(84, record.Header.Length);
            var values = record.Header.Skip(8)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(76, values.Length);
            var scale = double.Parse(record.Header[2], System.Globalization.CultureInfo.InvariantCulture);
            var offsetX = double.Parse(record.Header[3], System.Globalization.CultureInfo.InvariantCulture);
            var offsetY = double.Parse(record.Header[4], System.Globalization.CultureInfo.InvariantCulture);
            var accuracy = double.Parse(record.Header[5], System.Globalization.CultureInfo.InvariantCulture);
            var firstPath = BuildLoop(values, 0, scale, offsetX, offsetY);
            var secondPath = BuildLoop(values, 38, scale, offsetX, offsetY);
            if (record.Header[6] == "1") firstPath = firstPath.Reversed();
            if (record.Header[7] == "1") secondPath = secondPath.Reversed();
            var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
                .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), accuracy);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            var translationUlp = Math.Max(
                Math.Abs(Math.BitIncrement(offsetX) - offsetX),
                Math.Abs(Math.BitIncrement(offsetY) - offsetY));
            var tolerance = Math.Max(2e-8d * scale, 16d * translationUlp);
            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray(), tolerance);
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));
            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(record.Header[1], followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(int.Parse(followingRows[edgeIndex][3], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
            }
        }

        static BezierPath<Coord2> BuildLoop(double[] values, int offset, double scale, double offsetX, double offsetY)
        {
            static Coord2 Transform(double x, double y, double scale, double offsetX, double offsetY)
                => new(x * scale + offsetX, y * scale + offsetY);

            var builder = BezierPathBuilder<Coord2>.Start(
                Transform(values[offset], values[offset + 1], scale, offsetX, offsetY));
            for (var segment = 0; segment < 6; segment++)
            {
                var index = offset + 2 + segment * 6;
                builder = builder.CurveTo(
                    (Transform(values[index], values[index + 1], scale, offsetX, offsetY),
                        Transform(values[index + 2], values[index + 3], scale, offsetX, offsetY)),
                    Transform(values[index + 4], values[index + 5], scale, offsetX, offsetY));
            }
            return builder.Build();
        }
    }

    [Fact]
    public void SeededRectangleCollisionMatrixMatchesPinnedRustGraphs()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "graphpath-rectangle-matrix-0.8.0-windows.csv"
            : "graphpath-rectangle-matrix-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(48, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(12, record.Header.Length);
            var values = record.Header.Skip(2).Take(8)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var reverseFirst = record.Header[10] == "1";
            var reverseSecond = record.Header[11] == "1";
            var firstPath = Rectangle(values[0], values[1], values[2], values[3], reverseFirst);
            var secondPath = Rectangle(values[4], values[5], values[6], values[7], reverseSecond);
            var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
                .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray());
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));

            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = record.Body.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(record.Header[1], followingRows[edgeIndex][1]);
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture));
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
                if (followingRows[edgeIndex][3] == "none")
                    Assert.Equal(-1, actualFollowing);
                else
                    Assert.Equal(int.Parse(followingRows[edgeIndex][3], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
            }
        }

        static BezierPath<Coord2> Rectangle(double x, double y, double width, double height, bool reverse)
        {
            var points = reverse
                ? new[] { new Coord2(x, y), new Coord2(x, y + height), new Coord2(x + width, y + height),
                    new Coord2(x + width, y), new Coord2(x, y) }
                : new[] { new Coord2(x, y), new Coord2(x + width, y), new Coord2(x + width, y + height),
                    new Coord2(x, y + height), new Coord2(x, y) };
            var builder = BezierPathBuilder<Coord2>.Start(points[0]);
            foreach (var point in points.Skip(1)) builder = builder.LineTo(point);
            return builder.Build();
        }
    }

    [Fact]
    public void SeededCircleCollisionMatrixMatchesPinnedRustGraphs()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "graphpath-circle-matrix-0.8.0-windows.csv"
            : "graphpath-circle-matrix-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var records = new List<(string[] Header, List<string> Body)>();
        foreach (var line in fixture)
        {
            if (line.StartsWith("case,", StringComparison.Ordinal))
                records.Add((line.Split(','), []));
            else
            {
                Assert.NotEmpty(records);
                records[^1].Body.Add(line);
            }
        }

        Assert.Equal(48, records.Count);
        foreach (var record in records)
        {
            Assert.Equal(10, record.Header.Length);
            var values = record.Header.Skip(2).Take(6)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var firstPath = Circle(values[0], values[1], values[2]);
            var secondPath = Circle(values[3], values[4], values[5]);
            if (record.Header[8] == "1") firstPath = firstPath.Reversed();
            if (record.Header[9] == "1") secondPath = secondPath.Reversed();
            var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
                .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

            var counts = record.Body.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
            var graphLines = new List<string> { $"counts,{counts[2]},{counts[3]}" };
            foreach (var line in record.Body.Where(line => line.StartsWith("point,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"point,{fields[2]},{fields[3]},{fields[4]}");
            }
            foreach (var line in record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal)))
            {
                var fields = line.Split(',');
                graphLines.Add($"edge,{string.Join(',', fields.Skip(2).Take(7))}");
            }

            AssertGraphMatchesPinnedOracleLines(graph, graphLines.ToArray());
            var expectedKinds = record.Body.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(','))
                .GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.Select(fields => fields[9]).ToArray());
            foreach (var (startPoint, kinds) in expectedKinds)
                Assert.Equal(kinds, graph.EdgesForPoint((nuint)startPoint).Select(edge => edge.Kind.ToString()));
        }
    }

    [Theory]
    [InlineData(false, "graphpath-cubic-line-tangent-0.8.0.csv")]
    [InlineData(true, "graphpath-cubic-line-tangent-reversed-0.8.0.csv")]
    public void CubicLineApexTangencyMatchesPinnedRustGraph(bool reverse, string fixtureName)
    {
        var arch = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(0d, 10d), new(10d, 10d)), new(10d, 0d))
            .LineTo(new(0d, 0d)).Build();
        var rectangle = BezierPathBuilder<Coord2>.Start(new(4d, 7.5d))
            .LineTo(new(6d, 7.5d)).LineTo(new(6d, 8.5d))
            .LineTo(new(4d, 8.5d)).LineTo(new(4d, 7.5d)).Build();
        var archGraph = GraphPath<Coord2, int>.FromPath(arch, 1);
        var rectangleGraph = GraphPath<Coord2, int>.FromPath(rectangle, 2);
        var graph = reverse
            ? rectangleGraph.Collide(archGraph, 0.01d)
            : archGraph.Collide(rectangleGraph, 0.01d);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var graphWithoutKinds = fixture.Select(line => line.StartsWith("edge,", StringComparison.Ordinal)
            ? string.Join(',', line.Split(',').Take(8))
            : line).ToArray();
        AssertGraphMatchesPinnedOracleLines(graph, graphWithoutKinds);

        var expectedKinds = fixture.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[8]).ToArray());
        foreach (var (pointIndex, kinds) in expectedKinds)
            Assert.Equal(kinds, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Kind.ToString()));
    }

    [Theory]
    [InlineData(false, "graphpath-cubic-line-crossing-0.8.0.csv")]
    [InlineData(true, "graphpath-cubic-line-crossing-reversed-0.8.0.csv")]
    public void CubicLineCrossingMatchesPinnedRustGraphAndClipParameters(bool reverse, string fixtureName)
    {
        var arch = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(0d, 10d), new(10d, 10d)), new(10d, 0d)).Build();
        var line = BezierPathBuilder<Coord2>.Start(new(-1d, 5d)).LineTo(new(11d, 5d)).Build();
        var archCurve = arch.ToCurves().Single();
        var lineCurve = line.ToCurves().Single();
        var clips = reverse
            ? BezierAlgorithms.CurveIntersectsCurveClip(lineCurve, archCurve, 0.01d)
            : BezierAlgorithms.CurveIntersectsCurveClip(archCurve, lineCurve, 0.01d);
        var archGraph = GraphPath<Coord2, int>.FromPath(arch, 1);
        var lineGraph = GraphPath<Coord2, int>.FromPath(line, 2);
        var graph = reverse ? lineGraph.Collide(archGraph, 0.01d) : archGraph.Collide(lineGraph, 0.01d);

        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var expectedHits = lines.Where(row => row.StartsWith("hit,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(expectedHits.Length, clips.Count);
        for (var index = 0; index < clips.Count; index++)
        {
            var expected = expectedHits[index];
            Assert.Equal(index, int.Parse(expected[1], System.Globalization.CultureInfo.InvariantCulture));
            Assert.InRange(Math.Abs(clips[index].FirstT - double.Parse(expected[2], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            Assert.InRange(Math.Abs(clips[index].SecondT - double.Parse(expected[3], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
        }

        var graphWithoutKinds = lines.Where(row => !row.StartsWith("hit,", StringComparison.Ordinal)
                && !row.StartsWith("following,", StringComparison.Ordinal))
            .Select(row => row.StartsWith("edge,", StringComparison.Ordinal)
                ? string.Join(',', row.Split(',').Take(8))
                : row).ToArray();
        AssertGraphMatchesPinnedOracleLines(graph, graphWithoutKinds);
        var expectedKinds = lines.Where(row => row.StartsWith("edge,", StringComparison.Ordinal))
            .Select(row => row.Split(','))
            .GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[8]).ToArray());
        foreach (var (pointIndex, kinds) in expectedKinds)
            Assert.Equal(kinds, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Kind.ToString()));

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = lines.Where(row => row.StartsWith("following,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][1], System.Globalization.CultureInfo.InvariantCulture));
            var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef(edgeRefs[edgeIndex]));
            if (followingRows[edgeIndex][2] == "none")
                Assert.Equal(-1, actualFollowing);
            else
                Assert.Equal(int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture), actualFollowing);
        }
    }

    [Theory]
    [InlineData(false, "graphpath-cubic-cubic-tangent-0.8.0.csv")]
    [InlineData(true, "graphpath-cubic-cubic-tangent-reversed-0.8.0.csv")]
    public void CubicCubicApexTangencyMatchesPinnedRustGraph(bool reverse, string fixtureName)
    {
        var upper = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(0d, 10d), new(10d, 10d)), new(10d, 0d))
            .LineTo(new(0d, 0d)).Build();
        var lower = BezierPathBuilder<Coord2>.Start(new(0d, 15d))
            .LineTo(new(10d, 15d))
            .CurveTo((new(10d, 5d), new(0d, 5d)), new(0d, 15d)).Build();
        var upperGraph = GraphPath<Coord2, int>.FromPath(upper, 1);
        var lowerGraph = GraphPath<Coord2, int>.FromPath(lower, 2);
        var graph = reverse
            ? lowerGraph.Collide(upperGraph, 0.01d)
            : upperGraph.Collide(lowerGraph, 0.01d);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var graphWithoutKinds = fixture.Select(line => line.StartsWith("edge,", StringComparison.Ordinal)
            ? string.Join(',', line.Split(',').Take(8))
            : line).ToArray();
        AssertGraphMatchesPinnedOracleLines(graph, graphWithoutKinds);
        Assert.Equal((nuint)4, graph.NumPoints);
        Assert.Equal(4, graph.AllEdgeRefs().Count);

        var expectedKinds = fixture.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[8]).ToArray());
        foreach (var (pointIndex, kinds) in expectedKinds)
            Assert.Equal(kinds, graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Kind.ToString()));

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = fixture.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][1], System.Globalization.CultureInfo.InvariantCulture));
            var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            var actualIndex = Array.IndexOf(edgeRefs, following);
            if (followingRows[edgeIndex][2] == "none")
                Assert.Equal(-1, actualIndex);
            else
                Assert.Equal(int.Parse(followingRows[edgeIndex][2], System.Globalization.CultureInfo.InvariantCulture), actualIndex);
        }
    }
    private static void AssertPathStarts(BezierPath<Coord2> path, params Coord2[] expected)
    {
        var actual = path.ToCurves().Select(curve => curve.StartPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        var matches = Enumerable.Range(0, actual.Length).Any(offset =>
            Enumerable.Range(0, actual.Length).All(index =>
                actual[(offset + index) % actual.Length] == expected[index])
            || Enumerable.Range(0, actual.Length).All(index =>
                actual[(offset - index + actual.Length) % actual.Length] == expected[index]));
        Assert.True(matches, $"Expected loop vertices [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }

    [Fact]
    public void SelfCollideDoesNotChangeGraphCountsWhenRepeatedOnPinnedConcavePath()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        graph.SelfCollide(0.1d);
        var pointCount = graph.NumPoints;
        var edgeCount = graph.AllEdges().Count();

        graph.SelfCollide(0.1d);

        Assert.Equal(pointCount, graph.NumPoints);
        Assert.Equal(edgeCount, graph.AllEdges().Count());
    }

    private static void AssertGraphMatchesPinnedOracle(GraphPath<Coord2, int> result,
        string windowsFixture, string linuxFixture)
    {
        var fixture = OperatingSystem.IsWindows() ? windowsFixture : linuxFixture;
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        AssertGraphMatchesPinnedOracleLines(result, lines);
    }

    private static void AssertGraphMatchesPinnedOracleLines(GraphPath<Coord2, int> result, string[] lines, double coordinateTolerance = 1e-6d)
    {
        var counts = lines[0].Split(',');
        Assert.Equal(3, counts.Length);
        Assert.Equal((nuint)int.Parse(counts[1]), result.NumPoints);
        var expectedEdgeCount = int.Parse(counts[2]);
        var actualEdgeCount = result.AllEdgeRefs().Count();
        Assert.True(expectedEdgeCount == actualEdgeCount,
            $"Expected {expectedEdgeCount} graph edges, found {actualEdgeCount}:{Environment.NewLine}" +
            string.Join(Environment.NewLine, result.AllEdges().Select(edge =>
                $"{edge.StartPointIndex}->{edge.EndPointIndex} label={edge.Label} controls={edge.ControlPoints}")));

        var points = lines.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(result.NumPoints, (nuint)points.Length);
        var pointMismatches = new List<string>();
        for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
        {
            var fields = points[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1]));
            var expected = fields.Skip(2).Select(value => double.Parse(value,
                System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actual = result.PointPosition((nuint)pointIndex);
            if (Math.Abs(actual.X - expected[0]) > coordinateTolerance) pointMismatches.Add($"Point {pointIndex} X: expected {expected[0]:R}, got {actual.X:R}.");
            if (Math.Abs(actual.Y - expected[1]) > coordinateTolerance) pointMismatches.Add($"Point {pointIndex} Y: expected {expected[1]:R}, got {actual.Y:R}.");
        }


        var outputMismatches = pointMismatches;

        var expectedEdges = lines.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1]))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < checked((int)result.NumPoints); pointIndex++)
        {
            var actualEdges = result.EdgesForPoint((nuint)pointIndex).ToArray();
            var rows = expectedEdges.TryGetValue(pointIndex, out var expectedForPoint) ? expectedForPoint : [];
            Assert.Equal(rows.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < rows.Length; edgeIndex++)
            {
                var fields = rows[edgeIndex];
                Assert.Equal(8, fields.Length);
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1]), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2]), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3]), edge.Label);
                var expected = fields.Skip(4).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var controls = edge.ControlPoints;
                var actual = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, coordinateTolerance);
            }
        }
        Assert.True(outputMismatches.Count == 0, string.Join(Environment.NewLine, outputMismatches));
    }
}
