using FloCurves;
using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class PathFillConvexV031Tests
{
    [Fact]
    public void ConvexOutlineUsesPinnedV031IncrementalRayStep()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 5d;

        var outline = FloCurves.V0_3_1.Bezier.Path.PathFillAlgorithms.TraceOutlineConvex(
            center, new FloCurves.V0_3_1.Bezier.Path.FillOptions(), CircleRayCast(center, radius));

        // With the pinned defaults, the first angular step is 0.1 and later
        // steps are atan(2 / 5), producing 17 ray samples before 2π.
        Assert.Equal(17, outline.Count);
        Assert.Equal(new Coord2(10d, 15d), outline[0]);
        Assert.All(outline, point => Assert.InRange(Math.Abs(point.DistanceTo(center) - radius), 0d, 1e-10));

        var defaultValueOutline = FloCurves.V0_3_1.Bezier.Path.PathFillAlgorithms.TraceOutlineConvex(
            center, default, CircleRayCast(center, radius));
        Assert.Equal(outline, defaultValueOutline);
    }

    [Fact]
    public void ConvexOutlineChoosesNearestForwardHitForItsNextStep()
    {
        var center = new Coord2(0d, 0d);
        IEnumerable<Coord2> CastRay(Coord2 from, Coord2 to)
        {
            var direction = (to - from).ToUnitVector();
            return [center - direction * 5d, center + direction * 5d, center + direction * 3d];
        }

        var outline = FloCurves.V0_3_1.Bezier.Path.PathFillAlgorithms.TraceOutlineConvex(
            center, new FloCurves.V0_3_1.Bezier.Path.FillOptions(), CastRay);

        Assert.Equal(11, outline.Count);
        Assert.All(outline, point => Assert.InRange(Math.Abs(point.DistanceTo(center) - 3d), 0d, 1e-12));
    }

    [Fact]
    public void ConvexOutlineContinuesAtThePreviousStepWhenARayMisses()
    {
        var center = new Coord2(0d, 0d);
        var rayCount = 0;
        IEnumerable<Coord2> CastRay(Coord2 from, Coord2 to)
        {
            rayCount++;
            if (rayCount != 1) return [];

            var direction = (to - from).ToUnitVector();
            return [center + direction * 5d];
        }

        var outline = FloCurves.V0_3_1.Bezier.Path.PathFillAlgorithms.TraceOutlineConvex(
            center, new FloCurves.V0_3_1.Bezier.Path.FillOptions(), CastRay);

        Assert.Single(outline);
        Assert.Equal(17, rayCount);
    }

    [Fact]
    public void ConvexOutlineUsesThePinnedCloseHitStepThreshold()
    {
        var center = new Coord2(0d, 0d);

        foreach (var (radius, expectedSamples) in new[]
        {
            (0.0999999999d, 63),
            (0.1d, 5),
            (0.1000000001d, 5)
        })
        {
            var rayCount = 0;
            IEnumerable<Coord2> CastRay(Coord2 from, Coord2 to)
            {
                rayCount++;
                var direction = (to - from).ToUnitVector();
                return [center + direction * radius];
            }

            var outline = PathFillAlgorithms.TraceOutlineConvex(center, new FillOptions(), CastRay);

            Assert.Equal(expectedSamples, rayCount);
            Assert.Equal(expectedSamples, outline.Count);
            Assert.All(outline, point => Assert.InRange(Math.Abs(point.DistanceTo(center) - radius), 0d, 1e-15));
        }
    }

    [Fact]
    public void ConvexFloodFillSupportsCallerPathFactoriesAndOptionalFailure()
    {
        var center = new Coord2(10d, 10d);
        var options = new FillOptions();

        var filled = PathFillAlgorithms.FloodFillConvex<RecordingPath, Coord2>(
            center, options, CircleRayCast(center, 5d));

        Assert.True(filled.HasValue);
        Assert.NotEmpty(filled.Value.Segments);
        Assert.Equal(filled.Value.StartPoint,
            PathFillAlgorithms.FloodFillConvex(center, options, CircleRayCast(center, 5d))!.StartPoint);

        var empty = PathFillAlgorithms.FloodFillConvex<RecordingPath, Coord2>(
            center, options, static (_, _) => Array.Empty<Coord2>());
        Assert.False(empty.HasValue);
    }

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

    private static Func<Coord2, Coord2, IEnumerable<Coord2>>
        CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            var start = from - center;
            var target = to - center;
            var x1 = start.X;
            var y1 = start.Y;
            var x2 = target.X;
            var y2 = target.Y;
            var dx = x2 - x1;
            var dy = y2 - y1;
            var dr = Math.Sqrt(dx * dx + dy * dy);
            var d = x1 * y2 - x2 * y1;
            var root = Math.Sqrt(radius * radius * dr * dr - d * d);
            var dySign = Math.CopySign(1d, dy);
            var xc1 = (d * dy + dySign * dx) * root / (dr * dr);
            var xc2 = (d * dy - dySign * dx) * root / (dr * dr);
            var yc1 = (-d * dx + Math.Abs(dy)) * root / (dr * dr);
            var yc2 = (-d * dx - Math.Abs(dy)) * root / (dr * dr);
            return
            [
                new Coord2(xc1, yc1) + center,
                new Coord2(xc2, yc2) + center
            ];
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
