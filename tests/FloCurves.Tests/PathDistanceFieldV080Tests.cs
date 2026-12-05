using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class PathDistanceFieldV080Tests
{
    [Fact]
    public void CirclePathProducesNegativeInteriorAndPositiveExteriorDistances()
    {
        var path = new Circle<Coord2>(new Coord2(128d, 128d), 80d).ToPath();
        var field = PathDistanceField<Coord2>.FromPath(new IBezierPath<Coord2>[] { path }, new ContourSize(256, 256));

        Assert.True(field.DistanceAtPoint(new ContourPosition(128, 128)) < -79d);
        Assert.True(field.DistanceAtPoint(new ContourPosition(0, 0)) > 90d);
        Assert.Equal(new ContourSize(256, 256), field.FieldSize);
        Assert.Equal(field.FieldSize, field.AsContour.Size);
        for (var y = 0; y < 256; y++)
        for (var x = 0; x < 256; x++)
        {
            var radialDistance = Math.Sqrt((x - 128d) * (x - 128d) + (y - 128d) * (y - 128d));
            Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(x, y)) - (radialDistance - 80d)), 0d, 2d);
        }
    }

    [Fact]
    public void CenteredDistanceFieldPreservesItsPathOffsetAndInteriorSign()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(-2d, 3d))
            .LineTo(new Coord2(18d, 3d))
            .LineTo(new Coord2(18d, 13d))
            .LineTo(new Coord2(-2d, 13d))
            .LineTo(new Coord2(-2d, 3d))
            .Build();

        var (field, offset) = PathDistanceField<Coord2>.CenterPath(new[] { path }, 4);

        Assert.Equal(new Coord2(-7d, -2d), offset);
        Assert.Equal(new ContourSize(30, 20), field.FieldSize);
        Assert.True(field.DistanceAtPoint(new ContourPosition(15, 10)) < 0d);
        Assert.True(field.DistanceAtPoint(new ContourPosition(0, 0)) > 0d);
    }
}
