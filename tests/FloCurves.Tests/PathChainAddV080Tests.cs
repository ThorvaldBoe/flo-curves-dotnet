using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathChainAddV080Tests
{
    [Fact]
    public void OverlappingCircleChainAddPreservesPinnedBoundaryClassificationCounts()
    {
        // Port of the pinned 0.8.0 arithmetic_chain_add.rs::add_two_overlapping_circles case.
        IBezierPath<Coord2>[] first = [new Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath()];
        IBezierPath<Coord2>[] second = [new Circle<Coord2>(new Coord2(7d, 5d), 4d).ToPath()];
        IEnumerable<IBezierPath<Coord2>>[] pathSets = [first, second];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        var union = Assert.Single(result);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond,
                $"Unexpected overlapping-circle chain-add endpoint {point}.");

            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }

        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void RectangleAddChainPreservesThePinnedBoundaryOrder()
    {
        // Port of the pinned 0.8.0 arithmetic_chain_add.rs::rectangle_add case.
        IBezierPath<Coord2>[] first = [Rectangle(1d, 1d, 5d, 5d)];
        IBezierPath<Coord2>[] second = [Rectangle(3d, 3d, 7d, 7d)];
        IEnumerable<IBezierPath<Coord2>>[] pathSets = [first, second];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        var union = Assert.Single(result);
        var expectedEndPoints = new[]
        {
            new Coord2(5d, 1d), new(5d, 3d), new(7d, 3d), new(7d, 7d),
            new(3d, 7d), new(3d, 5d), new(1d, 5d), new(1d, 1d)
        };
        var actualEndPoints = union.Segments.Select(segment => segment.EndPoint).ToArray();

        Assert.Equal(expectedEndPoints.Length, actualEndPoints.Length);
        for (var index = 0; index < expectedEndPoints.Length; index++)
            Assert.InRange(actualEndPoints[index].DistanceTo(expectedEndPoints[index]), 0d, 0.1d);
    }

    [Fact]
    public void ReversedCircleChainAddPreservesPinnedBoundaryClassificationCounts()
    {
        // Port of the pinned 0.8.0 arithmetic_chain_add.rs::add_two_overlapping_circles_with_one_reversed case.
        IBezierPath<Coord2>[] first = [new Circle<Coord2>(new Coord2(5d, 5d), 4d).ToPath()];
        IBezierPath<Coord2>[] second = [new Circle<Coord2>(new Coord2(7d, 5d), 4d).ToPath().Reversed()];
        IEnumerable<IBezierPath<Coord2>>[] pathSets = [first, second];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        var union = Assert.Single(result);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond,
                $"Unexpected reversed-circle union endpoint {point}.");

            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }

        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new Coord2(left, top))
            .LineTo(new Coord2(right, top))
            .LineTo(new Coord2(right, bottom))
            .LineTo(new Coord2(left, bottom))
            .LineTo(new Coord2(left, top))
            .Build();
}
