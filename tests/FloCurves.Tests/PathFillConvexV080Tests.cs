using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathFillConvexV080Tests
{
    [Fact]
    public void FillSettingsMatchPinnedDefaultsAndRemainImmutable()
    {
        var defaults = new FillSettings();
        Assert.Equal(2d, defaults.Step);
        Assert.Equal(0.5d, defaults.FitError);
        Assert.Equal(5d, defaults.MinGap);

        var customized = defaults.WithStep(1d).WithFitError(0.25d).WithMinGap(null);
        Assert.Equal(2d, defaults.Step);
        Assert.Equal(1d, customized.Step);
        Assert.Equal(0.25d, customized.FitError);
        Assert.Null(customized.MinGap);
    }

    [Fact]
    public void ConvexCircleOutlineMatchesPinnedSpacingAndRadiusLimits()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 100d;
        var outline = PathFillAlgorithms.TraceOutlineConvex(center, new FillSettings(), CircleRayCast(center, radius));

        Assert.True(outline.Count > 8);
        for (var index = 0; index < outline.Count; index++)
        {
            var point = outline[index].Position;
            var next = outline[(index + 1) % outline.Count].Position;
            Assert.InRange(Math.Abs(point.DistanceTo(center) - radius), 0d, 1d);
            Assert.True(point.DistanceTo(next) <= 4d);
        }
    }

    [Fact]
    public void ConvexCircleFloodFillFitsACurvePathNearTheSourceRadius()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 100d;
        var path = PathFillAlgorithms.FloodFillConvex(center, new FillSettings(), CircleRayCast(center, radius));

        Assert.NotNull(path);
        Assert.NotEmpty(path!.Segments);
        foreach (var curve in path.ToCurves())
        for (var sample = 0; sample < 100; sample++)
            Assert.InRange(Math.Abs(curve.PointAtPos(sample / 100d).DistanceTo(center) - radius), 0d, 1d);
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            var direction = (to - from).ToUnitVector();
            var position = center + direction * radius;
            return [new RayCollision<Coord2, int>(position, 0)];
        };
}
