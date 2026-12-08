using FloCurves;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class StreamingBezierPathTests
{
    [Fact]
    public void Version031OperationsAcceptLazySegmentsWithoutAListImplementation()
    {
        Path031.IBezierPath<StreamingPath031, Coord2> path = new StreamingPath031(new Coord2(0d, 0d));
        var expected = Segments031();

        Assert.Equal(expected, path.GetSegments());
        Assert.Equal(expected, path.Segments);
        Assert.Equal(new FloCurves.Geometry.Bounds<Coord2>(new Coord2(0d, 0d), new Coord2(2d, 1d)), path.BoundingBox<FloCurves.Geometry.Bounds<Coord2>>());
        Assert.Equal(2, path.ToCurves<FloCurves.V0_3_1.Bezier.Curve<Coord2>>().Length);

        var copy = Path031.BezierPath<Coord2>.FromPath(path);
        Assert.Equal(expected, copy.Segments);
        Assert.Equal(expected, Path031.TupleBezierPath<Coord2>.FromPath(path).Segments);
        Assert.Equal((nuint)3, Path031.GraphPath<Coord2, int>.FromPath(path, 7).NumPoints);
        var reversed = path.Reversed<Path031.BezierPath<Coord2>>();
        Assert.Equal(new Coord2(0d, 0d), reversed.StartPoint);
        Assert.Equal(new[] { new Coord2(1d, 1d), new Coord2(0d, 0d) },
            reversed.Segments.Select(segment => segment.EndPoint));
    }

    [Fact]
    public void Version080OperationsAcceptLazySegmentsWithoutAListImplementation()
    {
        Path080.IBezierPath<StreamingPath080, Coord2> path = new StreamingPath080(new Coord2(0d, 0d));
        var expected = Segments080();

        Assert.Equal(expected, path.GetSegments());
        Assert.Equal(expected, path.Segments);
        Assert.Equal(new FloCurves.Geometry.Bounds<Coord2>(new Coord2(0d, 0d), new Coord2(2d, 1d)), path.BoundingBox<FloCurves.Geometry.Bounds<Coord2>>());
        Assert.Equal(2, path.ToCurves<FloCurves.V0_8_0.Bezier.Curve<Coord2>>().Length);

        var copy = Path080.BezierPath<Coord2>.FromPath(path);
        Assert.Equal(expected, copy.Segments);
        Assert.Equal(expected, Path080.TupleBezierPath<Coord2>.FromPath(path).Segments);
        Assert.Equal((nuint)3, Path080.GraphPath<Coord2, int>.FromPath(path, 7).NumPoints);
        var reversed = path.Reversed<Path080.BezierPath<Coord2>>();
        Assert.Equal(new Coord2(2d, 1d), reversed.StartPoint);
        Assert.Equal(new[] { new Coord2(1d, 1d), new Coord2(0d, 0d) },
            reversed.Segments.Select(segment => segment.EndPoint));
    }

    private static Path031.PathSegment<Coord2>[] Segments031() =>
    [
        new(new Coord2(0.5d, 1d), new Coord2(0.75d, 1d), new Coord2(1d, 1d)),
        new(new Coord2(1.25d, 1d), new Coord2(1.5d, 1d), new Coord2(2d, 1d))
    ];

    private static Path080.PathSegment<Coord2>[] Segments080() =>
    [
        new(new Coord2(0.5d, 1d), new Coord2(0.75d, 1d), new Coord2(1d, 1d)),
        new(new Coord2(1.25d, 1d), new Coord2(1.5d, 1d), new Coord2(2d, 1d))
    ];

    private sealed class StreamingPath031(Coord2 startPoint)
        : Path031.IBezierPath<StreamingPath031, Coord2>
    {
        public Coord2 StartPoint { get; } = startPoint;
        public StreamingPath031 Clone() => new(StartPoint);
        public IEnumerable<Path031.PathSegment<Coord2>> GetSegments()
        {
            foreach (var segment in Segments031()) yield return segment;
        }
    }

    private sealed class StreamingPath080(Coord2 startPoint)
        : Path080.IBezierPath<StreamingPath080, Coord2>
    {
        public Coord2 StartPoint { get; } = startPoint;
        public StreamingPath080 Clone() => new(StartPoint);
        public IEnumerable<Path080.PathSegment<Coord2>> GetSegments()
        {
            foreach (var segment in Segments080()) yield return segment;
        }
    }
}
