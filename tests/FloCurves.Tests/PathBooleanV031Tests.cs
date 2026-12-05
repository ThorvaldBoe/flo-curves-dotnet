using FloCurves.V0_3_1.Arc;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class PathBooleanV031Tests
{
    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new(left, top))
            .LineTo(new(right, top)).LineTo(new(right, bottom)).LineTo(new(left, bottom)).LineTo(new(left, top)).Build();

    private static BezierPath<Coord2> Circle(double x, double y, double radius)
        => new Circle<Coord2>(new(x, y), radius).ToPath();

    private static BezierPath<Coord2> Polygon(params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(points[0]);
        foreach (var point in points.Skip(1)) builder.LineTo(point);
        return builder.Build();
    }

    private static void AssertPathStarts(BezierPath<Coord2> path, Coord2[] expected)
    {
        var actual = path.Segments.Select(segment => segment.EndPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        var matches = Enumerable.Range(0, actual.Length).Any(offset =>
            Enumerable.Range(0, actual.Length).All(index => actual[(offset + index) % actual.Length].DistanceTo(expected[index]) < 0.1d)
            || Enumerable.Range(0, actual.Length).All(index =>
                actual[(offset - index + actual.Length) % actual.Length].DistanceTo(expected[index]) < 0.1d));
        Assert.True(matches, $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }

    [Fact]
    public void OverlappingRectanglesProducePinnedUnionIntersectionAndDifferenceContours()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] second = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var union = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);
        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var difference = PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d);

        Assert.Single(union);
        Assert.Equal(8, union[0].Segments.Count);
        Assert.Single(intersection);
        Assert.Equal(4, intersection[0].Segments.Count);
        Assert.Single(difference);
        Assert.Equal(6, difference[0].Segments.Count);
    }

    [Fact]
    public void RectangleSubtractionCutsAnExactTopRightCornerContour()
    {
        var subject = Rectangle(1d, 1d, 5d, 5d);
        var cutter = Rectangle(4d, 4d, 6d, 6d);

        var result = Assert.Single(PathBooleanOperations.PathSubtract<Coord2>([subject], [cutter], 0.01d));

        Assert.InRange(result.StartPoint.DistanceTo(new Coord2(1d, 1d)), 0d, 0.1d);
        var endpoints = result.Segments.Select(segment => segment.EndPoint).ToArray();
        var expected = new[]
        {
            new Coord2(5d, 1d), new Coord2(5d, 4d), new Coord2(4d, 4d),
            new Coord2(4d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d)
        };
        Assert.Equal(expected.Length, endpoints.Length);
        for (var index = 0; index < expected.Length; index++)
            Assert.InRange(endpoints[index].DistanceTo(expected[index]), 0d, 0.1d);
    }

    [Fact]
    public void PathAddChainCombinesThreeOverlappingPathSets()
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
    public void PathAddChainCombinesASeriesOfOverlappingCircles()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets = Enumerable.Range(0, 4)
            .Select(index => (IEnumerable<IBezierPath<Coord2>>)[Circle(5d + index * 2d, 4d, 4d)])
            .ToArray();

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
    }

    [Fact]
    public void UnionNormalizesMixedInputWindingUsingEachSourceDirection()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] reversedSecond = [Rectangle(7.5d, 7.5d, 15d, 15d).Reversed()];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, reversedSecond, 0.01d);

        Assert.Single(result);
        Assert.Equal(8, result[0].Segments.Count);
    }

    [Fact]
    public void RemoveInteriorPointsUsesNonZeroWindingForNestedContours()
    {
        IBezierPath<Coord2>[] nested =
        [Rectangle(0d, 0d, 10d, 10d), Rectangle(2d, 2d, 8d, 8d)];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(nested, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
    }

    [Fact]
    public void RecursiveCombinationEvaluatesNestedUnionAndSubtraction()
    {
        var first = new PathCombinePaths<Coord2>([Rectangle(5d, 5d, 10d, 10d)]);
        var second = new PathCombinePaths<Coord2>([Rectangle(7.5d, 7.5d, 15d, 15d)]);
        var hole = new PathCombinePaths<Coord2>([Rectangle(8d, 8d, 9d, 9d)]);
        var expression = new PathCombineSubtract<Coord2>([new PathCombineAdd<Coord2>([first, second]), hole]);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.Equal(8, result[0].Segments.Count);
        Assert.Equal(4, result[1].Segments.Count);
    }

    [Fact]
    public void RecursiveCombinationEvaluatesSequentialIntersection()
    {
        var first = new PathCombinePaths<Coord2>([Rectangle(0d, 0d, 10d, 10d)]);
        var second = new PathCombinePaths<Coord2>([Rectangle(2d, 2d, 8d, 8d)]);
        var third = new PathCombinePaths<Coord2>([Rectangle(4d, 4d, 6d, 6d)]);
        var expression = new PathCombineIntersect<Coord2>([first, second, third]);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        var intersection = Assert.Single(result);
        Assert.Equal(4, intersection.Segments.Count);
        Assert.Contains(intersection.Segments, segment => segment.EndPoint.DistanceTo(new Coord2(4d, 4d)) < 0.01d);
        Assert.Contains(intersection.Segments, segment => segment.EndPoint.DistanceTo(new Coord2(6d, 6d)) < 0.01d);
    }

    [Fact]
    public void OverlappingCircleUnionKeepsOnlyTheSourceCircleArcs()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var path = Assert.Single(result);
        var onlyFirst = 0;
        var onlySecond = 0;
        var onBoth = 0;
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
        {
            var firstError = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d);
            var secondError = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d);
            Assert.True(firstError < 0.02d || secondError < 0.02d);
            if (firstError < 0.02d && secondError < 0.02d) onBoth++;
            else if (firstError < 0.02d) onlyFirst++;
            else if (secondError < 0.02d) onlySecond++;
        }

        Assert.Equal(2, onlyFirst);
        Assert.Equal(2, onlySecond);
        Assert.Equal(2, onBoth);
    }

    [Fact]
    public void CircleUnionHandlesNestedAndDisjointInputs()
    {
        var nested = PathBooleanOperations.PathAdd<Coord2>(
            [Circle(5d, 5d, 4d)], [Circle(5d, 5d, 3.9d)], 0.01d);
        var disjoint = PathBooleanOperations.PathAdd<Coord2>(
            [Circle(5d, 5d, 4d)], [Circle(20d, 5d, 4d)], 0.1d);

        var outer = Assert.Single(nested);
        Assert.Equal(4, outer.Segments.Count);
        Assert.Equal(2, disjoint.Count);
    }

    [Fact]
    public void IntersectingDoughnutsReturnsBothOverlapBoundaryLoops()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.1d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void SubtractionCreatesDoughnutsAndCanEraseTheEntireSubject()
    {
        var outer = PathBooleanOperations.PathSubtract<Coord2>(
            [Circle(5d, 5d, 4d)], [Circle(5d, 5d, 3.9d)], 0.01d);
        var erased = PathBooleanOperations.PathSubtract<Coord2>(
            [Circle(5d, 5d, 3.9d)], [Circle(5d, 5d, 4d)], 0.01d);

        Assert.Equal(2, outer.Count);
        Assert.All(outer, path => Assert.Equal(4, path.Segments.Count));
        Assert.Empty(erased);
    }

    [Fact]
    public void OverlappedPointCleanupPreservesEvenOddNestedLoops()
    {
        IBezierPath<Coord2>[] rings = [Circle(2d, 2d, 2d), Circle(2d, 2d, 1.5d)];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(rings, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void UnionHandlesRectanglesWithSharedBoundaryVertices()
    {
        var first = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 3d)).LineTo(new(5d, 5d))
            .LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(3d, 3d))
            .LineTo(new(5d, 3d)).LineTo(new(7d, 3d)).LineTo(new(7d, 7d))
            .LineTo(new(3d, 7d)).LineTo(new(3d, 3d)).Build();

        var result = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.01d);

        var path = Assert.Single(result);
        Assert.Equal(8, path.Segments.Count);
        var expected = new[]
        {
            new Coord2(5d, 1d), new(5d, 3d), new(7d, 3d), new(7d, 7d),
            new(3d, 7d), new(3d, 5d), new(1d, 5d), new(1d, 1d)
        };
        var actual = path.Segments.Select(segment => segment.EndPoint).ToArray();
        foreach (var point in expected)
            Assert.Contains(actual, candidate => candidate.DistanceTo(point) < 0.1d);
    }

    [Fact]
    public void SharedPointUnionsMatchAllSixPinnedWindingAndSegmentationVariants()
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
            var pairwise = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.01d);
            AssertPathStarts(Assert.Single(pairwise), expected);

            IEnumerable<IBezierPath<Coord2>>[] pathSets = [new[] { first }, new[] { second }];
            var chain = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);
            AssertPathStarts(Assert.Single(chain), expected);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void OverlappingRectangleUnionIsStableAcrossBothInputWindings(bool reverseFirst, bool reverseSecond)
    {
        BezierPath<Coord2> firstPath = Rectangle(1d, 1d, 5d, 5d);
        BezierPath<Coord2> secondPath = Rectangle(3d, 3d, 7d, 7d);
        if (reverseFirst) firstPath = firstPath.Reversed();
        if (reverseSecond) secondPath = secondPath.Reversed();

        var result = PathBooleanOperations.PathAdd<Coord2>([firstPath], [secondPath], 0.01d);

        Assert.Single(result);
        Assert.Equal(8, result[0].Segments.Count);
    }

    [Fact]
    public void RemoveInteriorPointsCleansSelfIntersectingPolygon()
    {
        var selfCrossing = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([selfCrossing], 0.1d);

        var path = Assert.Single(result);
        Assert.Equal(5, path.Segments.Count);
        var expected = new[]
        {
            new Coord2(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(3d, 3d)
        };
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
            Assert.Contains(expected, candidate => candidate.DistanceTo(point) < 0.1d);
    }

    [Fact]
    public void RemoveInteriorPointsKeepsRingOutlineThroughCrossbar()
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.5d);
        var crossbar = BezierPathBuilder<Coord2>.Start(new Coord2(0.2d, 1.9d))
            .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d)).LineTo(new(3.8d, 1.9d))
            .LineTo(new(0.2d, 1.9d)).Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([outer, inner, crossbar], 0.01d);

        var outline = Assert.Single(result);
        Assert.Equal(4, outline.Segments.Count);
        foreach (var point in outline.Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(2d, 2d)) - 2d) < 0.01d);
    }

    [Fact]
    public void RemoveInteriorPointsHandlesOffsetCrossbarRayCase()
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.7d);
        var crossbar = BezierPathBuilder<Coord2>.Start(new Coord2(0.2d, 0.9d))
            .LineTo(new(0.2d, 1.1d)).LineTo(new(3.8d, 1.1d)).LineTo(new(3.8d, 0.9d))
            .LineTo(new(0.2d, 0.9d)).Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([outer, inner, crossbar], 0.01d);

        Assert.Single(result);
    }

    [Fact]
    public void OffsetCrossbarGraphRetainsAllSixPinnedRayHits()
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.7d);
        var crossbar = BezierPathBuilder<Coord2>.Start(new Coord2(0.2d, 0.9d))
            .LineTo(new(0.2d, 1.1d)).LineTo(new(3.8d, 1.1d)).LineTo(new(3.8d, 0.9d))
            .LineTo(new(0.2d, 0.9d)).Build();
        static PathLabel Label(BezierPath<Coord2> path)
            => new(0, path.IsClockwise() ? PathDirection.Clockwise : PathDirection.Anticlockwise);

        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
            [(outer, Label(outer)), (inner, Label(inner)), (crossbar, Label(crossbar))]);
        graph.SelfCollide(0.01d);
        graph.Round(0.01d);

        var hits = graph.RayCollisions(new Coord2(0.3853378796624052d, 0.7560017173290998d),
            new Coord2(0.385337879662404d, 1.0999999999999999d));

        Assert.Equal(6, hits.Count);
    }

    [Fact]
    public void RemoveInteriorPointsKeepsTheOuterRingAcrossCrossingCrossbars()
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.5d);
        var horizontal = BezierPathBuilder<Coord2>.Start(new Coord2(0.2d, 1.9d))
            .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d)).LineTo(new(3.8d, 1.9d))
            .Build();
        var vertical = BezierPathBuilder<Coord2>.Start(new Coord2(1.9d, 0.2d))
            .LineTo(new(2.1d, 0.2d)).LineTo(new(2.1d, 3.8d)).LineTo(new(1.9d, 3.8d))
            .Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([outer, inner, horizontal, vertical], 0.01d);

        Assert.Single(result);
    }

    [Fact]
    public void RemoveOverlappedPointsPreservesCrossbarAndFloatingCrossbarLoops()
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.5d);
        var crossingCrossbar = BezierPathBuilder<Coord2>.Start(new Coord2(0.2d, 1.9d))
            .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d)).LineTo(new(3.8d, 1.9d))
            .LineTo(new(0.2d, 1.9d)).Build();
        var floatingCrossbar = BezierPathBuilder<Coord2>.Start(new Coord2(1.6d, 0.9d))
            .LineTo(new(1.6d, 1.1d)).LineTo(new(2.4d, 1.1d)).LineTo(new(2.4d, 0.9d))
            .Build();

        var overlapping = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(
            [outer, inner, crossingCrossbar], 0.01d);
        var floating = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(
            [outer, inner, floatingCrossbar], 0.01d);

        Assert.Equal(5, overlapping.Count);
        Assert.Equal(3, floating.Count);
    }

    [Fact]
    public void EmptyInputsRetainThePinnedArithmeticFastPathBehavior()
    {
        IBezierPath<Coord2>[] empty = [];
        IBezierPath<Coord2>[] shape = [Rectangle(0d, 0d, 5d, 5d)];

        Assert.Single(PathBooleanOperations.PathAdd<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathIntersect<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathSubtract<Coord2>(empty, shape, 0.01d));
    }
}
