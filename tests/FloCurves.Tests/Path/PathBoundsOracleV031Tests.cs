using Path031 = FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests.Path;

public class PathBoundsOracleV031Tests
{
    [Fact]
    public void ExactAndFastPathBoundsMatchPinned031Matrix()
    {
        var translatedScaled = Path031.BezierPath<Coord2>.FromPoints(new(100d, -200d), new[]
        {
            new Path031.PathSegment<Coord2>(new(100d, -180d), new(120d, -180d), new(120d, -200d)),
            new Path031.PathSegment<Coord2>(new(140d, -200d), new(150d, -200d), new(150d, -204d))
        });
        var translatedScaledReversed = Path031.BezierPath<Coord2>.FromPoints(new(150d, -204d), new[]
        {
            new Path031.PathSegment<Coord2>(new(150d, -200d), new(140d, -200d), new(120d, -200d)),
            new Path031.PathSegment<Coord2>(new(120d, -180d), new(100d, -180d), new(100d, -200d))
        });
        var closedRectangle = Path031.BezierPath<Coord2>.FromPoints(new(10d, 20d), new[]
        {
            new Path031.PathSegment<Coord2>(new(40d / 3d, 20d), new(50d / 3d, 20d), new(20d, 20d)),
            new Path031.PathSegment<Coord2>(new(20d, 70d / 3d), new(20d, 80d / 3d), new(20d, 30d)),
            new Path031.PathSegment<Coord2>(new(50d / 3d, 30d), new(40d / 3d, 30d), new(10d, 30d)),
            new Path031.PathSegment<Coord2>(new(10d, 80d / 3d), new(10d, 70d / 3d), new(10d, 20d))
        });
        var degeneratePoint = Path031.BezierPath<Coord2>.FromPoints(new(7d, -3d), new[]
        {
            new Path031.PathSegment<Coord2>(new(7d, -3d), new(7d, -3d), new(7d, -3d))
        });
        var paths = new Dictionary<string, Path031.BezierPath<Coord2>>
        {
            ["open_offset_scaled"] = translatedScaled,
            ["open_offset_scaled_reversed"] = translatedScaledReversed,
            ["closed_rectangle"] = closedRectangle,
            ["degenerate_point"] = degeneratePoint
        };

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-bounds-matrix-0.3.1.csv"));
        Assert.Equal(8, fixture.Length);
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            Assert.Equal("bounds", fields[0]);
            var path = paths[fields[1]];
            var bounds = fields[2] switch
            {
                "exact" => path.BoundingBox(),
                "fast" => path.FastBoundingBox(),
                _ => throw new InvalidDataException($"Unknown bounds kind '{fields[2]}'.")
            };
            var expected = fields.Skip(3).Select(value => double.Parse(value,
                System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var actual = new[] { bounds.Min.X, bounds.Min.Y, bounds.Max.X, bounds.Max.Y };
            Assert.Equal(4, expected.Length);
            for (var component = 0; component < actual.Length; component++)
                Assert.InRange(Math.Abs(actual[component] - expected[component]), 0d, 1e-10d);
        }
    }
}
