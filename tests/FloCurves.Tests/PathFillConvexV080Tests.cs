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
        Assert.Equal(defaults, default(FillSettings));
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

        var defaultValueOutline = PathFillAlgorithms.TraceOutlineConvex(center, default(FillSettings),
            CircleRayCast(center, radius));
        Assert.Equal(outline, defaultValueOutline);
    }

    [Fact]
    public void ConvexOutlineKeepsTheFirstRayHitWhenDistancesTie()
    {
        var center = new Coord2(10d, 10d);
        IEnumerable<RayCollision<Coord2, int>> TiedHits(Coord2 from, Coord2 to, int firstLabel)
        {
            var position = center + (to - from).ToUnitVector() * 10d;
            return
            [
                new RayCollision<Coord2, int>(position, firstLabel),
                new RayCollision<Coord2, int>(position, firstLabel + 1)
            ];
        }

        var forward = PathFillAlgorithms.TraceOutlineConvex(center, new FillSettings(),
            (from, to) => TiedHits(from, to, 17));
        var reversed = PathFillAlgorithms.TraceOutlineConvex(center, new FillSettings(),
            (from, to) => TiedHits(from, to, 23));

        Assert.NotEmpty(forward);
        Assert.NotEmpty(reversed);
        Assert.All(forward, hit => Assert.Equal(17, hit.What));
        Assert.All(reversed, hit => Assert.Equal(23, hit.What));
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

    [Fact]
    public void ConvexDoughnutTraceAndFloodFillMatchPinnedAccessibleBoundaries()
    {
        var circleCenter = new Coord2(10d, 10d);
        const double outerRadius = 100d;
        const double innerRadius = 50d;
        var start = circleCenter + new Coord2(innerRadius + 10d, 0d);
        IEnumerable<RayCollision<Coord2, int>> Doughnut(Coord2 from, Coord2 to)
            => CircleLineHits(circleCenter, outerRadius, 0, from, to)
                .Concat(CircleLineHits(circleCenter, innerRadius, 1, from, to));

        var outline = PathFillAlgorithms.TraceOutlineConvex(start, new FillSettings(), Doughnut);
        Assert.True(outline.Count > 8);
        Assert.All(outline, hit =>
        {
            var distance = hit.Position.DistanceTo(circleCenter);
            Assert.True(Math.Abs(distance - outerRadius) < 1d || Math.Abs(distance - innerRadius) < 1d,
                $"Unexpected doughnut boundary distance {distance:R}.");
        });

        var path = PathFillAlgorithms.FloodFillConvex(start, new FillSettings(), Doughnut);
        Assert.NotNull(path);
        Assert.NotEmpty(path!.Segments);
        foreach (var curve in path.ToCurves())
        for (var sample = 0; sample < 100; sample++)
        {
            var distance = curve.PointAtPos(sample / 100d).DistanceTo(circleCenter);
            Assert.InRange(distance, innerRadius - 2d, outerRadius + 2d);
        }
    }

    [Fact]
    public void ConvexFillSupportsCallerPathFactoriesAndEmptyOptionalResults()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 100d;
        var custom = PathFillAlgorithms.FloodFillConvex<RecordingPath, Coord2, int>(
            center, new FillSettings(), CircleRayCast(center, radius));

        Assert.True(custom.HasValue);
        Assert.NotEmpty(custom.Value.Segments);
        var standard = PathFillAlgorithms.FloodFillConvex(center, new FillSettings(), CircleRayCast(center, radius));
        Assert.Equal(standard!.Segments.Select(segment => segment.EndPoint),
            custom.Value.Segments.Select(segment => segment.EndPoint));

        var empty = PathFillAlgorithms.FloodFillConvex<RecordingPath, Coord2, int>(center, new FillSettings(),
            static (_, _) => Array.Empty<RayCollision<Coord2, int>>());
        Assert.False(empty.HasValue);
    }

    private static IEnumerable<RayCollision<Coord2, int>> CircleLineHits(Coord2 circleCenter, double radius, int label,
        Coord2 from, Coord2 to)
    {
        var start = from - circleCenter;
        var target = to - circleCenter;
        var dx = target.X - start.X;
        var dy = target.Y - start.Y;
        var drSquared = dx * dx + dy * dy;
        var determinant = start.X * target.Y - target.X * start.Y;
        var discriminant = radius * radius * drSquared - determinant * determinant;
        if (drSquared == 0d || discriminant < 0d) return [];

        var root = Math.Sqrt(discriminant);
        var dySign = Math.CopySign(1d, dy);
        var x1 = (determinant * dy + dySign * dx * root) / drSquared;
        var x2 = (determinant * dy - dySign * dx * root) / drSquared;
        var y1 = (-determinant * dx + Math.Abs(dy) * root) / drSquared;
        var y2 = (-determinant * dx - Math.Abs(dy) * root) / drSquared;
        return
        [
            new RayCollision<Coord2, int>(new Coord2(x1, y1) + circleCenter, label),
            new RayCollision<Coord2, int>(new Coord2(x2, y2) + circleCenter, label)
        ];
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            var direction = (to - from).ToUnitVector();
            var position = center + direction * radius;
            return [new RayCollision<Coord2, int>(position, 0)];
        };

    private sealed class RecordingPath : IBezierPathFactory<RecordingPath, Coord2>
    {
        private readonly BezierPath<Coord2> path;

        private RecordingPath(BezierPath<Coord2> path) => this.path = path;

        public Coord2 StartPoint => path.StartPoint;
        public IReadOnlyList<PathSegment<Coord2>> Segments => path.Segments;
        public IEnumerable<PathSegment<Coord2>> GetSegments() => path.GetSegments();
        public RecordingPath Clone() => new(path.Clone());

        public static RecordingPath FromPoints(Coord2 startPoint, IEnumerable<PathSegment<Coord2>> segments)
            => new(BezierPath<Coord2>.FromPoints(startPoint, segments));
    }
}
