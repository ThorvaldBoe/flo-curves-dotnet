using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class PathBooleanV031Tests
{
    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new(left, top))
            .LineTo(new(right, top)).LineTo(new(right, bottom)).LineTo(new(left, bottom)).LineTo(new(left, top)).Build();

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
    public void EmptyInputsRetainThePinnedArithmeticFastPathBehavior()
    {
        IBezierPath<Coord2>[] empty = [];
        IBezierPath<Coord2>[] shape = [Rectangle(0d, 0d, 5d, 5d)];

        Assert.Single(PathBooleanOperations.PathAdd<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathIntersect<Coord2>(empty, shape, 0.01d));
        Assert.Single(PathBooleanOperations.PathSubtract<Coord2>(empty, shape, 0.01d));
    }
}
