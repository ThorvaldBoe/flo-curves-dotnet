using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathV031Tests
{
    [Fact]
    public void CreateAndReadSimpleGraphPathMatchesPinnedPointAndEdgeOrder()
    {
        var source = SamplePath();
        var graph = GraphPath<Coord2, int>.FromPath(source, 7);

        Assert.Equal(3, graph.NumPoints);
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

        Assert.Equal(6, merged.NumPoints);
        Assert.Equal(6, merged.AllEdges().Count());
        Assert.Equal(1, merged.AllEdges().First().Label);
        Assert.Equal(2, merged.AllEdges().Last().Label);
        Assert.Equal(new Coord2(100d, 100d), merged.PointPosition(3));
        Assert.Equal(new Coord2(110d, 110d), merged.PointPosition(5));
    }

    [Fact]
    public void ConstructorPreservesInputDirectionUnlikeThePinned080Baseline()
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
    public void EdgeLabelsKindsAndResetMatchPinnedMutationSurface()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 1);
        var first = new GraphEdgeRef(0, 0);

        graph.SetEdgeLabel(first, 42);
        graph.SetEdgeKind(first, GraphPathEdgeKind.Exterior);
        Assert.Equal(42, graph.EdgeLabel(first));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(first));

        graph.ResetEdgeKinds();
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
    }

    [Fact]
    public void ConnectedKindPropagationAndRoundingMatchPinnedGraphOperations()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0.13d, 0.14d),
        [
            new(new Coord2(1.12d, 0.14d), new Coord2(2.12d, 0.14d), new Coord2(3.12d, 0.14d)),
            new(new Coord2(4.12d, 0.14d), new Coord2(5.12d, 0.14d), new Coord2(6.12d, 0.14d))
        ]);
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SetEdgeKindConnected(new GraphEdgeRef(1, 0), GraphPathEdgeKind.Exterior);
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Exterior, edge.Kind));

        graph.Round(0.5d);
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition(0));
        Assert.Equal(new Coord2(3d, 0d), graph.PointPosition(1));
        Assert.Equal(new Coord2(1d, 0d), graph.AllEdges().First().ControlPoints.Control1);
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
        Assert.Equal(10, result.Graph.NumPoints);
        Assert.Equal(12, result.Graph.AllEdgeRefs().Count);
        foreach (var point in new[] { new Coord2(5d, 4d), new Coord2(4d, 5d) })
        {
            var pointIndex = Enumerable.Range(0, result.Graph.NumPoints)
                .Single(index => result.Graph.PointPosition(index).DistanceTo(point) < 0.1d);
            Assert.Equal(new[] { 1, 2 }, result.Graph.EdgesForPoint(pointIndex).Select(edge => edge.Label).Order());
        }
        AssertFollowingEdgesAreConsistent(result.Graph);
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
        Assert.Equal(8, result.Graph.NumPoints);
        Assert.Equal(8, result.Graph.AllEdgeRefs().Count);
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

        Assert.Equal(12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
        var branches = Enumerable.Range(0, graph.NumPoints)
            .Where(index => graph.EdgesForPoint(index).Count() == 2).ToArray();
        Assert.Equal(4, branches.Length);
        foreach (var branch in branches)
            Assert.Equal(new[] { 1, 2 }, graph.EdgesForPoint(branch).Select(edge => edge.Label).Order());
        AssertFollowingEdgesAreConsistent(graph);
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

        Assert.Equal(2, edgesFromSharedPosition.Length);
        Assert.Single(edgesFromSharedPosition.Select(edge => edge.StartPointIndex).Distinct());
        Assert.Equal(new[] { 1, 2 }, edgesFromSharedPosition.Select(edge => edge.Label).Order());
    }

    [Fact]
    public void CollideSplitsPinnedOverlappingCircularPaths()
    {
        var firstPath = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath();
        var secondPath = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(12.9d, 5d), 4d).ToPath();

        var graph = GraphPath<Coord2, int>.FromPath(firstPath, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(secondPath, 2), 0.01d);

        Assert.Equal(10, graph.NumPoints);
        for (var pointIndex = 0; pointIndex < 4; pointIndex++)
            Assert.Single(graph.EdgesForPoint(pointIndex));
        var intersectionPoint = graph.EdgesForPoint(0).Single().EndPointIndex;
        Assert.True(intersectionPoint > 3);
        var intersectionEdges = graph.EdgesForPoint(intersectionPoint).ToArray();
        Assert.Equal(2, intersectionEdges.Length);
        var nextIntersection = intersectionEdges.Single(edge =>
            graph.EdgesForPoint(edge.EndPointIndex).Count() > 1).EndPointIndex;
        Assert.Contains(graph.EdgesForPoint(nextIntersection), edge => edge.EndPointIndex == intersectionPoint);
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
        Assert.Equal(2, tinyEdge.StartPointIndex);
        Assert.Equal(3, tinyEdge.EndPointIndex);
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
            Assert.Equal(3, tinyEdge.StartPointIndex);
            Assert.Equal(4, tinyEdge.EndPointIndex);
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
        Assert.Equal(4, tinyEdge.StartPointIndex);
        Assert.Equal(5, tinyEdge.EndPointIndex);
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
        Assert.Equal(3, tinyEdge.StartPointIndex);
        Assert.Equal(4, tinyEdge.EndPointIndex);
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

        Assert.Equal(7, graph.NumPoints);
        Assert.Single(Enumerable.Range(0, graph.NumPoints).Where(index => graph.EdgesForPoint(index).Count() > 1));
        AssertFollowingEdgesAreConsistent(graph);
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

    private static void AssertFollowingEdgesAreConsistent(GraphPath<Coord2, int> graph)
    {
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            var following = graph.GetEdge(graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }
    }
}
