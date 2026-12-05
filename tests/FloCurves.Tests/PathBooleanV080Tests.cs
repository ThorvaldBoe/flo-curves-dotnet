using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathBooleanV080Tests
{
    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new(left, top))
            .LineTo(new(right, top)).LineTo(new(right, bottom)).LineTo(new(left, bottom)).LineTo(new(left, top)).Build();

    private static BezierPath<Coord2> Polygon(params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(points[0]);
        foreach (var point in points.Skip(1)) builder.LineTo(point);
        return builder.Build();
    }

    private static BezierPath<Coord2> NarrowJitteredSpike(int numPoints, double xBand)
    {
        ulong state = 0x2545_F491_4F6C_DD1D;
        double NextJitter()
        {
            var value = state;
            value ^= value << 13;
            value ^= value >> 7;
            value ^= value << 17;
            state = value;
            return (value >> 11) / (double)(1UL << 53);
        }

        var builder = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d));
        for (var index = 0; index < numPoints; index++)
            builder.LineTo(new Coord2(NextJitter() * xBand, index * 0.5d + 1d));

        return builder.LineTo(new Coord2(xBand + 5d, numPoints * 0.5d + 1d))
            .LineTo(new Coord2(xBand + 5d, 0d))
            .LineTo(new Coord2(0d, 0d))
            .Build();
    }

    [Fact]
    public void PathAdditionHandlesManyNearAlignedJitteredPoints()
    {
        var spike = NarrowJitteredSpike(120, 0.05d);
        var other = Polygon(new Coord2(-1d, -1d), new Coord2(2d, -1d), new Coord2(2d, 70d),
            new Coord2(-1d, 70d), new Coord2(-1d, -1d));

        var combined = PathBooleanOperations.PathAdd<Coord2>([spike], [other], 0.01d);

        Assert.NotEmpty(combined);
    }

    [Fact]
    public void PathSubtractionHandlesManyNearAlignedJitteredPoints()
    {
        var spike = NarrowJitteredSpike(120, 0.05d);
        var other = Polygon(new Coord2(-1d, 10d), new Coord2(2d, 10d), new Coord2(2d, 40d),
            new Coord2(-1d, 40d), new Coord2(-1d, 10d));

        var combined = PathBooleanOperations.PathSubtract<Coord2>([spike], [other], 0.01d);

        Assert.NotEmpty(combined);
    }

    private static void AssertPathStarts(BezierPath<Coord2> path, Coord2[] expected)
    {
        var actual = path.ToCurves().Select(curve => curve.StartPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        var matches = Enumerable.Range(0, actual.Length).Any(offset =>
            Enumerable.Range(0, actual.Length).All(index => actual[(offset + index) % actual.Length] == expected[index])
            || Enumerable.Range(0, actual.Length).All(index =>
                actual[(offset - index + actual.Length) % actual.Length] == expected[index]));
        Assert.True(matches, $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }

    private static BezierPath<Coord2> Circle(double centerX, double centerY, double radius)
    {
        var theta = Math.PI / 2d;
        var ratio = (4d / 3d) * Math.Tan(theta / 4d);
        var segments = new PathSegment<Coord2>[4];
        var startPoint = default(Coord2);
        for (var index = 0; index < segments.Length; index++)
        {
            var startAngle = Math.PI / 4d + index * theta;
            var endAngle = startAngle + theta;
            var nx0 = Math.Sin(startAngle);
            var ny0 = Math.Cos(startAngle);
            var nx1 = Math.Sin(endAngle);
            var ny1 = Math.Cos(endAngle);
            var start = new Coord2(centerX + nx0 * radius, centerY + ny0 * radius);
            var end = new Coord2(centerX + nx1 * radius, centerY + ny1 * radius);
            var control1 = new Coord2(start.X + radius * ratio * ny0, start.Y - radius * ratio * nx0);
            var control2 = new Coord2(end.X - radius * ratio * ny1, end.Y + radius * ratio * nx1);
            if (index == 0) startPoint = start;
            segments[index] = new(control1, control2, end);
        }
        return BezierPath<Coord2>.FromPoints(startPoint, segments);
    }

    private static GraphPath<Coord2, PathLabel> BuildOffsetCrossbarGraph(double right = 3.8d)
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.7d);
        var crossbar = BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
            .LineTo(new(0.2d, 1.1d)).LineTo(new(right, 1.1d))
            .LineTo(new(right, 0.9d)).LineTo(new(0.2d, 0.9d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
        [
            (outer, new PathLabel(0)),
            (inner, new PathLabel(0)),
            (crossbar, new PathLabel(0))
        ]);
        graph.SelfCollide(0.01d);
        graph.Round(0.01d);
        return graph;
    }

    [Fact]
    public void PathCutSplitsOverlappingRectanglesIntoInteriorAndExteriorLoops()
    {
        var cut = PathBooleanOperations.PathCut<Coord2>(
            new IBezierPath<Coord2>[] { Rectangle(5d, 5d, 10d, 10d) },
            new IBezierPath<Coord2>[] { Rectangle(7.5d, 7.5d, 15d, 15d) }, 0.01d);

        Assert.Single(cut.InteriorPath);
        Assert.Single(cut.ExteriorPath);
        Assert.Equal(4, cut.InteriorPath[0].Segments.Count);
        Assert.Equal(6, cut.ExteriorPath[0].Segments.Count);
    }

    [Fact]
    public void PathAddReturnsSingleUnionLoopForOverlappingRectangles()
    {
        var result = PathBooleanOperations.PathAdd<Coord2>(
            new IBezierPath<Coord2>[] { Rectangle(5d, 5d, 10d, 10d) },
            new IBezierPath<Coord2>[] { Rectangle(7.5d, 7.5d, 15d, 15d) }, 0.01d);

        Assert.Single(result);
        Assert.Equal(8, result[0].Segments.Count);
    }

    [Fact]
    public void PathIntersectAndSubtractRespectOverlappingRectangleBoundaries()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] second = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var subtraction = PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d);

        Assert.Single(intersection);
        Assert.Equal(4, intersection[0].Segments.Count);
        Assert.Single(subtraction);
        Assert.Equal(6, subtraction[0].Segments.Count);
    }

    [Fact]
    public void PathArithmeticHandlesCoincidentRectangles()
    {
        IBezierPath<Coord2>[] first = [Rectangle(1d, 1d, 5d, 5d)];
        IBezierPath<Coord2>[] second = [Rectangle(1d, 1d, 5d, 5d)];

        var union = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);
        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var subtraction = PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d);

        Assert.Single(union);
        Assert.Equal(4, union[0].Segments.Count);
        Assert.Single(intersection);
        Assert.Equal(4, intersection[0].Segments.Count);
        Assert.Empty(subtraction);
    }

    [Fact]
    public void PathFullIntersectReturnsOverlapAndBothRemainders()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] second = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.01d);

        Assert.Single(result.IntersectingPath);
        Assert.Equal(4, result.IntersectingPath[0].Segments.Count);
        Assert.Single(result.ExteriorPath1);
        Assert.Equal(6, result.ExteriorPath1[0].Segments.Count);
        Assert.Single(result.ExteriorPath2);
        Assert.Equal(6, result.ExteriorPath2[0].Segments.Count);
    }

    [Fact]
    public void PathAddChainCombinesThreePathSets()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Rectangle(0d, 0d, 4d, 4d) },
            new IBezierPath<Coord2>[] { Rectangle(3d, 0d, 7d, 4d) },
            new IBezierPath<Coord2>[] { Rectangle(6d, 0d, 10d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(12, result[0].Segments.Count);
    }

    [Fact]
    public void PathCombinationEvaluatesNestedAddAndSubtractExpressions()
    {
        var first = new PathCombinePaths<Coord2>([Rectangle(5d, 5d, 10d, 10d)]);
        var second = new PathCombinePaths<Coord2>([Rectangle(7.5d, 7.5d, 15d, 15d)]);
        var third = new PathCombinePaths<Coord2>([Rectangle(8d, 8d, 9d, 9d)]);
        var expression = new PathCombineSubtract<Coord2>([new PathCombineAdd<Coord2>([first, second]), third]);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.Equal(8, result[0].Segments.Count);
        Assert.Equal(4, result[1].Segments.Count);
    }

    [Fact]
    public void RemoveInteriorPointsFillsTheCenterOfNestedLoops()
    {
        IBezierPath<Coord2>[] rings = [Circle(2d, 2d, 2d), Circle(2d, 2d, 1.5d)];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(rings, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        var actualPoints = result[0].Segments.Select(segment => segment.EndPoint).ToArray();
        foreach (var sourcePoint in rings[0].Segments.Select(segment => segment.EndPoint))
            Assert.Contains(actualPoints, point => point.DistanceTo(sourcePoint) < 0.01d);
    }

    [Fact]
    public void RemoveOverlappedPointsPreservesEvenOddNestedLoops()
    {
        IBezierPath<Coord2>[] rings = [Circle(2d, 2d, 2d), Circle(2d, 2d, 1.5d)];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(rings, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.Equal(4, result[0].Segments.Count);
        Assert.Equal(4, result[1].Segments.Count);
    }

    [Fact]
    public void RemoveInteriorPointsCleansASelfIntersectingPolygon()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.1d);

        Assert.Single(result);
        Assert.Equal(5, result[0].Segments.Count);
        var expected = new[]
        {
            new Coord2(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(3d, 3d)
        };
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.Contains(expected, source => source.DistanceTo(point) < 0.1d);
    }

    [Fact]
    public void RemoveInteriorPointsHealsTheRingAroundAnOverlappingCrossbar()
    {
        var outer = Circle(2d, 2d, 2d);
        IBezierPath<Coord2>[] shapes =
        [
            outer,
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 1.9d))
                .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d))
                .LineTo(new(3.8d, 1.9d)).LineTo(new(0.2d, 1.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.Contains(outer.Segments, segment => segment.EndPoint.DistanceTo(point) < 0.01d);
    }

    [Fact]
    public void RemoveOverlappedPointsSplitsRingAndCrossbarIntoFiveLoops()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 1.9d))
                .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d))
                .LineTo(new(3.8d, 1.9d)).LineTo(new(0.2d, 1.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(shapes, 0.01d);

        Assert.Equal(5, result.Count);
    }

    [Fact]
    public void RemoveInteriorPointsHandlesAnOffsetCrossbarWithoutDuplicateIntersections()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.7d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
                .LineTo(new(0.2d, 1.1d)).LineTo(new(3.8d, 1.1d))
                .LineTo(new(3.8d, 0.9d)).LineTo(new(0.2d, 0.9d)).Build()
        ];

        Assert.Single(PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d));
    }

    [Fact]
    public void OffsetCrossbarGraphRoundKeepsDistinctPointsAtTheAccuracyBoundary()
    {
        var graph = BuildOffsetCrossbarGraph();
        var points = Enumerable.Range(0, graph.NumPoints).Select(graph.PointPosition).ToArray();
        var minimumSeparation = double.PositiveInfinity;
        for (var first = 0; first < points.Length; first++)
        for (var second = first + 1; second < points.Length; second++)
            minimumSeparation = Math.Min(minimumSeparation, points[first].DistanceTo(points[second]));

        Assert.InRange(minimumSeparation, 0.01d - 3e-14d, 0.01d + 3e-14d);
    }

    [Fact]
    public void OffsetCrossbarRayCaseKeepsSixIntersectionsAfterGraphRounding()
    {
        var graph = BuildOffsetCrossbarGraph();

        var hits = graph.RayCollisions(
            new(0.3853378796624052d, 0.7560017173290998d),
            new(0.385337879662404d, 1.0999999999999999d));

        Assert.Equal(6, hits.Count);
    }

    [Fact]
    public void RemoveInteriorPointsHandlesLongerOffsetCrossbar()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.7d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
                .LineTo(new(0.2d, 1.1d)).LineTo(new(4d, 1.1d))
                .LineTo(new(4d, 0.9d)).LineTo(new(0.2d, 0.9d)).Build()
        ];

        Assert.Single(PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d));
    }

    [Fact]
    public void PathFullIntersectSplitsPartiallyOverlappingCircles()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        Assert.Single(result.IntersectingPath);
        Assert.Single(result.ExteriorPath1);
        Assert.Single(result.ExteriorPath2);
    }

    [Fact]
    public void PathFullIntersectReturnsNestedCircleRemainderAsTwoLoops()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 3.5d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        Assert.Single(result.IntersectingPath);
        Assert.Equal(2, result.ExteriorPath1.Count);
        Assert.Empty(result.ExteriorPath2);
    }

    [Fact]
    public void PathFullIntersectSeparatesDisjointCirclesIntoTheirSourceRemainders()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(15d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        Assert.Empty(result.IntersectingPath);
        var exterior1 = Assert.Single(result.ExteriorPath1);
        var exterior2 = Assert.Single(result.ExteriorPath2);
        Assert.Equal(4, exterior1.Segments.Count);
        Assert.Equal(4, exterior2.Segments.Count);
    }

    [Fact]
    public void PathFullIntersectAssignsNestedCircleRemainderToSecondInput()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 3.5d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        Assert.Single(result.IntersectingPath);
        Assert.Empty(result.ExteriorPath1);
        Assert.Equal(2, result.ExteriorPath2.Count);
    }

    [Fact]
    public void PathFullIntersectReturnsIdenticalCircleAsOnlyTheSharedPath()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        var shared = Assert.Single(result.IntersectingPath);
        Assert.Equal(4, shared.Segments.Count);
        Assert.Empty(result.ExteriorPath1);
        Assert.Empty(result.ExteriorPath2);
    }

    [Fact]
    public void PathAddKeepsOnlyTheOuterArcsOfOverlappingCircles()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        Assert.Equal(6, result[0].Segments.Count);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathSubtractKeepsPinnedOverlappingCircleArcCounts()
    {
        IBezierPath<Coord2>[] subject = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] cutter = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        var path = Assert.Single(result);
        var pointsOnSubject = 0;
        var pointsOnCutter = 0;
        var pointsOnBoth = 0;
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
        {
            var onSubject = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onCutter = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onSubject || onCutter, $"Unexpected difference vertex {point}.");
            if (onSubject && onCutter) pointsOnBoth++;
            else if (onSubject) pointsOnSubject++;
            else pointsOnCutter++;
        }

        Assert.Equal(2, pointsOnSubject);
        Assert.Equal(2, pointsOnCutter);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddCollapsesIdenticalCirclesToOneFourSegmentBoundary()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d);
    }

    [Fact]
    public void PathAddMergesNearlyCoincidentCircleBoundaries()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5.01d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.1d
                || Math.Abs(point.DistanceTo(new Coord2(5.01d, 5d)) - 4d) < 0.1d);
    }

    [Fact]
    public void BooleanOperationsKeepDisjointRectanglesSeparate()
    {
        IBezierPath<Coord2>[] first = [Rectangle(0d, 0d, 2d, 2d)];
        IBezierPath<Coord2>[] second = [Rectangle(5d, 0d, 7d, 2d)];

        var union = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);
        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var fullIntersection = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.01d);

        Assert.Equal(2, union.Count);
        Assert.Empty(intersection);
        Assert.Empty(fullIntersection.IntersectingPath);
        Assert.Single(fullIntersection.ExteriorPath1);
        Assert.Single(fullIntersection.ExteriorPath2);
    }

    [Fact]
    public void SubtractingAnInteriorRectangleProducesAnOuterLoopAndHole()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(0d, 0d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(3d, 3d, 7d, 7d)];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void CuttingWithAContainingRectangleReturnsOnlyInteriorPath()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(3d, 3d, 7d, 7d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(0d, 0d, 10d, 10d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result.InteriorPath);
        Assert.Empty(result.ExteriorPath);
        Assert.Equal(4, result.InteriorPath[0].Segments.Count);
    }

    [Fact]
    public void CuttingWithADisjointRectangleKeepsTheSubjectAsExterior()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(15d, 15d, 20d, 20d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Empty(result.InteriorPath);
        Assert.Single(result.ExteriorPath);
        Assert.Equal(4, result.ExteriorPath[0].Segments.Count);
    }

    [Fact]
    public void CenteredCutProducesAnInteriorLoopAndTwoExteriorLoops()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(6d, 6d, 9d, 9d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result.InteriorPath);
        Assert.Equal(2, result.ExteriorPath.Count);
        Assert.Equal(4, result.InteriorPath[0].Segments.Count);
        Assert.All(result.ExteriorPath, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void SharedPointRectangleUnionsMatchAllPinnedWindingVariants()
    {
        var firstA = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 3d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var secondA = Polygon(new(3d, 3d), new(5d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 3d));
        var firstB = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(3d, 5d), new(1d, 5d), new(1d, 1d));
        var secondB = Polygon(new(3d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 5d), new(3d, 3d));
        var firstC = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 3d), new(5d, 5d), new(3d, 5d), new(1d, 5d), new(1d, 1d));
        var secondC = Polygon(new(3d, 3d), new(5d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 5d), new(3d, 3d));
        var expectedA = new[]
        {
            new Coord2(5d, 1d), new(5d, 3d), new(7d, 3d), new(7d, 7d),
            new(3d, 7d), new(3d, 5d), new(1d, 5d), new(1d, 1d)
        };
        var expectedB = new[]
        {
            new Coord2(1d, 5d), new(3d, 5d), new(3d, 7d), new(7d, 7d),
            new(7d, 3d), new(5d, 3d), new(5d, 1d), new(1d, 1d)
        };
        var cases = new (IBezierPath<Coord2> First, IBezierPath<Coord2> Second, Coord2[] Expected)[]
        {
            (firstA, secondA, expectedA),
            (firstB, secondB, expectedA),
            (firstC, secondC, expectedA),
            (firstC, secondC.Reversed(), expectedA),
            (firstC.Reversed(), secondC, expectedB),
            (firstC.Reversed(), Rectangle(3d, 3d, 7d, 7d), expectedB)
        };

        foreach (var (first, second, expected) in cases)
        {
            var result = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.01d);
            Assert.Single(result);
            AssertPathStarts(result[0], expected);

            IEnumerable<IBezierPath<Coord2>>[] pathSets = [new[] { first }, new[] { second }];
            var chainResult = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);
            Assert.Single(chainResult);
            AssertPathStarts(chainResult[0], expected);
        }
    }

    [Fact]
    public void IntersectingTwoDoughnutsProducesTwoOverlappingBandLoops()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.1d);
        var fullIntersection = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);

        Assert.Equal(2, intersection.Count);
        Assert.Equal(2, fullIntersection.IntersectingPath.Count);
    }

    [Fact]
    public void ChainAddingTwoDoughnutsProducesFourBoundaryLoops()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d) },
            new IBezierPath<Coord2>[] { Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.09d);

        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void PathAddOfTwoDoughnutsProducesFourBoundaryLoops()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.09d);

        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void ChainAddOfNestedCirclesKeepsTheOuterBoundary()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 3.9d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d), 0d, 0.01d);
    }

    [Fact]
    public void ChainAddKeepsSeparatedCirclesAsTwoComponents()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(20d, 5d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.1d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
        foreach (var path in result)
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.1d
                || Math.Abs(point.DistanceTo(new Coord2(20d, 5d)) - 4d) < 0.1d);
    }

    [Fact]
    public void ChainAddNormalizesAnInputWithReversedWinding()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(7d, 5d, 4d).Reversed() }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(6, result[0].Segments.Count);
    }

    [Fact]
    public void ChainAddPreservesBothBoundariesAtANearTangentCircleOverlap()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(12.9d, 5d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(12.9d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected near-tangent union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(4, pointsOnFirst);
        Assert.Equal(4, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddHandlesLargeCloseCircleCoordinates()
    {
        IBezierPath<Coord2>[] first = [Circle(496.9997044935593d, 5d, 300d)];
        IBezierPath<Coord2>[] second = [Circle(503.0002955064407d, 5d, 300d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(500d, 5d)) - 300d), 0d, 10d);
    }
}
