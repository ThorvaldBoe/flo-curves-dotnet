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
    [Fact]
    public void ComplicatedSelfOverlapRemovalReturnsAnExteriorPath()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(579.952392578125, 848.2322998046875))
            .CurveTo((new Coord2(580.9503784179688, 847.3311157226563), new Coord2(579.8958129882813, 847.4636840820313)), new Coord2(579.7269897460938, 847.880615234375))
            .CurveTo((new Coord2(579.593505859375, 848.30517578125), new Coord2(579.1264038085938, 849.0411376953125)), new Coord2(579.0646362304688, 849.64892578125))
            .CurveTo((new Coord2(577.8814086914063, 850.4049072265625), new Coord2(578.8155517578125, 853.5064697265625)), new Coord2(579.9620971679688, 852.8971557617188))
            .CurveTo((new Coord2(580.7517700195313, 852.6128540039063), new Coord2(580.5936889648438, 852.1756591796875)), new Coord2(579.82666015625, 852.1787719726563))
            .CurveTo((new Coord2(578.5782470703125, 852.3163452148438), new Coord2(578.22900390625, 859.4969482421875)), new Coord2(578.1416625976563, 860.2805786132813))
            .CurveTo((new Coord2(579.2769775390625, 861.6010131835938), new Coord2(581.9407348632813, 857.04541015625)), new Coord2(580.010986328125, 854.8056640625))
            .CurveTo((new Coord2(582.6585083007813, 854.671875), new Coord2(578.6830444335938, 854.4993896484375)), new Coord2(576.0272827148438, 854.4729614257813))
            .CurveTo((new Coord2(575.8976440429688, 855.9894409179688), new Coord2(576.928466796875, 870.5877685546875)), new Coord2(577.4629516601563, 873.9253540039063))
            .CurveTo((new Coord2(579.9541015625, 874.6844482421875), new Coord2(583.33642578125, 873.74853515625)), new Coord2(580.8639526367188, 873.3152465820313))
            .CurveTo((new Coord2(582.581298828125, 871.1629028320313), new Coord2(578.4156494140625, 866.2734375)), new Coord2(576.1420288085938, 867.1937866210938))
            .CurveTo((new Coord2(575.8514404296875, 868.4409790039063), new Coord2(581.5850219726563, 885.1395263671875)), new Coord2(581.817138671875, 885.0364990234375))
            .CurveTo((new Coord2(585.2017211914063, 884.2693481445313), new Coord2(580.9660034179688, 873.0250854492188)), new Coord2(577.1375732421875, 874.58740234375))
            .CurveTo((new Coord2(576.8878173828125, 875.6769409179688), new Coord2(584.0165405273438, 892.134521484375)), new Coord2(585.7166137695313, 893.5682373046875))
            .CurveTo((new Coord2(586.0726928710938, 894.0137329101563), new Coord2(586.338134765625, 894.3269653320313)), new Coord2(586.606201171875, 894.654541015625))
            .CurveTo((new Coord2(590.0245361328125, 893.7957763671875), new Coord2(583.5659790039063, 877.0528564453125)), new Coord2(581.8451538085938, 878.669921875))
            .CurveTo((new Coord2(579.1322021484375, 880.3388671875), new Coord2(579.1969604492188, 880.3540649414063)), new Coord2(579.22119140625, 880.3956909179688))
            .CurveTo((new Coord2(579.2321166992188, 880.4144287109375), new Coord2(579.2623291015625, 880.4225463867188)), new Coord2(579.2734985351563, 880.4417114257813))
            .CurveTo((new Coord2(581.0283203125, 883.2745971679688), new Coord2(584.3287353515625, 887.9052124023438)), new Coord2(586.827392578125, 891.2733154296875))
            .CurveTo((new Coord2(588.0198974609375, 892.8840942382813), new Coord2(588.9678955078125, 894.2404174804688)), new Coord2(589.553466796875, 895.0764770507813))
            .CurveTo((new Coord2(591.9968872070313, 894.783935546875), new Coord2(591.6580810546875, 890.1458740234375)), new Coord2(587.6173706054688, 889.505859375))
            .CurveTo((new Coord2(586.9524536132813, 886.0717163085938), new Coord2(582.7312622070313, 886.6657104492188)), new Coord2(582.2239990234375, 889.3804931640625))
            .CurveTo((new Coord2(583.8734130859375, 891.468994140625), new Coord2(595.0052490234375, 898.9844360351563)), new Coord2(598.0443115234375, 899.9608764648438))
            .CurveTo((new Coord2(600.0397338867188, 901.0479736328125), new Coord2(601.4949951171875, 899.474853515625)), new Coord2(601.6517333984375, 898.8914794921875))
            .CurveTo((new Coord2(601.4926147460938, 898.7960815429688), new Coord2(601.6734008789063, 898.8751220703125)), new Coord2(601.414794921875, 898.8958129882813))
            .CurveTo((new Coord2(601.1598022460937, 898.61005859375), new Coord2(600.8198120117188, 898.229052734375)), new Coord2(600.5648193359375, 897.9432983398438))
            .CurveTo((new Coord2(600.4238891601563, 898.099365234375), new Coord2(600.2045288085938, 898.0982055664063)), new Coord2(600.1848754882813, 898.165283203125))
            .CurveTo((new Coord2(600.1288452148438, 898.01171875), new Coord2(601.2973022460938, 897.0179443359375)), new Coord2(599.201171875, 896.6677856445313))
            .CurveTo((new Coord2(596.1993408203125, 895.5221557617188), new Coord2(586.39306640625, 889.2333984375)), new Coord2(584.7064208984375, 887.3141479492188))
            .CurveTo((new Coord2(582.2571411132813, 887.6959838867188), new Coord2(581.8307495117188, 891.6290283203125)), new Coord2(585.4521484375, 891.966552734375))
            .CurveTo((new Coord2(586.3348999023438, 895.6588745117188), new Coord2(591.5681762695313, 895.923828125)), new Coord2(592.2828369140625, 893.1641235351563))
            .CurveTo((new Coord2(591.6741943359375, 892.2957153320313), new Coord2(590.6009521484375, 890.9229736328125)), new Coord2(589.4315185546875, 889.3446044921875))
            .CurveTo((new Coord2(586.8740234375, 885.8859252929688), new Coord2(583.55712890625, 881.581787109375)), new Coord2(581.8828125, 878.87548828125))
            .CurveTo((new Coord2(581.8934326171875, 878.8925170898438), new Coord2(581.901611328125, 878.8626708984375)), new Coord2(581.890625, 878.8438110351563))
            .CurveTo((new Coord2(581.8668823242188, 878.802978515625), new Coord2(581.8843994140625, 878.73681640625)), new Coord2(581.8605346679688, 878.69580078125))
            .CurveTo((new Coord2(577.6611938476563, 882.36572265625), new Coord2(588.2183837890625, 893.8323974609375)), new Coord2(588.7944946289063, 891.6168823242188))
            .CurveTo((new Coord2(589.3372802734375, 891.8733520507813), new Coord2(589.0824584960938, 891.5507202148438)), new Coord2(588.8222045898438, 891.2327270507813))
            .CurveTo((new Coord2(587.4506225585938, 888.200927734375), new Coord2(579.8250732421875, 875.5438842773438)), new Coord2(579.8422241210938, 876.18017578125))
            .CurveTo((new Coord2(576.9286499023438, 876.1892700195313), new Coord2(580.5906372070313, 884.2669067382813)), new Coord2(583.94775390625, 883.4625854492188))
            .CurveTo((new Coord2(583.9148559570313, 883.0008544921875), new Coord2(579.216064453125, 868.5027465820313)), new Coord2(579.3073120117188, 867.8202514648438))
            .CurveTo((new Coord2(577.37939453125, 866.9944458007813), new Coord2(574.9931030273438, 871.8741455078125)), new Coord2(577.4772338867188, 873.9320678710938))
            .CurveTo((new Coord2(575.3856201171875, 875.5897216796875), new Coord2(578.8990478515625, 875.3737182617188)), new Coord2(580.9719848632813, 873.3901977539063))
            .CurveTo((new Coord2(580.464111328125, 869.892578125), new Coord2(579.9021606445313, 856.1516723632813)), new Coord2(580.0052490234375, 854.7948608398438))
            .CurveTo((new Coord2(577.3517456054688, 854.7406005859375), new Coord2(573.3838500976563, 854.7532958984375)), new Coord2(576.0455932617188, 854.9674072265625))
            .CurveTo((new Coord2(574.2247924804688, 855.3988037109375), new Coord2(577.3884887695313, 863.1025390625)), new Coord2(580.003662109375, 863.5904541015625))
            .CurveTo((new Coord2(583.629150390625, 862.2855224609375), new Coord2(581.4857177734375, 849.1261596679688)), new Coord2(579.1959838867188, 849.5098266601563))
            .CurveTo((new Coord2(577.6004028320313, 849.708740234375), new Coord2(577.3341674804688, 855.0685424804688)), new Coord2(578.9075927734375, 855.1510620117188))
            .CurveTo((new Coord2(580.097900390625, 854.562255859375), new Coord2(582.2202758789063, 849.3984375)), new Coord2(581.0670776367188, 849.8407592773438))
            .CurveTo((new Coord2(581.1075439453125, 849.38232421875), new Coord2(581.0016479492188, 848.8671264648438)), new Coord2(581.1563720703125, 848.2933349609375))
            .CurveTo((new Coord2(581.5310668945313, 846.8276977539063), new Coord2(580.760498046875, 845.9767456054688)), new Coord2(579.556640625, 847.9266357421875))
            .Build();
        var removed = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);
        Assert.NotEmpty(removed);
    }


    private static BezierPath<Coord2> CreateComplicatedSelfOverlapPathOne(bool includeFailureSection)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new Coord2(562.0692138671875, 669.944580078125));
        builder = builder.CurveTo((new Coord2(562.0692138671875, 669.944580078125), new Coord2(562.0692138671875, 669.944580078125)), new Coord2(562.0692138671875, 669.944580078125));
        builder = builder.CurveTo((new Coord2(562.4200439453125, 669.9562377929688), new Coord2(562.6718139648438, 670.0160522460938)), new Coord2(562.8291015625, 670.0160522460938));
        builder = builder.CurveTo((new Coord2(562.7747802734375, 670.2525634765625), new Coord2(563.1968383789063, 669.9431762695313)), new Coord2(563.401611328125, 669.6962890625));
        builder = builder.CurveTo((new Coord2(563.218505859375, 669.447021484375), new Coord2(562.7468872070313, 668.9757690429688)), new Coord2(562.6525268554688, 669.1633911132813));
        builder = builder.CurveTo((new Coord2(562.3690185546875, 669.1181640625), new Coord2(562.02490234375, 668.9761352539063)), new Coord2(561.6610107421875, 668.9097290039063));
        builder = builder.CurveTo((new Coord2(560.6327514648438, 668.3336181640625), new Coord2(560.5078125, 668.680419921875)), new Coord2(560.7962036132813, 668.913818359375));
        builder = builder.CurveTo((new Coord2(560.7932739257813, 669.053955078125), new Coord2(560.795166015625, 668.9855346679688)), new Coord2(560.7711791992188, 669.1161499023438));
        builder = builder.CurveTo((new Coord2(560.0169067382813, 670.2783813476563), new Coord2(561.4442749023438, 669.9208984375)), new Coord2(561.7700805664063, 668.3951416015625));
        builder = builder.CurveTo((new Coord2(560.5978393554688, 668.2579956054688), new Coord2(555.1843872070313, 665.8880615234375)), new Coord2(552.6854248046875, 664.9908447265625));
        builder = builder.CurveTo((new Coord2(552.62158203125, 664.9489135742188), new Coord2(552.4188842773438, 664.8121948242188)), new Coord2(552.1951293945313, 664.701171875));
        builder = builder.CurveTo((new Coord2(552.0418090820313, 669.23193359375), new Coord2(555.0795288085938, 667.7922973632813)), new Coord2(555.9325561523438, 664.439697265625));
        builder = builder.CurveTo((new Coord2(555.8035278320313, 663.3936767578125), new Coord2(543.4547729492188, 664.566162109375)), new Coord2(541.8832397460938, 667.4561767578125));
        builder = builder.CurveTo((new Coord2(542.26611328125, 672.0006103515625), new Coord2(548.4946899414063, 670.5872192382813)), new Coord2(547.83984375, 666.5941772460938));
        builder = builder.CurveTo((new Coord2(546.2003784179688, 665.4840087890625), new Coord2(543.0369262695313, 665.3294677734375)), new Coord2(543.1106567382813, 665.9275512695313));
        builder = builder.CurveTo((new Coord2(536.3306274414063, 669.7837524414063), new Coord2(541.8121337890625, 670.9800415039063)), new Coord2(539.4649658203125, 666.6785888671875));
        builder = builder.CurveTo((new Coord2(536.6891479492188, 665.93017578125), new Coord2(534.8207397460938, 663.9938354492188)), new Coord2(533.337890625, 661.9244995117188));
        builder = builder.CurveTo((new Coord2(532.1223754882813, 662.1298828125), new Coord2(530.9287109375, 662.1915893554688)), new Coord2(534.033203125, 663.5484619140625));
        builder = builder.CurveTo((new Coord2(539.8789672851563, 669.0048828125), new Coord2(535.4338989257813, 664.3715209960938)), new Coord2(530.1646118164063, 657.32666015625));
        builder = builder.CurveTo((new Coord2(525.6614379882813, 654.2191162109375), new Coord2(526.3388671875, 656.8445434570313)), new Coord2(530.332275390625, 658.5115356445313));
        builder = builder.CurveTo((new Coord2(530.9607543945313, 663.3235473632813), new Coord2(535.1883544921875, 667.216552734375)), new Coord2(533.1292724609375, 661.65673828125));
        builder = builder.CurveTo((new Coord2(526.8078002929688, 654.7847290039063), new Coord2(527.2481689453125, 655.82421875)), new Coord2(528.5620727539063, 658.5321044921875));
        builder = builder.CurveTo((new Coord2(529.048828125, 663.075927734375), new Coord2(530.8765869140625, 662.1258544921875)), new Coord2(531.5584106445313, 659.6661987304688));
        builder = builder.CurveTo((new Coord2(530.1249389648438, 657.940185546875), new Coord2(529.1561889648438, 657.2536010742188)), new Coord2(528.7389526367188, 655.5059814453125));
        builder = builder.CurveTo((new Coord2(527.8021240234375, 654.7122192382813), new Coord2(529.899658203125, 656.5814819335938)), new Coord2(531.8333740234375, 654.7963256835938));
        builder = builder.CurveTo((new Coord2(538.0204467773438, 653.547119140625), new Coord2(542.1532592773438, 652.2764892578125)), new Coord2(544.957275390625, 652.1034545898438));
        builder = builder.CurveTo((new Coord2(545.7479858398438, 652.0574340820313), new Coord2(546.3248291015625, 651.8165283203125)), new Coord2(546.8508911132813, 651.8157958984375));
        builder = builder.CurveTo((new Coord2(548.2747802734375, 652.2127685546875), new Coord2(548.1990356445313, 651.2047119140625)), new Coord2(547.912109375, 650.8655395507813));
        builder = builder.CurveTo((new Coord2(547.7791748046875, 650.193359375), new Coord2(549.1414184570313, 650.476806640625)), new Coord2(548.0958251953125, 650.5689086914063));
        builder = builder.CurveTo((new Coord2(548.0958251953125, 650.7786865234375), new Coord2(548.0958251953125, 651.0584716796875)), new Coord2(548.0958251953125, 651.2682495117188));
        builder = builder.CurveTo((new Coord2(548.9656982421875, 651.643798828125), new Coord2(547.8914184570313, 651.3145141601563)), new Coord2(549.1207275390625, 650.8655395507813));
        builder = builder.CurveTo((new Coord2(548.8338012695313, 650.4108276367188), new Coord2(547.700927734375, 649.2344360351563)), new Coord2(546.8508911132813, 649.63134765625));
        builder = builder.CurveTo((new Coord2(546.3272705078125, 649.630615234375), new Coord2(545.5951538085938, 649.4255981445313)), new Coord2(544.8019409179688, 649.4730834960938));
        builder = builder.CurveTo((new Coord2(542.03857421875, 649.6287841796875), new Coord2(537.2066040039063, 649.3989868164063)), new Coord2(530.6641845703125, 650.7567138671875));
        builder = builder.CurveTo((new Coord2(529.2568359375, 650.2000122070313), new Coord2(525.3572998046875, 653.1232299804688)), new Coord2(525.4530639648438, 656.3499145507813));
        builder = builder.CurveTo((new Coord2(526.0859985351563, 658.6912231445313), new Coord2(527.9020385742188, 660.7957763671875)), new Coord2(529.1198120117188, 661.9281616210938));
        builder = builder.CurveTo((new Coord2(532.0623779296875, 661.90576171875), new Coord2(533.4664306640625, 660.0416259765625)), new Coord2(529.3554077148438, 657.97998046875));
        builder = builder.CurveTo((new Coord2(526.156005859375, 654.2037353515625), new Coord2(522.1826782226563, 656.4036254882813)), new Coord2(530.3896484375, 664.3438720703125));
        builder = builder.CurveTo((new Coord2(536.754150390625, 667.3721923828125), new Coord2(535.8456420898438, 660.3375854492188)), new Coord2(530.91162109375, 658.0571899414063));
        builder = builder.CurveTo((new Coord2(529.3756103515625, 652.6741333007813), new Coord2(525.1596069335938, 652.45458984375)), new Coord2(527.2052612304688, 659.278076171875));
        builder = builder.CurveTo((new Coord2(532.2788696289063, 667.9177856445313), new Coord2(540.3832397460938, 669.9564208984375)), new Coord2(534.7332763671875, 662.905029296875));
        builder = builder.CurveTo((new Coord2(532.432373046875, 658.3805541992188), new Coord2(530.3565063476563, 660.47900390625)), new Coord2(530.7684326171875, 663.4412841796875));
        if (includeFailureSection)
        {
            builder = builder.CurveTo((new Coord2(531.7405395507813, 665.5307006835938), new Coord2(535.3882446289063, 669.1942138671875)), new Coord2(538.6748046875, 669.9224853515625));
        }
        builder = builder.CurveTo((new Coord2(545.757080078125, 667.9179077148438), new Coord2(541.6903686523438, 667.3967895507813)), new Coord2(543.7351684570313, 669.8466186523438));
        builder = builder.CurveTo((new Coord2(545.7384643554688, 670.13720703125), new Coord2(545.3059692382813, 669.0546875)), new Coord2(544.8681640625, 669.27587890625));
        builder = builder.CurveTo((new Coord2(544.5274047851563, 665.6309204101563), new Coord2(545.35498046875, 665.0091552734375)), new Coord2(545.9674682617188, 668.1023559570313));
        builder = builder.CurveTo((new Coord2(544.9426879882813, 667.5361328125), new Coord2(553.4862670898438, 669.1529541015625)), new Coord2(556.2109375, 667.8751831054688));
        builder = builder.CurveTo((new Coord2(557.3668823242188, 664.4981079101563), new Coord2(550.9618530273438, 662.6256103515625)), new Coord2(549.96337890625, 666.1478271484375));
        builder = builder.CurveTo((new Coord2(551.0449829101563, 667.5820922851563), new Coord2(551.2767333984375, 667.6608276367188)), new Coord2(551.4939575195313, 667.7685546875));
        builder = builder.CurveTo((new Coord2(554.0316772460938, 668.719970703125), new Coord2(560.2760620117188, 670.0292358398438)), new Coord2(561.5628051757813, 670.177978515625));
        builder = builder.CurveTo((new Coord2(562.9513549804688, 668.7757568359375), new Coord2(560.3701782226563, 666.8861694335938)), new Coord2(559.4100952148438, 668.6519775390625));
        builder = builder.CurveTo((new Coord2(559.3812255859375, 668.7340698242188), new Coord2(559.3759765625, 668.8223876953125)), new Coord2(559.3749389648438, 668.913818359375));
        builder = builder.CurveTo((new Coord2(559.663330078125, 669.5628662109375), new Coord2(561.01806640625, 670.2659912109375)), new Coord2(561.4695434570313, 669.9596557617188));
        builder = builder.CurveTo((new Coord2(561.845458984375, 670.0281982421875), new Coord2(562.2411499023438, 669.9994506835938)), new Coord2(562.5125732421875, 670.0426025390625));
        builder = builder.CurveTo((new Coord2(562.97314453125, 670.3184814453125), new Coord2(562.8713989257813, 669.9105834960938)), new Coord2(562.6882934570313, 669.6962890625));
        builder = builder.CurveTo((new Coord2(562.89306640625, 669.4701538085938), new Coord2(563.1842041015625, 669.1715698242188)), new Coord2(562.8291015625, 669.4080810546875));
        builder = builder.CurveTo((new Coord2(562.6779174804688, 669.4080810546875), new Coord2(562.442626953125, 669.45654296875)), new Coord2(562.085693359375, 669.44482421875));
        return builder.Build();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComplicatedSelfOverlapPathOneReturnsAnExteriorPath(bool includeFailureSection)
    {
        var path = CreateComplicatedSelfOverlapPathOne(includeFailureSection);
        var removed = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);
        Assert.NotEmpty(removed);
    }

}
