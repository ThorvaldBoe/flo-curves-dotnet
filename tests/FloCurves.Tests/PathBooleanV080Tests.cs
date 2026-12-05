using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathBooleanV080Tests
{
    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new(left, top))
            .LineTo(new(right, top)).LineTo(new(right, bottom)).LineTo(new(left, bottom)).LineTo(new(left, top)).Build();

    private static BezierPath<Coord2> Circle(double centerX, double centerY, double radius)
    {
        var handle = radius * 0.5522847498307936d;
        return BezierPath<Coord2>.FromPoints(new(centerX + radius, centerY), new[]
        {
            new PathSegment<Coord2>(new(centerX + radius, centerY + handle), new(centerX + handle, centerY + radius), new(centerX, centerY + radius)),
            new PathSegment<Coord2>(new(centerX - handle, centerY + radius), new(centerX - radius, centerY + handle), new(centerX - radius, centerY)),
            new PathSegment<Coord2>(new(centerX - radius, centerY - handle), new(centerX - handle, centerY - radius), new(centerX, centerY - radius)),
            new PathSegment<Coord2>(new(centerX + handle, centerY - radius), new(centerX + radius, centerY - handle), new(centerX + radius, centerY))
        });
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
}
