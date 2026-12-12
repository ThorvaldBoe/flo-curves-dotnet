using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;
using System.Reflection;

namespace FloCurves.Tests;

public class GraphPathV031Tests
{
    [Fact]
    public void GraphAndEdgesExposeTheirPinnedGeoAndBezierCurveTraits()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 7);
        var edge = graph.AllEdges().First();
        FloCurves.Geometry.IGeo<Coord2> graphGeo = graph;
        FloCurves.V0_3_1.Bezier.IBezierCurve<GraphEdge<Coord2, int>, Coord2> curve = edge;
        FloCurves.Geometry.IGeo<Coord2> edgeGeo = edge;

        Assert.Same(graph, graphGeo);
        Assert.Same(edge, edgeGeo);
        Assert.Equal(edge.StartPoint, curve.PointAtPos(0d));
    }

    [Fact]
    public void PublicGraphPathPointCountsAndIndicesUseNativeSize()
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
    }
    [Fact]
    public void CreateAndReadSimpleGraphPathMatchesPinnedPointAndEdgeOrder()
    {
        var source = SamplePath();
        var graph = GraphPath<Coord2, int>.FromPath(source, 7);

        Assert.Equal((nuint)3, graph.NumPoints);
        var edges = graph.AllEdges().ToArray();
        Assert.Equal(3, edges.Length);
        Assert.Equal(new Coord2(10d, 11d), edges[0].StartPoint);
        Assert.Equal(new Coord2(19d, 20d), edges[0].EndPoint);
        Assert.Equal((new Coord2(15d, 16d), new Coord2(17d, 18d)), edges[0].ControlPoints);
        Assert.Equal(new Coord2(19d, 20d), edges[1].StartPoint);
        Assert.Equal(new Coord2(25d, 26d), edges[1].EndPoint);
        Assert.Equal(new Coord2(25d, 26d), edges[2].StartPoint);
        Assert.Equal(new Coord2(10d, 11d), edges[2].EndPoint);
        Assert.All(edges, edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        Assert.All(edges, edge => Assert.Equal(7, edge.Label));
    }

    [Fact]
    public void GraphEdgeCloneCopiesTheViewAndRetainsTheSameGraphReference()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 7);
        var edge = graph.AllEdges().First();
        var clone = edge.Clone();

        Assert.NotSame(edge, clone);
        Assert.Equal(edge.StartPoint, clone.StartPoint);
        Assert.Equal(edge.EndPoint, clone.EndPoint);
        Assert.Equal(edge.ControlPoints, clone.ControlPoints);
        Assert.Equal(edge.Label, clone.Label);

        graph.SetEdgeLabel((GraphEdgeRef)edge, 42);
        Assert.Equal(42, clone.Label);
    }

    [Fact]
    public void ReverseEdgesForPointMatchesPinnedDirectionAndControlOrder()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 1);

        var reverse0 = Assert.Single(graph.ReverseEdgesForPoint(0));
        Assert.Equal(new Coord2(10d, 11d), reverse0.StartPoint);
        Assert.Equal(new Coord2(25d, 26d), reverse0.EndPoint);
        Assert.Equal((new Coord2(19.9d, 20.9d), new Coord2(14.95d, 15.95d)), reverse0.ControlPoints);

        var reverse1 = Assert.Single(graph.ReverseEdgesForPoint(1));
        Assert.Equal(new Coord2(19d, 20d), reverse1.StartPoint);
        Assert.Equal(new Coord2(10d, 11d), reverse1.EndPoint);
        Assert.Equal((new Coord2(17d, 18d), new Coord2(15d, 16d)), reverse1.ControlPoints);

        var reverse2 = Assert.Single(graph.ReverseEdgesForPoint(2));
        Assert.Equal(new Coord2(25d, 26d), reverse2.StartPoint);
        Assert.Equal(new Coord2(19d, 20d), reverse2.EndPoint);
        Assert.Equal((new Coord2(23d, 24d), new Coord2(21d, 22d)), reverse2.ControlPoints);
    }

    [Fact]
    public void MergeAndFromMergedPathsAppendIndependentPointSlots()
    {
        var first = SamplePath();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(100d, 100d))
            .LineTo(new Coord2(110d, 100d)).LineTo(new Coord2(110d, 110d)).Build();

        var merged = GraphPath<Coord2, int>.FromMergedPaths([(first, 1), (second, 2)]);

        Assert.Equal((nuint)6, merged.NumPoints);
        Assert.Equal(6, merged.AllEdges().Count());
        Assert.Equal(1, merged.AllEdges().First().Label);
        Assert.Equal(2, merged.AllEdges().Last().Label);
        Assert.Equal(new Coord2(100d, 100d), merged.PointPosition(3));
        Assert.Equal(new Coord2(110d, 110d), merged.PointPosition(5));
    }

    [Fact]
    public void ConstructorPreserves031WindingAndNormalizes080Winding()
    {
        var anticlockwise = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();

        var graph031 = GraphPath<Coord2, int>.FromPath(anticlockwise, 1);
        var anticlockwise080 = FloCurves.V0_8_0.Bezier.Path.BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph080 = FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>.FromPath(anticlockwise080, 1);

        Assert.Equal(new Coord2(5d, 1d), graph031.AllEdges().First().EndPoint);
        Assert.Equal(new Coord2(1d, 5d), graph080.AllEdges().First().EndPoint);
    }

    [Fact]
    public void EdgeLabelsAndKindsMatchPinnedMutationSurface()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 1);
        var first = new GraphEdgeRef(0, 0);

        graph.SetEdgeLabel(first, 42);
        graph.SetEdgeKind(first, GraphPathEdgeKind.Exterior);
        Assert.Equal(42, graph.EdgeLabel(first));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(first));

    }

    [Fact]
    public void ConnectedKindPropagationAndNoOpRoundingMatchPinnedGraphOperations()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0.13d, 0.14d),
        [
            new(new Coord2(1.12d, 0.14d), new Coord2(2.12d, 0.14d), new Coord2(3.12d, 0.14d)),
            new(new Coord2(4.12d, 0.14d), new Coord2(5.12d, 0.14d), new Coord2(6.12d, 0.14d))
        ]);
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SetEdgeKindConnected(new GraphEdgeRef(1, 0), GraphPathEdgeKind.Exterior);
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Exterior, edge.Kind));

        var pointsBefore = Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.PointPosition((nuint)index)).ToArray();
        var controlsBefore = graph.AllEdges().Select(edge => edge.ControlPoints).ToArray();
        graph.Round(0.5d);
        Assert.Equal(pointsBefore, Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.PointPosition((nuint)index)));
        Assert.Equal(controlsBefore, graph.AllEdges().Select(edge => edge.ControlPoints));
    }

    [Fact]
    public void ConnectedKindPropagationStopsAtCollisionBranchesLikePinnedRust031()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 2d))
            .LineTo(new Coord2(4d, 3d)).LineTo(new Coord2(7d, 3d))
            .LineTo(new Coord2(7d, 2d)).LineTo(new Coord2(4d, 2d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var firstEdgeAtPointZero = graph.EdgesForPoint(0).First().EdgeRef;
        graph.SetEdgeKindConnected(firstEdgeAtPointZero, GraphPathEdgeKind.Exterior);

        for (var pointIndex = 0; pointIndex < 4; pointIndex++)
        {
            var outgoing = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            Assert.Single(outgoing);
            Assert.Equal(GraphPathEdgeKind.Exterior, outgoing[0].Kind);

            var incoming = graph.ReverseEdgesForPoint((nuint)pointIndex).ToArray();
            Assert.Single(incoming);
            Assert.Equal(GraphPathEdgeKind.Exterior, incoming[0].Kind);
        }

        for (nuint pointIndex = 4; pointIndex < graph.NumPoints; pointIndex++)
        {
            Assert.All(graph.EdgesForPoint((nuint)pointIndex), edge =>
                Assert.True(edge.EndPointIndex < 4 || edge.Kind == GraphPathEdgeKind.Uncategorised));
        }
    }

    [Fact]
    public void CollideOrMergeSplitsCrossingRectangleEdgesAndLinksTheBranches()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 4d))
            .LineTo(new Coord2(9d, 4d)).LineTo(new Coord2(9d, 9d)).LineTo(new Coord2(4d, 9d))
            .LineTo(new Coord2(4d, 4d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(firstPath, 1);
        var second = GraphPath<Coord2, int>.FromPath(secondPath, 2);

        var result = first.CollideOrMerge(second, 0.1d);

        Assert.True(result.HadCollisions);
        Assert.Equal((nuint)10, result.Graph.NumPoints);
        Assert.Equal(12, result.Graph.AllEdgeRefs().Count);
        AssertGraphMatchesPinnedOracle(result.Graph,
            "graph-collide-two-rectangles-0.3.1.csv", "graph-collide-two-rectangles-0.3.1.csv");
        Assert.All(result.Graph.AllEdges(), edge =>
            Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        foreach (var point in new[] { new Coord2(5d, 4d), new Coord2(4d, 5d) })
        {
            var pointIndex = Enumerable.Range(0, checked((int)result.Graph.NumPoints))
                .Single(index => result.Graph.PointPosition((nuint)index).DistanceTo(point) < 0.1d);
            Assert.Equal(new[] { 1, 2 }, result.Graph.EdgesForPoint((nuint)pointIndex).Select(edge => edge.Label).Order());
        }
        AssertFollowingEdgesAreConsistent(result.Graph);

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
    public void CollideOrMergeLeavesDisjointGraphsUnsplit()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(20d, 20d))
            .LineTo(new Coord2(22d, 20d)).LineTo(new Coord2(22d, 22d)).LineTo(new Coord2(20d, 22d))
            .LineTo(new Coord2(20d, 20d)).Build();

        var result = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .CollideOrMerge(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        Assert.False(result.HadCollisions);
        Assert.Equal((nuint)8, result.Graph.NumPoints);
        Assert.Equal(8, result.Graph.AllEdgeRefs().Count);
    }

    [Fact]
    public void CombineOverlappingPointsIsPublicAndMergesAccuracyGridNeighbors()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(2d, 0d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(0.04d, 0d))
            .LineTo(new Coord2(0.04d, 2d)).Build();
        var graph = GraphPath<Coord2, int>.FromMergedPaths([(firstPath, 1), (secondPath, 2)]);

        Assert.True(graph.CombineOverlappingPoints(0.1d));
        Assert.Equal((nuint)4, graph.NumPoints);
        Assert.Equal(4, graph.AllEdges().Count());
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition(0));
        Assert.Equal(new Coord2(0.04d, 0d), graph.PointPosition(2));
        var secondPathEdges = graph.AllEdges().Where(edge => edge.Label == 2).ToArray();
        Assert.Equal(2, secondPathEdges.Length);
        Assert.Contains(secondPathEdges, edge => edge.StartPoint == new Coord2(0d, 0d));
        Assert.Contains(secondPathEdges, edge => edge.EndPoint == new Coord2(0d, 0d));

        var separatedGraph = GraphPath<Coord2, int>.FromPath(SamplePath(), 3);
        Assert.False(separatedGraph.CombineOverlappingPoints(0.1d));
    }

    [Fact]
    public void CombineOverlappingPointGroupsMatchPinnedRustGraphAndRetainLoops()
    {
        static BezierPath<Coord2> Segment(Coord2 start, Coord2 end) =>
            BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();

        var graph = GraphPath<Coord2, int>.FromMergedPaths(
        [
            (Segment(new Coord2(0.01d, 0.01d), new Coord2(2d, 1d)), 11),
            (Segment(new Coord2(10.01d, 0.01d), new Coord2(12d, 1d)), 22),
            (Segment(new Coord2(0.02d, 0.02d), new Coord2(-2d, 1d)), 33),
            (Segment(new Coord2(10.02d, 0.02d), new Coord2(8d, 1d)), 44)
        ]);

        Assert.True(graph.CombineOverlappingPoints(0.1d));
        AssertGraphMatchesPinnedOracle(graph,
            "graphpath-multi-group-merge-0.3.1.csv",
            "graphpath-multi-group-merge-0.3.1.csv");
        AssertFollowingEdgesAreConsistent(graph);

        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            var following = graph.GetEdge(graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.Label, following.Label);
            Assert.Equal(edge.StartPointIndex, following.EndPointIndex);
        }
    }

    [Fact]
    public void CombineOverlappingPointsMergesFivePointBucketsAndPreservesEdgeSuccessors()
    {
        const string fixture = "graphpath-five-point-bucket-merge-0.3.1.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var inputFields = lines.Single(line => line.StartsWith("input,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(52, inputFields.Length);
        var paths = Enumerable.Range(0, 10).Select(index =>
        {
            var offset = 2 + index * 5;
            var start = new Coord2(
                double.Parse(inputFields[offset], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 1], System.Globalization.CultureInfo.InvariantCulture));
            var end = new Coord2(
                double.Parse(inputFields[offset + 2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 3], System.Globalization.CultureInfo.InvariantCulture));
            var label = int.Parse(inputFields[offset + 4], System.Globalization.CultureInfo.InvariantCulture);
            var path = BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();
            return ((FloCurves.V0_3_1.Bezier.Path.IBezierPath<Coord2>)path, label);
        }).ToArray();
        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths);

        var changed = graph.CombineOverlappingPoints(0.1d);
        var expectedChange = bool.Parse(lines.Single(line => line.StartsWith("changed,", StringComparison.Ordinal)).Split(',')[1]);
        Assert.True(expectedChange);
        Assert.Equal(expectedChange, changed);
        AssertGraphMatchesPinnedOracle(graph, fixture, fixture);
        AssertFollowingEdgesAreConsistent(graph);

        Assert.Equal((nuint)20, graph.NumPoints);
        Assert.Equal(20, graph.AllEdgeRefs().Count);
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition(0));
        Assert.Equal(new Coord2(10d, 0d), graph.PointPosition(10));
        Assert.Equal(new[] { 11, 12, 13, 14, 15 }, graph.EdgesForPoint((nuint)0).Select(edge => edge.Label).ToArray());
        Assert.Equal(new[] { 16, 17, 18, 19, 20 }, graph.EdgesForPoint((nuint)10).Select(edge => edge.Label).ToArray());
    }

    [Fact]
    public void CombineOverlappingPointsUsesRustReciprocalBeforeRoundingAtHalfCell()
    {
        const double accuracy = 0.000013123456789d;
        const double firstX = 0.00017716666665149999d;
        const double secondX = 0.0001771666666515001d;
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(firstX, 0d))
            .LineTo(new Coord2(100d, 100d)).LineTo(new Coord2(firstX, 0d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(secondX, 0d))
            .LineTo(new Coord2(200d, 200d)).LineTo(new Coord2(secondX, 0d)).Build();
        var graph = GraphPath<Coord2, int>.FromMergedPaths([(firstPath, 1), (secondPath, 2)]);

        Assert.False(graph.CombineOverlappingPoints(accuracy));
        Assert.Equal((nuint)4, graph.NumPoints);
    }

    [Theory]
    [InlineData("straddle", false)]
    [InlineData("ties-interleaved", true)]
    [InlineData("ties-reversed", true)]
    public void CombineOverlappingPointsNearGridBoundariesMatchesPinnedRust(string scenario, bool expectedChanged)
    {
        var fixtureName = $"graphpath-merge-boundaries-{scenario}-0.3.1";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            fixtureName + (OperatingSystem.IsWindows() ? "-windows.csv" : "-linux.csv"));
        var fixture = File.ReadAllLines(fixturePath);
        var inputFields = fixture.Single(line => line.StartsWith("input,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(21, inputFields.Length);
        var paths = Enumerable.Range(0, 4).Select(index =>
        {
            var offset = 1 + index * 5;
            var start = new Coord2(
                double.Parse(inputFields[offset], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 1], System.Globalization.CultureInfo.InvariantCulture));
            var end = new Coord2(
                double.Parse(inputFields[offset + 2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 3], System.Globalization.CultureInfo.InvariantCulture));
            var label = int.Parse(inputFields[offset + 4], System.Globalization.CultureInfo.InvariantCulture);
            var path = BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();
            return ((FloCurves.V0_3_1.Bezier.Path.IBezierPath<Coord2>)path, label);
        }).ToArray();
        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths);

        var changed = graph.CombineOverlappingPoints(0.1d);
        var expectedChange = bool.Parse(fixture.Single(line => line.StartsWith("changed,", StringComparison.Ordinal)).Split(',')[1]);
        Assert.Equal(expectedChanged, expectedChange);
        Assert.Equal(expectedChange, changed);
        AssertGraphMatchesPinnedOracle(graph,
            fixtureName + "-windows.csv", fixtureName + "-linux.csv");
        AssertFollowingEdgesAreConsistent(graph);
    }

    [Fact]
    public void CollideSplitsSeveralHitsAlongTheSameSourceEdges()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(2d, 0d))
            .LineTo(new Coord2(2d, 6d)).LineTo(new Coord2(4d, 6d)).LineTo(new Coord2(4d, 0d))
            .LineTo(new Coord2(2d, 0d)).Build();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
        var branches = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Where(index => graph.EdgesForPoint((nuint)index).Count() == 2).ToArray();
        Assert.Equal(4, branches.Length);
        foreach (var branch in branches)
            Assert.Equal(new[] { 1, 2 }, graph.EdgesForPoint((nuint)branch).Select(edge => edge.Label).Order());
        AssertFollowingEdgesAreConsistent(graph);
        AssertGraphMatchesPinnedOracle(graph,
            "graph-multiple-collisions-forward-0.3.1-windows.csv",
            "graph-multiple-collisions-forward-0.3.1-linux.csv");
    }

    [Fact]
    public void CollideMatchesPinnedOppositeDirectionMultipleCrossingsOracle()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 0d))
            .LineTo(new Coord2(4d, 6d)).LineTo(new Coord2(2d, 6d)).LineTo(new Coord2(2d, 0d))
            .LineTo(new Coord2(4d, 0d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
        AssertGraphMatchesPinnedOracle(graph,
            "graph-multiple-collisions-opposite-0.3.1-windows.csv",
            "graph-multiple-collisions-opposite-0.3.1-linux.csv");
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void CollidePreDividedVertexHitsMatchesPinnedRustCases(int caseIndex)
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
            0 => ("graph-collision-at-same-point-0.3.1-windows.csv", "graph-collision-at-same-point-0.3.1-linux.csv"),
            1 => ("graph-collision-exactly-on-edge-src-0.3.1-windows.csv", "graph-collision-exactly-on-edge-src-0.3.1-linux.csv"),
            2 => ("graph-collision-exactly-on-edge-tgt-0.3.1-windows.csv", "graph-collision-exactly-on-edge-tgt-0.3.1-linux.csv"),
            _ => throw new ArgumentOutOfRangeException(nameof(caseIndex))
        };
        AssertGraphMatchesPinnedOracle(graph, windowsFixture, linuxFixture);
    }
    [Fact]
    public void CollideJoinsSharedEndpointEdgesWithoutRemovingOriginalPointSlots()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(3d, 5d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(3d, 3d))
            .LineTo(new Coord2(7d, 3d)).LineTo(new Coord2(7d, 7d)).LineTo(new Coord2(3d, 7d))
            .LineTo(new Coord2(3d, 5d)).LineTo(new Coord2(3d, 3d)).Build();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);
        var edgesFromSharedPosition = graph.AllEdges()
            .Where(edge => edge.StartPoint.DistanceTo(new Coord2(3d, 5d)) < 0.01d).ToArray();
        var pointSlotsAtShared = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Where(index => graph.PointPosition((nuint)index).DistanceTo(new Coord2(3d, 5d)) < 0.01d).ToArray();

        Assert.Equal(2, edgesFromSharedPosition.Length);
        Assert.Single(edgesFromSharedPosition.Select(edge => edge.StartPointIndex).Distinct());
        Assert.Equal(2, pointSlotsAtShared.Length);
        Assert.Contains(edgesFromSharedPosition, edge => edge.EndPoint.DistanceTo(new Coord2(1d, 5d)) < 0.1d);
        Assert.Contains(edgesFromSharedPosition, edge => edge.EndPoint.DistanceTo(new Coord2(3d, 3d)) < 0.1d);
        Assert.Equal(new[] { 1, 2 }, edgesFromSharedPosition.Select(edge => edge.Label).Order());
    }

    [Fact]
    public void CollidingIdenticalRectanglesRetainsOrphanedSlotsAndUsesPinnedRayOrder()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var first = GraphPath<Coord2, int>.FromPath(rectangle, 1);
        var second = GraphPath<Coord2, int>.FromPath(rectangle, 2);

        var collided = first.Collide(second, 0.1d);

        var pointDetails = string.Join(Environment.NewLine, Enumerable.Range(0, checked((int)collided.NumPoints))
            .Select(index => $"{index}: {collided.PointPosition((nuint)index)} degree={collided.EdgesForPoint((nuint)index).Count()}"));
        Assert.True(collided.NumPoints == 8, pointDetails);
        var edgeCounts = Enumerable.Range(0, checked((int)collided.NumPoints))
            .Select(pointIndex => collided.EdgesForPoint((nuint)pointIndex).Count()).ToArray();
        Assert.All(edgeCounts, count => Assert.True(count == 0 || count == 2));
        Assert.Equal(4, edgeCounts.Count(count => count == 2));

        // The pinned 0.3.1 comparator orders by LineT, then graph start and edge indices.
        var rayHits = collided.RayCollisions(new Coord2(3d, 0d), new Coord2(3d, 10d));
        Assert.Equal(4, rayHits.Count);
        var expectedOrder = rayHits.OrderBy(hit => hit.LineT)
            .ThenBy(hit => hit.Collision.Edge.StartIndex)
            .ThenBy(hit => hit.Collision.Edge.EdgeIndex)
            .Select(hit => hit.Collision.Edge);
        Assert.Equal(expectedOrder, rayHits.Select(hit => hit.Collision.Edge));

        var reverseHits = collided.RayCollisions(new Coord2(3d, 10d), new Coord2(3d, 0d));
        var expectedReverseOrder = reverseHits.OrderBy(hit => hit.LineT)
            .ThenBy(hit => hit.Collision.Edge.StartIndex)
            .ThenBy(hit => hit.Collision.Edge.EdgeIndex)
            .Select(hit => hit.Collision.Edge);
        Assert.Equal(expectedReverseOrder, reverseHits.Select(hit => hit.Collision.Edge));
    }

    [Fact]
    public void CollideSplitsPinnedOverlappingCircularPaths()
    {
        var firstPath = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath();
        var secondPath = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(12.9d, 5d), 4d).ToPath();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        Assert.Equal((nuint)10, graph.NumPoints);
        for (var pointIndex = 0; pointIndex < 4; pointIndex++)
            Assert.Single(graph.EdgesForPoint((nuint)pointIndex));
        var intersectionPoint = graph.EdgesForPoint(0).Single().EndPointIndex;
        Assert.True(intersectionPoint > 3);
        var intersectionEdges = graph.EdgesForPoint(intersectionPoint).ToArray();
        Assert.Equal(2, intersectionEdges.Length);
        var nextIntersection = intersectionEdges.Single(edge =>
            graph.EdgesForPoint(edge.EndPointIndex).Count() > 1).EndPointIndex;
        Assert.Contains(graph.EdgesForPoint(nextIntersection), edge => edge.EndPointIndex == intersectionPoint);
        AssertFollowingEdgesAreConsistent(graph);
        var fixtureName = OperatingSystem.IsWindows()
            ? "graph-collide-circles-0.3.1-windows.csv"
            : "graph-collide-circles-0.3.1-linux.csv";
        var edgeRows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName))
            .Where(line => line.StartsWith("edge,", StringComparison.Ordinal)).ToArray();
        Assert.Equal(graph.AllEdgeRefs().Count, edgeRows.Length);
        Assert.All(edgeRows, row => Assert.Equal(9, row.Split(',').Length));
        AssertGraphMatchesPinnedOracle(graph, "graph-collide-circles-0.3.1-windows.csv", "graph-collide-circles-0.3.1-linux.csv");
    }

    [Theory]
    [InlineData("cubic-line")]
    [InlineData("cubic-line-reversed")]
    [InlineData("cubic-line-tangent")]
    [InlineData("cubic-line-tangent-reversed")]
    [InlineData("cubic-cubic-crossing")]
    [InlineData("cubic-cubic-crossing-reversed")]
    [InlineData("cubic-cubic-interior-crossing")]
    [InlineData("cubic-cubic-interior-crossing-reversed")]
    [InlineData("cubic-cubic-tangent")]
    [InlineData("cubic-cubic-tangent-reversed")]
    [InlineData("tangent-circles")]
    [InlineData("tangent-circles-reversed")]
    [InlineData("coincident-circles")]
    [InlineData("coincident-circles-reversed")]
    [InlineData("overlapping-circles-reversed")]
    public void CurvedPathCollisionsMatchPinnedRust031Graph(string caseName)
    {
        GraphPath<Coord2, int> graph;
        switch (caseName)
        {
            case "cubic-line":
            case "cubic-line-reversed":
            {
                var cubic = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
                    .CurveTo((new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d)).Build();
                var line = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 5d))
                    .LineTo(new Coord2(10d, 5d)).Build();
                var cubicGraph = GraphPath<Coord2, int>.FromPath(cubic, 1);
                var lineGraph = GraphPath<Coord2, int>.FromPath(line, 2);
                graph = caseName == "cubic-line-reversed"
                    ? lineGraph.Collide(cubicGraph, 0.01d)
                    : cubicGraph.Collide(lineGraph, 0.01d);
                break;
            }
            case "cubic-line-tangent":
            case "cubic-line-tangent-reversed":
            {
                var arch = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
                    .CurveTo((new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d))
                    .LineTo(new Coord2(0d, 0d)).Build();
                var rectangle = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 7.5d))
                    .LineTo(new Coord2(6d, 7.5d)).LineTo(new Coord2(6d, 8.5d))
                    .LineTo(new Coord2(4d, 8.5d)).LineTo(new Coord2(4d, 7.5d)).Build();
                var archGraph = GraphPath<Coord2, int>.FromPath(arch, 1);
                var rectangleGraph = GraphPath<Coord2, int>.FromPath(rectangle, 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? rectangleGraph.Collide(archGraph, 0.01d)
                    : archGraph.Collide(rectangleGraph, 0.01d);
                break;
            }
            case "cubic-cubic-crossing":
            case "cubic-cubic-crossing-reversed":
            {
                var first = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
                    .CurveTo((new Coord2(0d, 4d), new Coord2(4d, 4d)), new Coord2(4d, 0d)).Build();
                var second = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 2d))
                    .CurveTo((new Coord2(0d, -2d), new Coord2(4d, -2d)), new Coord2(4d, 2d)).Build();
                var firstGraph = GraphPath<Coord2, int>.FromPath(first, 1);
                var secondGraph = GraphPath<Coord2, int>.FromPath(second, 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? secondGraph.Collide(firstGraph, 0.01d)
                    : firstGraph.Collide(secondGraph, 0.01d);
                break;
            }
            case "cubic-cubic-interior-crossing":
            case "cubic-cubic-interior-crossing-reversed":
            {
                var first = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
                    .CurveTo((new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d)).Build();
                var second = BezierPathBuilder<Coord2>.Start(new Coord2(0d, -2d))
                    .CurveTo((new Coord2(0d, 8d), new Coord2(10d, 8d)), new Coord2(10d, 2d)).Build();
                var firstGraph = GraphPath<Coord2, int>.FromPath(first, 1);
                var secondGraph = GraphPath<Coord2, int>.FromPath(second, 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? secondGraph.Collide(firstGraph, 0.01d)
                    : firstGraph.Collide(secondGraph, 0.01d);
                break;
            }
            case "cubic-cubic-tangent":
            case "cubic-cubic-tangent-reversed":
            {
                var upper = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
                    .CurveTo((new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d))
                    .LineTo(new Coord2(0d, 0d)).Build();
                var lower = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 15d))
                    .LineTo(new Coord2(10d, 15d))
                    .CurveTo((new Coord2(10d, 5d), new Coord2(0d, 5d)), new Coord2(0d, 15d)).Build();
                var upperGraph = GraphPath<Coord2, int>.FromPath(upper, 1);
                var lowerGraph = GraphPath<Coord2, int>.FromPath(lower, 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? lowerGraph.Collide(upperGraph, 0.01d)
                    : upperGraph.Collide(lowerGraph, 0.01d);
                break;
            }
            case "tangent-circles":
            case "tangent-circles-reversed":
            {
                var first = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 1);
                var second = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(13d, 5d), 4d).ToPath(), 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? second.Collide(first, 0.01d)
                    : first.Collide(second, 0.01d);
                break;
            }
            case "coincident-circles":
            case "coincident-circles-reversed":
            {
                var first = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 1);
                var second = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 2);
                graph = caseName.EndsWith("reversed", StringComparison.Ordinal)
                    ? second.Collide(first, 0.01d)
                    : first.Collide(second, 0.01d);
                break;
            }
            case "overlapping-circles-reversed":
            {
                var first = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 1);
                var second = GraphPath<Coord2, int>.FromPath(
                    new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(12.9d, 5d), 4d).ToPath(), 2);
                graph = second.Collide(first, 0.01d);
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(caseName));
        }

        var windowsFixture = $"graphpath-{caseName}-0.3.1.csv";
        var linuxFixture = caseName is "cubic-cubic-crossing-reversed"
            or "cubic-cubic-interior-crossing"
            or "tangent-circles"
            or "tangent-circles-reversed"
            or "coincident-circles"
            or "coincident-circles-reversed"
            or "overlapping-circles-reversed"
                ? $"graphpath-{caseName}-0.3.1-linux.csv"
                : windowsFixture;
        AssertGraphMatchesPinnedOracle(graph, windowsFixture, linuxFixture);
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        AssertFollowingEdgesAreConsistent(graph);
    }

    [WindowsLinuxTheory]
    [InlineData("mid-crossing", 1d, 8d, false, 0d, 0d)]
    [InlineData("mid-crossing-reversed", 1d, 8d, true, 0d, 0d)]
    [InlineData("mid-crossing-first-reversed", 1d, 8d, false, 0d, 0d, true, false)]
    [InlineData("mid-crossing-second-reversed", 1d, 8d, false, 0d, 0d, false, true)]
    [InlineData("mid-crossing-both-reversed", 1d, 8d, false, 0d, 0d, true, true)]
    [InlineData("shallow-crossing", 1d, 14.5d, false, 0d, 0d)]
    [InlineData("shallow-crossing-reversed", 1d, 14.5d, true, 0d, 0d)]
    [InlineData("near-tangent", 1d, 14.99d, false, 0d, 0d)]
    [InlineData("near-tangent-reversed", 1d, 14.99d, true, 0d, 0d)]
    [InlineData("tangent", 1d, 15d, false, 0d, 0d)]
    [InlineData("tangent-reversed", 1d, 15d, true, 0d, 0d)]
    [InlineData("near-miss", 1d, 15.01d, false, 0d, 0d)]
    [InlineData("near-miss-reversed", 1d, 15.01d, true, 0d, 0d)]
    [InlineData("scaled-shallow-crossing", 0.001d, 14.5d, false, 0d, 0d)]
    [InlineData("scaled-shallow-crossing-reversed", 0.001d, 14.5d, true, 0d, 0d)]
    [InlineData("scaled-mid-crossing-0.1", 0.1d, 8d, false, 0d, 0d)]
    [InlineData("scaled-mid-crossing-10", 10d, 8d, false, 0d, 0d)]
    [InlineData("scaled-mid-crossing-1000", 1000d, 8d, false, 0d, 0d)]
    [InlineData("translated-mid-crossing-1e6", 1d, 8d, false, 1e6d, -1e6d)]
    [InlineData("translated-mid-crossing-1e8", 1d, 8d, false, 1e8d, -1e8d)]
    public void CurvedCollisionTransitionMatrixMatchesPinnedRust031(
        string caseName, double scale, double separation, bool reverse,
        double offsetX = 0d, double offsetY = 0d, bool reverseFirstPath = false, bool reverseSecondPath = false)
    {
        var first = BezierPathBuilder<Coord2>.Start(new Coord2(offsetX, offsetY))
            .CurveTo((new Coord2(offsetX, offsetY + 10d * scale),
                    new Coord2(offsetX + 10d * scale, offsetY + 10d * scale)),
                new Coord2(offsetX + 10d * scale, offsetY)).Build();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(offsetX, offsetY + separation * scale))
            .CurveTo((new Coord2(offsetX, offsetY + (separation - 10d) * scale),
                    new Coord2(offsetX + 10d * scale, offsetY + (separation - 10d) * scale)),
                new Coord2(offsetX + 10d * scale, offsetY + separation * scale)).Build();
        if (reverseFirstPath) first = first.Reversed();
        if (reverseSecondPath) second = second.Reversed();
        var firstGraph = GraphPath<Coord2, int>.FromPath(first, 1);
        var secondGraph = GraphPath<Coord2, int>.FromPath(second, 2);
        var accuracy = 0.01d * scale;
        var graph = reverse
            ? secondGraph.Collide(firstGraph, accuracy)
            : firstGraph.Collide(secondGraph, accuracy);

        var reversedTraversal = caseName is "mid-crossing-first-reversed" or "mid-crossing-second-reversed" or "mid-crossing-both-reversed";
        var suffix = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixture = reversedTraversal
            ? $"graphpath-curved-matrix-{caseName}-0.3.1.csv"
            : $"graphpath-curved-matrix-{caseName}-0.3.1-{suffix}.csv";
        // At coordinates near 1e8, host-specific Rust ULP differences reach 1.49e-8.
        AssertGraphMatchesPinnedOracle(graph, fixture, fixture,
            caseName.EndsWith("1e8", StringComparison.Ordinal) ? 1e-7d : 1e-8d);
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        AssertFollowingEdgesAreConsistent(graph);
    }

    [Fact]
    public void ExteriorPathsReconstructsClosedCyclesFromMarkedEdges()
    {
        var square = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(square, 1);
        foreach (var edge in graph.AllEdgeRefs()) graph.SetEdgeKind(edge, GraphPathEdgeKind.Exterior);

        var paths = graph.ExteriorPaths();

        var path = Assert.Single(paths);
        Assert.Equal(4, path.Segments.Count);
        Assert.Equal(path.StartPoint, path.Segments[^1].EndPoint);
        Assert.Equal(new[]
        {
            new Coord2(1d, 1d), new Coord2(5d, 1d),
            new Coord2(5d, 5d), new Coord2(1d, 5d)
        }.OrderBy(point => point.X).ThenBy(point => point.Y),
            path.Segments.Select(segment => segment.EndPoint).OrderBy(point => point.X).ThenBy(point => point.Y));
    }

    [Fact]
    public void ExteriorPathsReturnsSeparateClosedPathsForDisconnectedCycles()
    {
        var first = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(3d, 1d)).LineTo(new Coord2(3d, 3d)).LineTo(new Coord2(1d, 3d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(10d, 10d))
            .LineTo(new Coord2(12d, 10d)).LineTo(new Coord2(12d, 12d)).LineTo(new Coord2(10d, 12d))
            .LineTo(new Coord2(10d, 10d)).Build();
        var graph = GraphPath<Coord2, int>.FromMergedPaths([(first, 1), (second, 2)]);
        foreach (var edge in graph.AllEdgeRefs()) graph.SetEdgeKind(edge, GraphPathEdgeKind.Exterior);

        var paths = graph.ExteriorPaths();

        Assert.Equal(2, paths.Count);
        Assert.Equal(new[] { 1d, 10d }, paths.Select(path => path.StartPoint.X).Order());
        Assert.All(paths, path => Assert.Equal(path.StartPoint, path.Segments[^1].EndPoint));
    }

    [Fact]
    public void HealExteriorGapsFillsOneInteriorEdgeGap()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);
        graph.SetEdgeKind(new GraphEdgeRef(0, 0), GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(new GraphEdgeRef(2, 0), GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(new GraphEdgeRef(3, 0), GraphPathEdgeKind.Exterior);

        Assert.Equal(GraphPathEdgeKind.Uncategorised, graph.EdgeKind(new GraphEdgeRef(1, 0)));
        Assert.True(graph.HealExteriorGaps());
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(1, 0)));
    }

    [Fact]
    public void HealExteriorGapsFillsTwoInteriorEdgeGap()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);
        graph.SetEdgeKind(new GraphEdgeRef(0, 0), GraphPathEdgeKind.Exterior);
        graph.SetEdgeKind(new GraphEdgeRef(3, 0), GraphPathEdgeKind.Exterior);

        Assert.True(graph.HealExteriorGaps());
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(1, 0)));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(2, 0)));
    }

    [Fact]
    public void EdgeHasGapMatchesPinnedForwardAndReverseClassifications()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 0);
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
    public void RayAwayFromRectangleReturnsNoCollisions()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(rectangle, 1);

        Assert.Empty(graph.RayCollisions(new Coord2(0d, 0d), new Coord2(0d, 10d)));
    }

    [Theory]
    [InlineData(0d, 0d, 6d, 6d, 1d, 1d)]
    [InlineData(6d, 6d, 0d, 0d, 5d, 5d)]
    public void RayAlongRectangleDiagonalStartsAtFirstCorner(double rayStartX, double rayStartY,
        double rayEndX, double rayEndY, double expectedX, double expectedY)
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);

        var hits = graph.RayCollisions(new Coord2(rayStartX, rayStartY), new Coord2(rayEndX, rayEndY));

        Assert.NotEmpty(hits);
        var first = hits[0];
        var firstEdge = graph.GetEdge(first.Collision.Edge);
        Assert.InRange(firstEdge.StartPoint.DistanceTo(new Coord2(expectedX, expectedY)), 0d, 0.1d);
        Assert.InRange(Math.Abs(first.CurveT), 0d, 0.01d);
    }
    [Fact]
    public void RayCollisionsReturnsSortedCrossingsThroughASquare()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);

        var hits = graph.RayCollisions(new Coord2(0d, 3d), new Coord2(1d, 3d));

        Assert.Equal(2, hits.Count);
        Assert.InRange(hits[0].Position.DistanceTo(new Coord2(1d, 3d)), 0d, 1e-10d);
        Assert.InRange(hits[1].Position.DistanceTo(new Coord2(5d, 3d)), 0d, 1e-10d);
        Assert.InRange(Math.Abs(hits[0].LineT - 1d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(hits[1].LineT - 5d), 0d, 1e-10d);
        Assert.All(hits, hit => Assert.False(hit.Collision.IsIntersection));
    }

    [Fact]
    public void RayCollisionsSuppressesAConvexCollinearBoundary()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);

        Assert.Empty(graph.RayCollisions(new Coord2(5d, 0d), new Coord2(5d, 5d)));
    }

    [Fact]
    public void RayCollisionsCountsAnExactCornerOnceAndSuppressesAGlancingCorner()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SquarePath(), 1);

        var cornerHits = graph.RayCollisions(new Coord2(0d, 0d), new Coord2(1d, 1d))
            .Where(hit => hit.Position.DistanceTo(new Coord2(1d, 1d)) < 0.01d).ToArray();
        var glancingHits = graph.RayCollisions(new Coord2(0d, 2d), new Coord2(2d, 0d));

        Assert.Single(cornerHits);
        Assert.Empty(glancingHits);
    }

    [Fact]
    public void RayCollisionsMarksBothEdgesAtABranchIntersection()
    {
        var firstPath = SquarePath();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 2d))
            .LineTo(new Coord2(4d, 3d)).LineTo(new Coord2(7d, 3d)).LineTo(new Coord2(7d, 2d))
            .LineTo(new Coord2(4d, 2d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var hits = graph.RayCollisions(new Coord2(0d, 0d), new Coord2(5d, 3d))
            .Where(hit => hit.Position.DistanceTo(new Coord2(5d, 3d)) < 0.01d).ToArray();

        Assert.Equal(2, hits.Length);
        Assert.All(hits, hit => Assert.True(hit.Collision.IsIntersection));
    }

    [Fact]
    public void RayAlongOverlappingRectangleSeamReturnsTheTwoBoundaryHeights()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(3d, 3d))
            .LineTo(new Coord2(7d, 3d)).LineTo(new Coord2(7d, 7d)).LineTo(new Coord2(3d, 7d))
            .LineTo(new Coord2(3d, 3d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var seamHits = graph.RayCollisions(new Coord2(5d, 0d), new Coord2(5d, 5d));
        var nearbyHits = graph.RayCollisions(new Coord2(5.1d, 0d), new Coord2(5.1d, 5d));

        Assert.Equal(2, nearbyHits.Count);
        Assert.Equal(2, seamHits.Count);
        Assert.InRange(seamHits[0].Position.DistanceTo(new Coord2(5d, 3d)), 0d, 0.1d);
        Assert.InRange(seamHits[1].Position.DistanceTo(new Coord2(5d, 7d)), 0d, 0.1d);
    }
    [Fact]
    public void RayCollisionsAtConvexSelfIntersectionMarksBothBranches()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(2d, 2d))
            .LineTo(new Coord2(4d, 2d)).LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);
        graph.SelfCollide(0.01d);

        var hits = graph.RayCollisions(new Coord2(0d, 3d), new Coord2(1d, 3d));

        Assert.Equal(4, hits.Count);
        Assert.True(hits[1].Collision.IsIntersection);
        Assert.True(hits[2].Collision.IsIntersection);
    }
    [Fact]
    public void RayAlongOverlapSeamOrdersOrdinaryHitBeforeIntersectionHit()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(4d, 4d))
            .LineTo(new Coord2(6d, 4d)).LineTo(new Coord2(6d, 6d)).LineTo(new Coord2(4d, 6d))
            .LineTo(new Coord2(4d, 4d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        var hits = graph.RayCollisions(new Coord2(5d, 6d), new Coord2(5d, 5d));

        Assert.Equal(2, hits.Count);
        Assert.False(hits[0].Collision.IsIntersection);
        Assert.True(hits[1].Collision.IsIntersection);
    }
    [Fact]
    public void RayCollisionsReportsConcaveCollinearRunExit()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(6d, 7d))
            .LineTo(new Coord2(3d, 7d)).LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        var hits = graph.RayCollisions(new Coord2(5d, 0d), new Coord2(5d, 5d));

        var hit = Assert.Single(hits.Where(hit => hit.Position.DistanceTo(new Coord2(5d, 5d)) < 0.01d));
        Assert.False(hit.Collision.IsIntersection);
    }

    [Fact]
    public void RayCollisionsFiltersTangentCircleHitsButKeepsNearbySecants()
    {
        var first = GraphPath<Coord2, int>.FromPath(
            new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath(), 1);
        var second = GraphPath<Coord2, int>.FromPath(
            new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(20d, 5d), 4d).ToPath(), 2);
        var graph = first.Collide(second, 0.01d);

        Assert.Empty(graph.RayCollisions(new Coord2(24d, 0d), new Coord2(24d, 1d)));
        Assert.Equal(2, graph.RayCollisions(new Coord2(23.99d, 0d), new Coord2(23.99d, 1d)).Count);
    }

    [Fact]
    public void RayCollisionsFindsThePinnedTinyLineAboveCloseDistance()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(2.9945d, 5d)).LineTo(new Coord2(3.0055d, 5d))
            .LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        var hits = graph.RayCollisions(new Coord2(3d, 0d), new Coord2(3d, 1d));

        Assert.Equal(2, hits.Count);
        var tinyEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)2, tinyEdge.StartPointIndex);
        Assert.Equal((nuint)3, tinyEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayCollisionsKeepsTheMiddleEdgeAcrossAWindowOfTinyLineOffsets()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(2.9835d, 5d)).LineTo(new Coord2(2.9945d, 5d))
            .LineTo(new Coord2(3.0055d, 5d)).LineTo(new Coord2(3.0165d, 5d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        for (var step = 0; step < 10; step++)
        {
            var x = 2.9945d + step / 10d * 0.01d;
            var hits = graph.RayCollisions(new Coord2(x, 0d), new Coord2(x, 1d));
            Assert.Equal(2, hits.Count);
            var tinyEdge = graph.GetEdge(hits[1].Collision.Edge);
            Assert.Equal((nuint)3, tinyEdge.StartPointIndex);
            Assert.Equal((nuint)4, tinyEdge.EndPointIndex);
            Assert.False(hits[1].Collision.IsIntersection);
        }
    }

    [Fact]
    public void RayCollisionsAssignsAnEndpointHitToTheFollowingTinyEdge()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(2.9835d, 5d)).LineTo(new Coord2(2.9945d, 5d))
            .LineTo(new Coord2(3.0055d, 5d)).LineTo(new Coord2(3.0165d, 5d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        var hits = graph.RayCollisions(new Coord2(3.0055d, 0d), new Coord2(3.0055d, 1d));

        Assert.Equal(2, hits.Count);
        var tinyEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)4, tinyEdge.StartPointIndex);
        Assert.Equal((nuint)5, tinyEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Fact]
    public void RayCollisionsPreservesCrossingsThroughATinyZigzag()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(3.0055d, 5d)).LineTo(new Coord2(2.9945d, 4.99d))
            .LineTo(new Coord2(3.0055d, 4.99d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        var hits = graph.RayCollisions(new Coord2(3d, 0d), new Coord2(3d, 1d));

        Assert.Equal(4, hits.Count);
        var tinyEdge = graph.GetEdge(hits[1].Collision.Edge);
        Assert.Equal((nuint)3, tinyEdge.StartPointIndex);
        Assert.Equal((nuint)4, tinyEdge.EndPointIndex);
        Assert.False(hits[1].Collision.IsIntersection);
    }

    [Theory]
    [InlineData(9999.99d)]
    [InlineData(9999.999d)]
    [InlineData(10000.001d)]
    [InlineData(10000.0195d)]
    [InlineData(10000.01999d)]
    [InlineData(10000.0201d)]
    public void RayCollisionsFindsHitsNearATinyEdgeAfterALongSegment(double x)
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(10000d, 5d)).LineTo(new Coord2(10000.02d, 5d))
            .LineTo(new Coord2(20000d, 5d)).LineTo(new Coord2(20000d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        Assert.Equal(2, graph.RayCollisions(new Coord2(x, 0d), new Coord2(x, 1d)).Count);
    }

    [Fact]
    public void RayCollisionsMatchesThePinnedHighCoordinateCurvedPathFixture()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(525.2388916015625d, 931.7135009765625d))
            .CurveTo((new Coord2(525.4012451171875d, 931.7196044921875d), new Coord2(525.5686645507813d, 931.7201538085938d)),
                new Coord2(525.7626342773438d, 931.6915893554688d))
            .CurveTo((new Coord2(526.2460327148438d, 931.761962890625d), new Coord2(526.3161010742188d, 931.8532104492188d)),
                new Coord2(526.6378173828125d, 931.9375610351563d))
            .CurveTo((new Coord2(529.997314453125d, 935.0886840820313d), new Coord2(508.8724365234375d, 903.5847778320313d)),
                new Coord2(508.7933654785156d, 901.745849609375d))
            .LineTo(new Coord2(700d, 900d)).LineTo(new Coord2(1d, 900d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        var hits = graph.RayCollisions(new Coord2(543.606689453125d, 925.3496704101563d),
            new Coord2(553.524658203125d, 921.505126953125d));

        Assert.Equal(4, hits.Count);
        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void RayCollisionsKeepsEvenCrossingParityNearTheDoughnutIntersection()
    {
        var graph = BuildOverlappingDoughnuts(0.1d);
        var hits = graph.RayCollisions(new Coord2(7.000584357101389d, 8.342524209216537d),
            new Coord2(6.941479643691172d, 8.441210096108172d));

        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void RayCollisionsKeepsEvenCrossingParityAcrossThePinnedDoughnutSweep()
    {
        var graph = BuildOverlappingDoughnuts(0.01d);

        for (var step = 0; step < 3600; step++)
        {
            var angle = (step / 3600d / 360d) * 2d * Math.PI;
            var rayStart = new Coord2(9d, 5d) + new Coord2(5d * Math.Sin(angle), 5d * Math.Cos(angle));
            var rayEnd = new Coord2(5d, 5d) - new Coord2(5d * Math.Sin(angle), 5d * Math.Cos(angle));

            Assert.Equal(0, graph.RayCollisions(rayStart, rayEnd).Count % 2);
        }
    }

    [Fact]
    public void SelfCollideSplitsAnInteriorPathCrossing()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(2d, 2d))
            .LineTo(new Coord2(4d, 2d)).LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SelfCollide(0.01d);

        Assert.Equal((nuint)7, graph.NumPoints);
        Assert.Single(Enumerable.Range(0, checked((int)graph.NumPoints)).Where(index => graph.EdgesForPoint((nuint)index).Count() > 1));
        AssertFollowingEdgesAreConsistent(graph);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void SelfCollideMergesRepeatedCenterPointMatchesPinnedRustCases(int caseIndex)
    {
        var points = caseIndex == 0
            ? new[] { new Coord2(1d, 1d), new Coord2(1d, 5d), new Coord2(3d, 3d), new Coord2(5d, 5d), new Coord2(5d, 1d), new Coord2(3d, 3d), new Coord2(1d, 1d) }
            : new[] { new Coord2(1d, 1d), new Coord2(1d, 5d), new Coord2(3d, 3d), new Coord2(5d, 1d), new Coord2(5d, 5d), new Coord2(3d, 3d), new Coord2(1d, 1d) };
        var builder = BezierPathBuilder<Coord2>.Start(points[0]);
        foreach (var point in points.Skip(1)) builder.LineTo(point);
        var graph = GraphPath<Coord2, int>.FromPath(builder.Build(), 1);

        graph.SelfCollide(0.01d);

        var centerEdges = graph.AllEdges()
            .Where(edge => edge.EndPoint.DistanceTo(new Coord2(3d, 3d)) < 0.01d).ToArray();
        Assert.Equal(2, centerEdges.Length);
        Assert.All(centerEdges, edge => Assert.Equal(centerEdges[0].EndPointIndex, edge.EndPointIndex));
        var suffix = caseIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
        AssertGraphMatchesPinnedOracle(graph,
            $"graph-self-collide-shared-point-{suffix}-0.3.1-windows.csv",
            $"graph-self-collide-shared-point-{suffix}-0.3.1-linux.csv");
    }
    [Fact]
    public void RepeatedSelfCollisionDoesNotAddMorePointsOrEdges()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(2d, 2d))
            .LineTo(new Coord2(4d, 2d)).LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SelfCollide(0.1d);
        var pointsAfterFirstPass = graph.NumPoints;
        var edgesAfterFirstPass = graph.AllEdges().Count();
        graph.SelfCollide(0.1d);

        Assert.Equal(pointsAfterFirstPass, graph.NumPoints);
        Assert.Equal(edgesAfterFirstPass, graph.AllEdges().Count());
    }

    [Fact]
    public void CollidingPinnedOverlappingRectanglesProducesTwelveGraphEdges()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(3d, 3d))
            .LineTo(new Coord2(7d, 3d)).LineTo(new Coord2(7d, 7d)).LineTo(new Coord2(3d, 7d))
            .LineTo(new Coord2(3d, 3d)).Build();
        var firstGraph = GraphPath<Coord2, int>.FromPath(firstPath, 1);
        var secondGraph = GraphPath<Coord2, int>.FromPath(secondPath, 2);

        Assert.Equal(4, firstGraph.AllEdges().Count());
        var collided = firstGraph.Collide(secondGraph, 0.01d);

        Assert.Equal(12, collided.AllEdges().Count());
    }

    [Fact]
    public void CollideAtSharedEdgeEndpointMatchesPinnedRust031Oracle()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 4d))
            .LineTo(new Coord2(5d, 4d)).LineTo(new Coord2(5d, 8d))
            .LineTo(new Coord2(1d, 8d)).LineTo(new Coord2(1d, 4d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new Coord2(5d, 1d))
            .LineTo(new Coord2(9d, 1d)).LineTo(new Coord2(9d, 5d))
            .LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(5d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.1d);

        Assert.Equal((nuint)8, graph.NumPoints);
        Assert.Equal(9, graph.AllEdgeRefs().Count);
        AssertGraphMatchesPinnedOracle(graph,
            "graph-edge-ends-1-0.3.1-windows.csv",
            "graph-edge-ends-1-0.3.1-linux.csv");
    }

    [Theory]
    [InlineData(0d, 9)]
    [InlineData(0.985d, 9)]
    [InlineData(0.999d, 6)]
    public void SelfCollideMatchesPinnedCrossingAndNearTouchingLineCases(double lowPoint, int expectedEdgeCount)
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(3d, lowPoint)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SelfCollide(0.01d);

        Assert.Equal(expectedEdgeCount, graph.AllEdgeRefs().Count);
        if (lowPoint == 0.999d)
            Assert.DoesNotContain(graph.AllEdges(), edge => edge.StartPoint.DistanceTo(edge.EndPoint) < 0.001d);
        AssertFollowingEdgesAreConsistent(graph);
    }

    private static BezierPath<Coord2> SamplePath()
        => BezierPath<Coord2>.FromPoints(new Coord2(10d, 11d),
        [
            new(new Coord2(15d, 16d), new Coord2(17d, 18d), new Coord2(19d, 20d)),
            new(new Coord2(21d, 22d), new Coord2(23d, 24d), new Coord2(25d, 26d))
        ]);

    private static BezierPath<Coord2> SquarePath()
        => BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d)).LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d)).Build();

    private static GraphPath<Coord2, int> BuildOverlappingDoughnuts(double accuracy)
    {
        var outer1 = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath();
        var inner1 = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 3.9d).ToPath();
        var outer2 = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(9d, 5d), 4d).ToPath();
        var inner2 = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(9d, 5d), 3.9d).ToPath();
        var first = GraphPath<Coord2, int>.FromPath(outer1, 1)
            .Merge(GraphPath<Coord2, int>.FromPath(inner1, 1));
        var second = GraphPath<Coord2, int>.FromPath(outer2, 2)
            .Merge(GraphPath<Coord2, int>.FromPath(inner2, 2));
        return first.Collide(second, accuracy);
    }

    private static void AssertGraphMatchesPinnedOracle(GraphPath<Coord2, int> graph,
        string windowsFixture, string linuxFixture, double tolerance = 1e-8d)
    {
        var fixture = OperatingSystem.IsWindows() ? windowsFixture : linuxFixture;
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var counts = lines.Single(line => line.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(3, counts.Length);
        Assert.Equal((nuint)int.Parse(counts[1]), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2]), graph.AllEdgeRefs().Count);

        var points = lines.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)points.Length);
        for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
        {
            var fields = points[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1]));
            var expectedX = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expectedY = double.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture);
            var actual = graph.PointPosition((nuint)pointIndex);
            Assert.True(Math.Abs(actual.X - expectedX) <= tolerance, $"Point {pointIndex} X expected {expectedX:R}, got {actual.X:R} (tolerance {tolerance:R}).");
            Assert.True(Math.Abs(actual.Y - expectedY) <= tolerance, $"Point {pointIndex} Y expected {expectedY:R}, got {actual.Y:R} (tolerance {tolerance:R}).");
        }

        var expectedEdges = lines.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1]))
            .ToDictionary(group => group.Key, group => group.ToArray());
        var allEdgeRefs = graph.AllEdgeRefs().ToArray();
        for (nuint pointIndex = 0; pointIndex < graph.NumPoints; pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            var rows = expectedEdges.TryGetValue((int)pointIndex, out var matchingRows) ? matchingRows : [];
            Assert.Equal(rows.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < rows.Length; edgeIndex++)
            {
                var fields = rows[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1]), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2]), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3]), edge.Label);
                var expected = fields.Skip(4).Take(4).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var controls = edge.ControlPoints;
                var actual = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, tolerance);
                if (fields.Length > 8)
                {
                    var expectedFollowing = allEdgeRefs[int.Parse(fields[8])];
                    Assert.Equal(expectedFollowing, graph.FollowingEdgeRef((GraphEdgeRef)edge));
                }
            }
        }
    }
    private static void AssertFollowingEdgesAreConsistent(GraphPath<Coord2, int> graph)
    {
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            var following = graph.GetEdge(graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }
    }

    [Fact]
    public void CombineOverlappingPointsHandlesLargeFanInAndNonTransitiveChains()
    {
        const string fixture = "graphpath-large-fanin-merge-0.3.1.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var inputFields = lines.Single(line => line.StartsWith("input,", StringComparison.Ordinal)).Split(',');
        const int pathCount = 17;
        Assert.Equal(2 + pathCount * 5, inputFields.Length);
        var paths = Enumerable.Range(0, pathCount).Select(index =>
        {
            var offset = 2 + index * 5;
            var start = new Coord2(
                double.Parse(inputFields[offset], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 1], System.Globalization.CultureInfo.InvariantCulture));
            var end = new Coord2(
                double.Parse(inputFields[offset + 2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 3], System.Globalization.CultureInfo.InvariantCulture));
            var label = int.Parse(inputFields[offset + 4], System.Globalization.CultureInfo.InvariantCulture);
            var path = BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();
            return ((FloCurves.V0_3_1.Bezier.Path.IBezierPath<Coord2>)path, label);
        }).ToArray();
        var accuracy = double.Parse(inputFields[1], System.Globalization.CultureInfo.InvariantCulture);
        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths);

        Assert.True(graph.CombineOverlappingPoints(accuracy));
        AssertGraphMatchesPinnedOracle(graph, fixture, fixture);
        AssertFollowingEdgesAreConsistent(graph);

        Assert.Equal((nuint)34, graph.NumPoints);
        Assert.Equal(34, graph.AllEdgeRefs().Count);
        Assert.Equal(Enumerable.Range(101, 12), graph.EdgesForPoint(0).Select(edge => edge.Label));
        Assert.Equal(new[] { 115, 116 }, graph.EdgesForPoint((nuint)28).Select(edge => edge.Label));
    }

    [Theory]
    [InlineData("graphpath-merge-distribution-0.3.1.csv", 6)]
    [InlineData("graphpath-merge-dense-distribution-0.3.1.csv", 8)]
    [InlineData("graphpath-merge-signed-large-distribution-0.3.1", 19)]
    [InlineData("graphpath-merge-diagonal-bands-0.3.1.csv", 6)]
    [InlineData("graphpath-merge-concentric-0.3.1", 8)]
    public void CombineOverlappingPointsMatchesSeededMultiClusterDistribution(string fixture, int expectedLargestFanIn)
    {
        if (fixture == "graphpath-merge-signed-large-distribution-0.3.1" ||
            fixture == "graphpath-merge-concentric-0.3.1")
            fixture += OperatingSystem.IsWindows() ? "-windows.csv" : "-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var inputFields = lines.Single(line => line.StartsWith("input,", StringComparison.Ordinal)).Split(',');
        var pathCount = int.Parse(inputFields[2], System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(pathCount > 200);
        Assert.Equal(3 + pathCount * 5, inputFields.Length);
        var paths = Enumerable.Range(0, pathCount).Select(index =>
        {
            var offset = 3 + index * 5;
            var start = new Coord2(
                double.Parse(inputFields[offset], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 1], System.Globalization.CultureInfo.InvariantCulture));
            var end = new Coord2(
                double.Parse(inputFields[offset + 2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(inputFields[offset + 3], System.Globalization.CultureInfo.InvariantCulture));
            var label = int.Parse(inputFields[offset + 4], System.Globalization.CultureInfo.InvariantCulture);
            var path = BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();
            return ((FloCurves.V0_3_1.Bezier.Path.IBezierPath<Coord2>)path, label);
        }).ToArray();
        var accuracy = double.Parse(inputFields[1], System.Globalization.CultureInfo.InvariantCulture);
        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths);

        Assert.True(graph.CombineOverlappingPoints(accuracy));
        AssertGraphMatchesPinnedOracle(graph, fixture, fixture);
        AssertFollowingEdgesAreConsistent(graph);
        Assert.Equal((nuint)(pathCount * 2), graph.NumPoints);
        Assert.Equal(pathCount * 2, graph.AllEdgeRefs().Count);
        var outgoingCounts = Enumerable.Range(0, checked((int)graph.NumPoints))
            .Select(index => graph.EdgesForPoint((nuint)index).Count())
            .ToArray();
        var largestFanIn = outgoingCounts.Max();
        Assert.Equal(expectedLargestFanIn, largestFanIn);
     }
}
