using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;
using Xunit.Sdk;

namespace FloCurves.Tests;

public class PathCheckHelpersV080Tests
{
    private const double Tolerance = 0.1d;

    private static BezierPath<Coord2> Rectangle(Coord2 start, params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(start);
        foreach (var point in points) builder.LineTo(point);
        return builder.Build();
    }

    private static (Coord2 Control1, Coord2 Control2, Coord2 EndPoint)[] Segments(BezierPath<Coord2> path)
        => path.Segments.Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)).ToArray();

    private static void AssertEndPointsInOrder(BezierPath<Coord2> path, Coord2[] expected, double tolerance)
    {
        var actual = path.Segments.Select(segment => segment.EndPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        Assert.NotEmpty(actual);
        Assert.True(actual[^1].DistanceTo(path.StartPoint) < tolerance, "Path is not closed.");

        var first = Array.FindIndex(actual, point => point.DistanceTo(expected[0]) <= tolerance);
        Assert.True(first >= 0, $"Could not find first point {expected[0]}.");
        if (actual.Length == 1) return;

        var next = (first + 1) % actual.Length;
        var previous = (first + actual.Length - 1) % actual.Length;
        var forward = expected[1].DistanceTo(actual[next]) < expected[1].DistanceTo(actual[previous]);
        for (var offset = 1; offset < actual.Length; offset++)
        {
            var index = forward
                ? (first + offset) % actual.Length
                : (first + actual.Length - offset) % actual.Length;
            Assert.True(expected[offset].DistanceTo(actual[index]) <= tolerance,
                $"Endpoint {offset} differs: expected {expected[offset]}, got {actual[index]}.");
        }
    }

    internal static void AssertPointsInOrder(
        BezierPath<Coord2> path,
        (Coord2 Control1, Coord2 Control2, Coord2 EndPoint)[] expected,
        double tolerance)
    {
        var actual = Segments(path);
        Assert.Equal(expected.Length, actual.Length);
        Assert.NotEmpty(actual);
        Assert.True(actual[^1].EndPoint.DistanceTo(path.StartPoint) < tolerance, "Path is not closed.");

        var first = Array.FindIndex(actual, point => point.EndPoint.DistanceTo(expected[0].EndPoint) <= tolerance);
        Assert.True(first >= 0, $"Could not find first endpoint {expected[0].EndPoint}.");
        if (actual.Length == 1) return;

        var next = (first + 1) % actual.Length;
        var previous = (first + actual.Length - 1) % actual.Length;
        var forward = expected[1].EndPoint.DistanceTo(actual[next].EndPoint)
            < expected[1].EndPoint.DistanceTo(actual[previous].EndPoint);

        for (var offset = 0; offset < actual.Length; offset++)
        {
            var index = forward
                ? (first + offset) % actual.Length
                : (first + actual.Length - offset) % actual.Length;
            var expectedSegment = forward ? expected[offset] : expected[(offset + 1) % expected.Length];
            var expectedControl1 = forward ? expectedSegment.Control1 : expectedSegment.Control2;
            var expectedControl2 = forward ? expectedSegment.Control2 : expectedSegment.Control1;
            Assert.True(expectedControl1.DistanceTo(actual[index].Control1) <= tolerance,
                $"Segment {offset} control 1 differs.");
            Assert.True(expectedControl2.DistanceTo(actual[index].Control2) <= tolerance,
                $"Segment {offset} control 2 differs.");
            Assert.True(expected[offset].EndPoint.DistanceTo(actual[index].EndPoint) <= tolerance,
                $"Segment {offset} endpoint differs.");
        }
    }

    [Fact]
    public void EndPointsMatchForwardWithoutOffset() => AssertEndPointsInOrder(
        Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d)),
        [new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d)], Tolerance);

    [Fact]
    public void EndPointsMatchBackwardsWithoutOffset() => AssertEndPointsInOrder(
        Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d)),
        [new(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d)], Tolerance);

    [Fact]
    public void EndPointsMatchForwardFromRotatedStart() => AssertEndPointsInOrder(
        Rectangle(new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d), new(5d, 1d)),
        [new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d)], Tolerance);

    [Fact]
    public void DifferentEndpointOrderIsRejected()
    {
        var path = Rectangle(new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d), new(5d, 1d));
        Assert.ThrowsAny<XunitException>(() => AssertEndPointsInOrder(path,
            [new(1d, 1d), new(5d, 1d), new(5d, 1d), new(1d, 5d)], Tolerance));
    }

    [Fact]
    public void ControlPointsMatchForwardWithoutOffset()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var expected = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        AssertPointsInOrder(path, Segments(expected), Tolerance);
    }

    [Fact]
    public void ControlPointsMatchForwardWithRotatedStart()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var expected = Rectangle(new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d), new(5d, 1d));
        AssertPointsInOrder(path, Segments(expected), Tolerance);
    }

    [Fact]
    public void ControlPointsMatchBackwardsWithoutOffset()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var expected = Rectangle(new(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(1d, 1d));
        AssertPointsInOrder(path, Segments(expected), Tolerance);
    }

    [Fact]
    public void ControlPointsMatchBackwardsWithRotatedStart()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var expected = Rectangle(new(1d, 5d), new(5d, 5d), new(5d, 1d), new(1d, 1d), new(1d, 5d));
        AssertPointsInOrder(path, Segments(expected), Tolerance);
    }

    [Fact]
    public void DifferentBackwardsEndpointOrderIsRejected()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var wrong = Rectangle(new(1d, 1d), new(1d, 5d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        Assert.ThrowsAny<XunitException>(() => AssertPointsInOrder(path, Segments(wrong), Tolerance));
    }

    [Fact]
    public void DifferentForwardControlPointsAreRejected()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var wrong = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).CurveTo((new(10d, 10d), new(20d, 20d)), new(5d, 5d))
            .LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        Assert.ThrowsAny<XunitException>(() => AssertPointsInOrder(path, Segments(wrong), Tolerance));
    }

    [Fact]
    public void DifferentBackwardsControlPointsAreRejected()
    {
        var path = Rectangle(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var wrong = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).CurveTo((new(10d, 10d), new(20d, 20d)), new(5d, 5d))
            .LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        Assert.ThrowsAny<XunitException>(() => AssertPointsInOrder(path, Segments(wrong), Tolerance));
    }
}
