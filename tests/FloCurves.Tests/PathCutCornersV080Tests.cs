using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathCutCornersV080Tests
{
    [Fact]
    public void CutCornersPreservesThePinnedSubtractionBoundary()
    {
        var first = Rectangle(1d, 1d, 5d, 5d);
        var second = Rectangle(4d, 4d, 6d, 6d);
        var expected = new[]
        {
            new Coord2(5d, 1d), new(5d, 4d), new(4d, 4d),
            new(4d, 5d), new(1d, 5d), new(1d, 1d)
        };

        var result = PathBooleanOperations.PathSubtract<Coord2>([first], [second], 0.01d);

        var cut = Assert.Single(result);
        Assert.Equal(expected.Length, cut.Segments.Count);
        AssertEndpointsMatchCyclicallyInEitherDirection(cut, expected, 0.01d);
    }

    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new Coord2(left, top))
            .LineTo(new Coord2(right, top))
            .LineTo(new Coord2(right, bottom))
            .LineTo(new Coord2(left, bottom))
            .LineTo(new Coord2(left, top))
            .Build();

    private static void AssertEndpointsMatchCyclicallyInEitherDirection(
        BezierPath<Coord2> path, Coord2[] expected, double tolerance)
    {
        var actual = path.Segments.Select(segment => segment.EndPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        Assert.True(actual[^1].DistanceTo(path.StartPoint) <= tolerance, "Path is not closed.");

        var first = Array.FindIndex(actual, point => point.DistanceTo(expected[0]) <= tolerance);
        Assert.True(first >= 0, $"Could not find expected endpoint {expected[0]}.");
        if (actual.Length == 1) return;

        var next = (first + 1) % actual.Length;
        var previous = (first + actual.Length - 1) % actual.Length;
        var forward = expected[1].DistanceTo(actual[next]) < expected[1].DistanceTo(actual[previous]);
        for (var offset = 1; offset < actual.Length; offset++)
        {
            var index = forward
                ? (first + offset) % actual.Length
                : (first + actual.Length - offset) % actual.Length;
            Assert.InRange(expected[offset].DistanceTo(actual[index]), 0d, tolerance);
        }
    }
}
