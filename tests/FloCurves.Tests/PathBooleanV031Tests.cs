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
    public void EmptyInputsRetainThePinnedArithmeticFastPathBehavior()
    {
        IBezierPath<Coord2>[] empty = [];
        IBezierPath<Coord2>[] shape = [Rectangle(0d, 0d, 5d, 5d)];

        Assert.Single(PathBooleanOperations.PathAdd<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathIntersect<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathSubtract<Coord2>(empty, shape, 0.01d));
    }
}
