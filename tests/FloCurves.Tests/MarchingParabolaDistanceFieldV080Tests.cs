using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class MarchingParabolaDistanceFieldV080Tests
{
    [Fact]
    public void ZeroHeightFieldIsAcceptedAndSkipsTheRowPass()
    {
        var columnQueries = 0;
        var rowQueries = 0;
        var field = MarchingParabolaDistanceField.FromIntercepts(3, 0,
            _ => { columnQueries++; return Array.Empty<Interval1D>(); },
            _ => { rowQueries++; return Array.Empty<Interval1D>(); });

        Assert.Equal(new ContourSize(3, 0), field.Size);
        Assert.Equal(3, columnQueries);
        Assert.Equal(0, rowQueries);
        Assert.Empty(field.InterceptsOnLine(0d));
    }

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
            var actual = field.DistanceAtPoint(new ContourPosition((nuint)x, (nuint)y));
            Assert.True(Math.Abs(Math.Abs(actual) - Math.Abs(radialDistance - radius)) < 0.5d,
                $"Distance error at ({x}, {y}) was {Math.Abs(Math.Abs(actual) - Math.Abs(radialDistance - radius))}");
            if (radialDistance < radius) Assert.True(actual < 0d);
            if (radialDistance > radius) Assert.True(actual > 0d);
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
    public void MultipleRectanglePathsMatchPinnedDistanceSamples()
    {
        var field = MarchingParabolaDistanceField.FromIntercepts(128, 128,
            x => x >= 8d && x < 60d
                ? new[] { new Interval1D(2d, 40d), new Interval1D(80d, 90d) }
                : Array.Empty<Interval1D>(),
            y => (y >= 2d && y < 40d) || (y >= 80d && y < 90d)
                ? new[] { new Interval1D(8d, 60d) }
                : Array.Empty<Interval1D>());

        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 41)) - 1d), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 42)) - 2d), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 2))), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 79)) - 1d), 0d, 0.01d);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(50, 92)) - 2d), 0d, 0.01d);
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
    }

    [Fact]
    public void PointIsInsideUsesRustFlattenedIndexLookupForOutOfRangeCoordinates()
    {
        var field = MarchingParabolaDistanceField.FromIntercepts(2, 2,
            _ => new[] { new Interval1D(0d, 2d) },
            _ => new[] { new Interval1D(0d, 2d) });

        // Rust flattens x + y * width before calling Vec::get, so x == width aliases row 1.
        Assert.True(field.PointIsInside(new ContourPosition(2, 0)));
        Assert.False(field.PointIsInside(new ContourPosition(0, 2)));
    }

    [Fact]
    public void NegativeAndNanInterceptCoordinatesUseRustUnsignedIndexConversion()
    {
        var field = MarchingParabolaDistanceField.FromIntercepts(4, 4,
            _ => new[] { new Interval1D(0d, 4d) },
            _ => new[] { new Interval1D(0d, 4d) });
        var expected = new[] { new Interval1D(0d, 4d) };

        Assert.Equal(expected, field.InterceptsOnLine(0d));
        Assert.Equal(expected, field.InterceptsOnColumn(0d));
        Assert.Equal(expected, field.InterceptsOnLine(-1d));
        Assert.Equal(expected, field.InterceptsOnColumn(-1d));
        Assert.Equal(expected, field.InterceptsOnLine(double.NaN));
        Assert.Equal(expected, field.InterceptsOnColumn(double.NaN));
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
        Assert.InRange(automatic.Size.Width, (nuint)168, (nuint)169);
        Assert.InRange(automatic.Size.Height, (nuint)168, (nuint)169);
        Assert.True(automatic.DistanceAtPoint(new ContourPosition(84, 84)) < 0d);
        Assert.True(sourceRegion.DistanceAtPoint(new ContourPosition(128, 128)) < -79d);
        Assert.True(automatic.DistanceAtPoint(new ContourPosition(0, 0)) > 0d);
        Assert.True(sourceRegion.DistanceAtPoint(new ContourPosition(0, 0)) > 90d);
        foreach (var position in new[] { new ContourPosition(84, 84), new ContourPosition(0, 0), new ContourPosition(84, 4), new ContourPosition(20, 40) })
            Assert.Equal(automatic.DistanceAtPoint(position), region.DistanceAtPoint(position));
    }

    [Fact]
    public void AsymmetricPathRegionOriginsMatchPinnedRustSamples()
    {
        var path = FloCurves.V0_8_0.Bezier.Path.BezierPathBuilder<FloCurves.Coord2>.Start(new(15d, 20d))
            .LineTo(new(35d, 20d)).LineTo(new(35d, 40d)).LineTo(new(15d, 40d)).LineTo(new(15d, 20d)).Build();
        FloCurves.V0_8_0.Bezier.Path.IBezierPath<FloCurves.Coord2>[] paths = [path];
        var origins = new[] { (X: 0d, Y: 0d), (X: 5d, Y: 15d), (X: 15d, Y: 5d) };
        var expectedRows = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory,
                "Fixtures", "path-distance-field-origin-matrix-0.8.0.csv"))
            .Select(line => line.Split(','))
            .GroupBy(row => int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture));

        foreach (var group in expectedRows)
        {
            var origin = origins[group.Key];
            var field = MarchingParabolaDistanceField.FromPathRegion(origin.X, origin.Y, 64, 64, paths);
            foreach (var row in group)
            {
                var x = int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture);
                var y = int.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture);
                var expected = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(x, y)) - expected), 0d, 1e-10d);
            }
        }
    }

    [Fact]
    public void AsymmetricPathOriginsFailLikeThePinnedSource()
    {
        var path = new FloCurves.V0_8_0.Arc.Circle<FloCurves.Coord2>(new(100d, 105d), 10d).ToPath();
        FloCurves.V0_8_0.Bezier.Path.IBezierPath<FloCurves.Coord2>[] paths = [path];

        Assert.Throws<ArgumentException>(() => MarchingParabolaDistanceField.FromPathRegion(86d, 88d, 40, 40, paths));
        Assert.Throws<ArgumentException>(() => MarchingParabolaDistanceField.FromPath(paths));
    }

    [Fact]
    public void OffsetOriginPathFieldMatchesPinnedRustSamples()
    {
        var path = new FloCurves.V0_8_0.Arc.Circle<FloCurves.Coord2>(new(128d, 132d), 80d).ToPath();
        FloCurves.V0_8_0.Bezier.Path.IBezierPath<FloCurves.Coord2>[] paths = [path];
        var field = MarchingParabolaDistanceField.FromPathRegion(44d, 48d, 168, 168, paths);
        var expected = new (int X, int Y, double Distance)[]
        {
            (0, 0, 36.00055938488352d),
            (4, 4, 30.344764214132653d),
            (40, 40, -20.012668926945558d),
            (80, 80, -40d),
            (84, 84, -36d),
            (88, 88, -32d),
            (120, 120, 0d),
            (160, 160, 41d)
        };

        foreach (var (x, y, distance) in expected)
            Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(x, y)) - distance), 0d, 1e-10d);
    }

    private static IReadOnlyList<Interval1D> CircleColumn(double position, double centerX, double centerY, double radius)
    {
        var offset = position - centerX;
        if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
        var halfHeight = Math.Sqrt(radius * radius - offset * offset);
        return new[] { new Interval1D(centerY - halfHeight, centerY + halfHeight) };
    }
}
