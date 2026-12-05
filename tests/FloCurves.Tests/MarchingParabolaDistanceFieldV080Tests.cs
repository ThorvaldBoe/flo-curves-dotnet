using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class MarchingParabolaDistanceFieldV080Tests
{
    [Fact]
    public void CircleSignedDistancesMatchTheAnalyticRadiusWithinHalfAPixel()
    {
        const int side = 256;
        const double center = 128d;
        const double radius = 80d;
        var field = MarchingParabolaDistanceField.FromIntercepts(side, side,
            x => CircleColumn(x, center, center, radius),
            y => CircleColumn(y, center, center, radius));

        for (var y = 0; y < side; y++)
        for (var x = 0; x < side; x++)
        {
            var radialDistance = Math.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
            var actual = field.DistanceAtPoint(new ContourPosition(x, y));
            Assert.InRange(Math.Abs(Math.Abs(actual) - Math.Abs(radialDistance - radius)), 0d, 0.5d);
            if (radialDistance < radius) Assert.True(actual < 0d);
            if (radialDistance > radius) Assert.True(actual >= 0d);
        }
    }

    [Fact]
    public void RectangleDistanceSamplesMatchPinnedBoundaryCases()
    {
        var field = MarchingParabolaDistanceField.FromIntercepts(128, 128,
            x => x >= 8d && x < 60d ? new[] { new Interval1D(2d, 40d) } : Array.Empty<Interval1D>(),
            y => y >= 2d && y <= 40d ? new[] { new Interval1D(8d, 60d) } : Array.Empty<Interval1D>());

        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 41)) - 1d), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 42)) - 2d), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 2))), 0d, 0.01d);
        Assert.True(field.DistanceAtPoint(new ContourPosition(20, 20)) < 0d);
    }

    [Fact]
    public void MultipleThinInterceptsAreMergedWithoutLosingNearbyBoundaries()
    {
        var ranges = new[]
        {
            new Interval1D(1d, 1.1d), new Interval1D(1.2d, 1.3d), new Interval1D(1.4d, 1.5d),
            new Interval1D(2d, 40d), new Interval1D(41.9d, 42d), new Interval1D(42.1d, 42.2d)
        };
        var field = MarchingParabolaDistanceField.FromIntercepts(128, 128,
            x => x >= 8d && x < 60d ? ranges : Array.Empty<Interval1D>(),
            y => ranges.Any(range => range.Contains(y)) ? new[] { new Interval1D(8d, 60d) } : Array.Empty<Interval1D>());

        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(20, 43)) - 0.8d), 0d, 0.01d);
    }

    [Fact]
    public void FieldContoursAndOutsideCoordinatesFollowSignedFieldBehavior()
    {
        var field = MarchingParabolaDistanceField.FromIntercepts(8, 8,
            x => x >= 2d && x < 6d ? new[] { new Interval1D(2d, 6d) } : Array.Empty<Interval1D>(),
            y => y >= 2d && y < 6d ? new[] { new Interval1D(2d, 6d) } : Array.Empty<Interval1D>());

        Assert.Equal(new ContourSize(8, 8), field.Size);
        Assert.True(field.PointIsInside(new ContourPosition(3, 3)));
        Assert.False(field.PointIsInside(new ContourPosition(0, 0)));
        Assert.Equal(new[] { new Interval1D(2d, 7d) }, field.InterceptsOnLine(3d));
        Assert.Equal(new[] { new Interval1D(2d, 7d) }, field.InterceptsOnColumn(3d));
        Assert.Equal(field.DistanceAtPoint(new ContourPosition(7, 7)), field.DistanceAtPoint(new ContourPosition(100, 100)));
        Assert.Equal(double.PositiveInfinity, field.DistanceAtPoint(new ContourPosition(-1, 0)));
    }

    [Fact]
    public void PathConstructorsUseAutomaticBoundsAndFourPixelBorder()
    {
        var center = new FloCurves.Coord2(128d, 128d);
        var path = new FloCurves.V0_8_0.Arc.Circle<FloCurves.Coord2>(center, 80d).ToPath();
        var paths = new FloCurves.V0_8_0.Bezier.Path.IBezierPath<FloCurves.Coord2>[] { path };

        var (automatic, origin) = MarchingParabolaDistanceField.FromPath(paths);
        var region = MarchingParabolaDistanceField.FromPathRegion(origin.X, origin.Y, automatic.Size.Width, automatic.Size.Height, paths);
        var sourceRegion = MarchingParabolaDistanceField.FromPathRegion(0d, 0d, 256, 256, paths);

        Assert.InRange(Math.Abs(origin.X - 44d), 0d, 1e-10d);
        Assert.InRange(Math.Abs(origin.Y - 44d), 0d, 1e-10d);
        Assert.InRange(automatic.Size.Width, 168, 169);
        Assert.InRange(automatic.Size.Height, 168, 169);
        Assert.True(automatic.DistanceAtPoint(new ContourPosition(84, 84)) < 0d);
        Assert.True(sourceRegion.DistanceAtPoint(new ContourPosition(128, 128)) < -79d);
        Assert.True(automatic.DistanceAtPoint(new ContourPosition(0, 0)) > 0d);
        Assert.True(sourceRegion.DistanceAtPoint(new ContourPosition(0, 0)) > 90d);
        foreach (var position in new[] { new ContourPosition(84, 84), new ContourPosition(0, 0), new ContourPosition(84, 4), new ContourPosition(20, 40) })
            Assert.Equal(automatic.DistanceAtPoint(position), region.DistanceAtPoint(position));
    }

    private static IReadOnlyList<Interval1D> CircleColumn(double position, double centerX, double centerY, double radius)
    {
        var offset = position - centerX;
        if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
        var halfHeight = Math.Sqrt(radius * radius - offset * offset);
        return new[] { new Interval1D(centerY - halfHeight, centerY + halfHeight) };
    }
}
