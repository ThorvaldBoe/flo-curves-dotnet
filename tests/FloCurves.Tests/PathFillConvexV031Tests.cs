using FloCurves;
using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Tests;

public class PathFillConvexV031Tests
{
    [Fact]
    public void ConvexCircleFloodFillMatchesPinnedV031RadiusTolerance()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 5d;

        var path = FloCurves.V0_3_1.Bezier.Path.PathFillAlgorithms.FloodFillConvex(
            center, new FloCurves.V0_3_1.Bezier.Path.FillOptions(), CircleRayCast(center, radius));

        Assert.NotNull(path);
        Assert.NotEmpty(path!.Segments);
        var start = path.StartPoint;
        foreach (var segment in path.Segments)
        {
            var curve = FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(start,
                (segment.Control1, segment.Control2), segment.EndPoint);
            for (var sample = 0; sample < 100; sample++)
                Assert.InRange(Math.Abs(curve.PointAtPos(sample / 100d).DistanceTo(center) - radius), 0d, 1d);
            start = segment.EndPoint;
        }
    }

    private static Func<Coord2, Coord2, IEnumerable<FloCurves.V0_3_1.Bezier.Path.RayCollision<Coord2, int>>>
        CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            var direction = (to - from).ToUnitVector();
            return
            [
                new FloCurves.V0_3_1.Bezier.Path.RayCollision<Coord2, int>(center + direction * radius, 0),
                new FloCurves.V0_3_1.Bezier.Path.RayCollision<Coord2, int>(center - direction * radius, 0)
            ];
        };
}
