using Path031 = FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests.Path;

public class BezierPathV031Tests
{
    [Fact]
    public void ConvertsPathSegmentsToConnectedCurvesAndEmptyPathToNoCurves()
    {
        var path = Path031.BezierPath<Coord2>.FromPoints(new(10d, 11d), new[]
        {
            new Path031.PathSegment<Coord2>(new(15d, 16d), new(17d, 18d), new(19d, 20d)),
            new Path031.PathSegment<Coord2>(new(21d, 22d), new(23d, 24d), new(25d, 26d))
        });
        var curves = path.ToCurves();
        Assert.Equal(2, curves.Length);
        Assert.Equal(new Coord2(10d, 11d), curves[0].StartPoint);
        Assert.Equal(new Coord2(15d, 16d), curves[0].ControlPoints.Control1);
        Assert.Equal(new Coord2(17d, 18d), curves[0].ControlPoints.Control2);
        Assert.Equal(new Coord2(19d, 20d), curves[0].EndPoint);
        Assert.Equal(new Coord2(19d, 20d), curves[1].StartPoint);
        Assert.Equal(new Coord2(25d, 26d), curves[1].EndPoint);
        Assert.Equal(path.StartPoint, Path031.BezierPath<Coord2>.FromPath(path).StartPoint);
        Assert.Empty(Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path031.PathSegment<Coord2>>()).ToCurves());
        Assert.Empty(Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<Path031.PathSegment<Coord2>>()).Reversed().Segments);
    }

    [Fact]
    public void ReversesClosedAndOpenPathsAndSwapsControlPointOrder()
    {
        var closed = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        var reversedClosed = closed.Reversed();
        Assert.Equal(new Coord2(1d, 1d), reversedClosed.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 1d), new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedClosed.Segments.Select(segment => segment.EndPoint));

        var open = Path031.BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).Build();
        var reversedOpen = open.Reversed();
        // 0.3.1's pinned implementation retains the original start point on open paths.
        Assert.Equal(new Coord2(1d, 1d), reversedOpen.StartPoint);
        Assert.Equal(new[] { new Coord2(5d, 5d), new Coord2(1d, 5d), new Coord2(1d, 1d) },
            reversedOpen.Segments.Select(segment => segment.EndPoint));

        var cubic = Path031.BezierPath<Coord2>.FromPoints(new(0d, 0d),
            new[] { new Path031.PathSegment<Coord2>(new(1d, 2d), new(3d, 4d), new(5d, 6d)) });
        var reversedCubic = cubic.Reversed();
        Assert.Equal(new Coord2(3d, 4d), reversedCubic.Segments[0].Control1);
        Assert.Equal(new Coord2(1d, 2d), reversedCubic.Segments[0].Control2);
    }

    [Fact]
    public void BuilderCreatesRustCompatibleLineAndCubicSegments()
    {
        var path = Path031.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(3d, 0d)).CurveTo((new(4d, 1d), new(5d, 1d)), new(6d, 0d)).Build();
        Assert.Equal(new Coord2(1.0002d, 0d), path.Segments[0].Control1);
        Assert.InRange(Math.Abs(path.Segments[0].Control2.X - 2.0001d), 0d, 1e-12d);
        Assert.Equal(new Coord2(4d, 1d), path.Segments[1].Control1);
        Assert.Equal(new Coord2(5d, 1d), path.Segments[1].Control2);
    }

}
