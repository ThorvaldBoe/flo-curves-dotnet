using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class BezierPathMappingV031Tests
{
    [Fact]
    public void MapPointsPreservesFactoryTypeAndMapsEveryPathPoint()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(1d, 2d),
        [
            new PathSegment<Coord2>(new Coord2(2d, 4d), new Coord2(4d, 5d), new Coord2(7d, 8d))
        ]);

        var mapped = path.MapPoints<TupleBezierPath<Coord2>>(
            point => new Coord2(point.X * 3d, point.Y * 2d));

        Assert.Equal(new Coord2(3d, 4d), mapped.StartPoint);
        Assert.Equal(new PathSegment<Coord2>(new(6d, 8d), new(12d, 10d), new(21d, 16d)), Assert.Single(mapped.Segments));
    }

    [Fact]
    public void WithOffsetPreservesFactoryTypeAndOffsetsEveryPathPoint()
    {
        var path = TupleBezierPath<Coord2>.FromPoints(new Coord2(1d, 2d),
        [
            new PathSegment<Coord2>(new Coord2(2d, 4d), new Coord2(4d, 5d), new Coord2(7d, 8d))
        ]);

        var offset = IBezierPathOperations.WithOffset<Coord2, BezierPath<Coord2>>(path, new Coord2(-2d, 3d));

        Assert.Equal(new Coord2(-1d, 5d), offset.StartPoint);
        Assert.Equal(new PathSegment<Coord2>(new(0d, 7d), new(2d, 8d), new(5d, 11d)), Assert.Single(offset.Segments));
    }
}
