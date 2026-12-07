using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathStrokingFactoryV080Tests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StrokePathReturnsCallerSelectedFactory(bool removeInteriorPoints)
    {
        var source = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).Build();
        var options = new StrokeOptions();
        if (removeInteriorPoints) options = options.WithRemoveInteriorPoints();

        var strokes = PathStroking.StrokePath<TupleBezierPath<Coord2>, Coord2>(source, 2d, options);

        var stroke = Assert.Single(strokes);
        Assert.NotEmpty(stroke.CubicSegments);
        Assert.Equal(stroke.StartPoint, stroke.CubicSegments[^1].EndPoint);
    }
}
