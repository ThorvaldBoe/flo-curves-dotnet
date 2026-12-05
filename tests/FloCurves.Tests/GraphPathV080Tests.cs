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
    public void CollidingCirclesPreservesOriginalSlotsAndLinksBothIntersectionPoints()
    {
        var first = GraphPath<Coord2, int>.FromPath(Circle(5d, 5d, 4d), 1);
        var second = GraphPath<Coord2, int>.FromPath(Circle(12.9d, 5d, 4d), 2);
        var graph = first.Collide(second, 0.01d);

        Assert.Equal(10, graph.NumPoints);
        for (var pointIndex = 0; pointIndex < 4; pointIndex++)
            Assert.Single(graph.EdgesForPoint(pointIndex));

        var intersectionPoint = graph.EdgesForPoint(0).Single().EndPointIndex;
        Assert.True(intersectionPoint > 3);
        var intersectionEdges = graph.EdgesForPoint(intersectionPoint).ToArray();
        Assert.Equal(2, intersectionEdges.Length);

        bool IsIntersection(int pointIndex) => graph.EdgesForPoint(pointIndex).Count() > 1;
        Assert.Contains(intersectionEdges, edge => !IsIntersection(edge.EndPointIndex));
        var followingIntersection = intersectionEdges.Single(edge => IsIntersection(edge.EndPointIndex));
        var secondIntersectionEdges = graph.EdgesForPoint(followingIntersection.EndPointIndex).ToArray();

        Assert.Contains(secondIntersectionEdges, edge => edge.EndPointIndex <= 3);
        Assert.Contains(secondIntersectionEdges, edge => edge.EndPointIndex == intersectionPoint);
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

    [Fact]
    public void SelfCollideFindsInteriorPathCrossing()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SelfCollide(0.01d);

        Assert.Equal(7, graph.NumPoints);
        Assert.Single(Enumerable.Range(0, graph.NumPoints).Where(index => graph.EdgesForPoint(index).Count() > 1));
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            var edge = graph.GetEdge(edgeRef);
            var following = graph.GetEdge(graph.FollowingEdgeRef(edgeRef));
            Assert.Equal(edge.EndPointIndex, following.StartPointIndex);
        }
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

        var slots = Enumerable.Range(0, graph.NumPoints)
            .Where(index => graph.PointPosition(index).DistanceTo(new Coord2(3d, 5d)) < 0.01d).ToArray();
        Assert.Equal(2, slots.Length);
        var outgoing = slots.SelectMany(index => graph.EdgesForPoint(index)).ToArray();
        Assert.Equal(2, outgoing.Length);
        Assert.Single(outgoing.Select(edge => edge.StartPointIndex).Distinct());
        Assert.Equal(new[] { 1, 2 }, outgoing.Select(edge => edge.Label).Order());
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

        Assert.Equal(8, graph.NumPoints);
        Assert.Equal(new[] { 2, 2, 2, 2, 0, 0, 0, 0 },
            Enumerable.Range(0, graph.NumPoints).Select(index => graph.EdgesForPoint(index).Count()));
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

        Assert.Equal(12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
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

        Assert.Equal(12, graph.NumPoints);
        Assert.Equal(16, graph.AllEdgeRefs().Count);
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
    }

    [Fact]
    public void SetEdgeKindConnectedMarksAWholeSimpleLoopAndResetClearsIt()
    {
        var graph = GraphPath<Coord2, string>.FromPath(Square(), "outline");
        var edgeRefs = graph.AllEdgeRefs();

        graph.SetEdgeKindConnected(edgeRefs[0], GraphPathEdgeKind.Interior);
        Assert.All(edgeRefs, edge => Assert.Equal(GraphPathEdgeKind.Interior, graph.EdgeKind(edge)));
        graph.SetEdgeLabel(edgeRefs[2], "updated");
        Assert.Equal("updated", graph.GetEdge(edgeRefs[2]).Label);
        Assert.Equal("outline", graph.GetEdge(edgeRefs[0].Reversed()).Label);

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
    public void SetEdgeKindConnectedStopsAtIntersectionBranches()
    {
        var firstPath = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var secondPath = BezierPathBuilder<Coord2>.Start(new(4d, 4d))
            .LineTo(new(9d, 4d)).LineTo(new(9d, 9d)).LineTo(new(4d, 9d)).LineTo(new(4d, 4d)).Build();
        var graph = GraphPath<Coord2, string>.FromPath(firstPath, "first")
            .Collide(GraphPath<Coord2, string>.FromPath(secondPath, "second"), 0.1d);

        graph.SetEdgeKindConnected(new GraphEdgeRef(0, 0), GraphPathEdgeKind.Exterior);

        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(0, 0)));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(new GraphEdgeRef(1, 0)));
        var collisionPoint = Enumerable.Range(0, graph.NumPoints)
            .Single(index => graph.PointPosition(index).DistanceTo(new Coord2(5d, 4d)) < 0.1d);
        Assert.Contains(graph.EdgesForPoint(collisionPoint), edge => edge.Kind == GraphPathEdgeKind.Uncategorised);
        Assert.Contains(graph.EdgesForPoint(collisionPoint), edge => edge.Kind == GraphPathEdgeKind.Exterior);
    }

    private static BezierPath<Coord2> Circle(double centerX, double centerY, double radius)
    {
        const double quarterTurn = Math.PI / 2d;
        var controlOffset = radius * (4d / 3d) * Math.Tan(quarterTurn / 4d);
        var segments = new PathSegment<Coord2>[4];
        var startPoint = default(Coord2);
        for (var index = 0; index < segments.Length; index++)
        {
            var startAngle = Math.PI / 4d + index * quarterTurn;
            var endAngle = startAngle + quarterTurn;
            var startX = Math.Sin(startAngle);
            var startY = Math.Cos(startAngle);
            var endX = Math.Sin(endAngle);
            var endY = Math.Cos(endAngle);
            var start = new Coord2(centerX + startX * radius, centerY + startY * radius);
            var end = new Coord2(centerX + endX * radius, centerY + endY * radius);
            var control1 = new Coord2(start.X + controlOffset * startY, start.Y - controlOffset * startX);
            var control2 = new Coord2(end.X - controlOffset * endY, end.Y + controlOffset * endX);
            if (index == 0) startPoint = start;
            segments[index] = new(control1, control2, end);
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
        Assert.Equal(2, shortEdge.StartPointIndex);
        Assert.Equal(3, shortEdge.EndPointIndex);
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
            Assert.Equal(3, shortEdge.StartPointIndex);
            Assert.Equal(4, shortEdge.EndPointIndex);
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
        Assert.Equal(4, shortEdge.StartPointIndex);
        Assert.Equal(5, shortEdge.EndPointIndex);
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
        Assert.Equal(3, shortEdge.StartPointIndex);
        Assert.Equal(4, shortEdge.EndPointIndex);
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
        var first = GraphPath<Coord2, PathLabel>.FromPath(firstPath, new PathLabel(0));
        var second = GraphPath<Coord2, PathLabel>.FromPath(secondPath, new PathLabel(1));

        var result = first.Collide(second, 0.1d);

        Assert.Equal(10, result.AllEdgeRefs().Count());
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

        Assert.Equal(10, graph.NumPoints);
        var expectedByEdge = new Dictionary<GraphEdgeRef, int>();
        foreach (var t in new[] { 0.5d, 0.1d, 0.9d, 0.01d, 0.99d, 0.001d, 0.999d })
        foreach (var edge in graph.AllEdgeRefs())
        {
            var actual = graph.EdgeCollisionCount(edge, t);
            if (actual is int count)
            {
                if (!expectedByEdge.TryGetValue(edge, out var expected)) expectedByEdge[edge] = count;
                else Assert.Equal(expected, count);
            }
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
}
