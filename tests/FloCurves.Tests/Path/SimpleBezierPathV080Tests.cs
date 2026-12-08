using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;
using Coord3 = FloCurves.V0_8_0.Geometry.Coord3;

namespace FloCurves.Tests.Path;

public class SimpleBezierPathV080Tests
{
    [Fact]
    public void NamedSimplePathAliasesSupportTheTupleBackedFactoriesInTwoAndThreeDimensions()
    {
        var simple2D = SimpleBezierPath.FromPoints(new Coord2(1d, 2d),
            [(new Coord2(3d, 4d), new Coord2(5d, 6d), new Coord2(7d, 8d))]);
        Assert.Equal(new Coord2(1d, 2d), simple2D.StartPoint);
        Assert.Equal(new PathSegment<Coord2>(new(3d, 4d), new(5d, 6d), new(7d, 8d)), Assert.Single(simple2D.Segments));
        Assert.IsType<SimpleBezierPath>(simple2D.WithOffset(new Coord2(2d, 1d)));
        Assert.IsType<SimpleBezierPath>(simple2D.MapPoints(point => point * 2d));

        var simple3D = SimpleBezierPath3.FromPoints(new Coord3(1d, 2d, 3d),
            [(new Coord3(4d, 5d, 6d), new Coord3(7d, 8d, 9d), new Coord3(10d, 11d, 12d))]);
        Assert.Equal(new Coord3(1d, 2d, 3d), simple3D.StartPoint);
        Assert.Equal(new PathSegment<Coord3>(new(4d, 5d, 6d), new(7d, 8d, 9d), new(10d, 11d, 12d)),
            Assert.Single(simple3D.Segments));
        Assert.IsType<SimpleBezierPath3>(simple3D.WithOffset(new Coord3(1d, 1d, 1d)));
    }
}
