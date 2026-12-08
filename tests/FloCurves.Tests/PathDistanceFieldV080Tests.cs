using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathDistanceFieldV080Tests
{
    [Fact]
    public void CloneCreatesANewWrapperAndSharesTheContourAndDistanceField()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(2d, 2d))
            .LineTo(new Coord2(18d, 2d)).LineTo(new Coord2(18d, 18d))
            .LineTo(new Coord2(2d, 18d)).LineTo(new Coord2(2d, 2d)).Build();
        var field = PathDistanceField<Coord2>.FromPath([path], new ContourSize(20, 20));

        var clone = field.Clone();

        Assert.NotSame(field, clone);
        Assert.Same(field.AsContour, clone.AsContour);
        Assert.Equal(field.FieldSize, clone.FieldSize);
        Assert.Equal(field.DistanceAtPoint(new ContourPosition(10, 10)), clone.DistanceAtPoint(new ContourPosition(10, 10)));
        Assert.Equal(field.DistanceAtPoint(new ContourPosition(0, 0)), clone.DistanceAtPoint(new ContourPosition(0, 0)));
    }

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

    [Fact]
    public void NearBoundaryFieldDistancesMatchThePinnedCirclePath()
    {
        // Port of path_distance_field_tests.rs::nearby_point_distances_outer/inner.
        var center = new Coord2(500d, 500d);
        const double radius = 300d;
        var path = new Circle<Coord2>(center, radius).ToPath();
        var curves = path.ToCurves();
        var field = PathDistanceField<Coord2>.FromPath([path], new ContourSize(1000, 1000));
        var pointsChecked = 0;

        for (var y = 0; y < 1000; y++)
        for (var x = 0; x < 1000; x++)
        {
            var fieldDistance = field.DistanceAtPoint(new ContourPosition(x, y));
            if (Math.Abs(fieldDistance) >= 2d) continue;

            var point = new Coord2(x, y);
            var pathDistance = curves.Min(curve => curve.DistanceTo(point));
            Assert.InRange(Math.Abs(pathDistance - Math.Abs(fieldDistance)), 0d, 0.5d);
            pointsChecked++;
        }

        Assert.True(pointsChecked > 0);
    }

    [Fact]
    public void SourceCircleFieldDistancesMatchSignedRadialDistanceAcrossFullGrid()
    {
        // Port of path_distance_field_tests.rs::outside_point_distances and inside_point_distances.
        var center = new Coord2(500d, 500d);
        const double radius = 300d;
        var path = new Circle<Coord2>(center, radius).ToPath();
        var field = PathDistanceField<Coord2>.FromPath([path], new ContourSize(1000, 1000));

        for (var y = 0; y < 1000; y++)
        for (var x = 0; x < 1000; x++)
        {
            var radialDistance = Math.Sqrt((x - center.X) * (x - center.X) + (y - center.Y) * (y - center.Y));
            if (radialDistance == radius) continue;

            var fieldDistance = field.DistanceAtPoint(new ContourPosition(x, y));
            Assert.InRange(Math.Abs(fieldDistance - (radialDistance - radius)), 0d, 2d);

            if (radialDistance < radius)
            {
                Assert.True(fieldDistance <= 0d, $"Inside point ({x}, {y}) had distance {fieldDistance}.");
            }
            else if (fieldDistance < 0d)
            {
                Assert.True(fieldDistance >= -0.05d, $"Outside point ({x}, {y}) had distance {fieldDistance}.");
            }
        }
    }

    [Fact]
    public void TracingPinnedPathDistanceFieldMatchesItsSourceCircle()
    {
        // Port of path_distance_field_tests.rs::trace_circle.
        var center = new Coord2(500d, 500d);
        const double radius = 300d;
        var circlePath = new Circle<Coord2>(center, radius).ToPath();
        var sourceCurves = circlePath.ToCurves().ToArray();
        var field = PathDistanceField<Coord2>.FromPath([circlePath], new ContourSize(1000, 1000));
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);

        var tracedPath = Assert.Single(paths);
        var tracedCurves = tracedPath.ToCurves().ToArray();
        Assert.True(tracedCurves.Length < 32, $"Circle trace used {tracedCurves.Length} curves.");

        foreach (var curve in tracedCurves)
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d);
            var radialDistance = point.DistanceTo(new Coord2(501d, 501d));
            Assert.True(radialDistance - radius < 0.2d,
                $"Traced point radius {radialDistance} exceeds the pinned one-sided tolerance.");

            var sourcePoint = point - new Coord2(1d, 1d);
            var nearestSourceDistance = sourceCurves.Min(sourceCurve => sourceCurve.DistanceTo(sourcePoint));
            Assert.True(nearestSourceDistance < 0.1d,
                $"Traced point is {nearestSourceDistance} from the original circle path.");
        }
    }
}
