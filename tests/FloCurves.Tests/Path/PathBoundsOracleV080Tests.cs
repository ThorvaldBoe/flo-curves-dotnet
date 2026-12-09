using FloCurves.Geometry;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests.Path;

public class PathBoundsOracleV080Tests
{
    [Fact]
    public void ExactAndFastPathBoundsMatchPinnedRustEdgeMatrix()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "path-bounds-edge-0.8.0.csv");
        var records = File.ReadAllLines(fixturePath);
        Assert.Equal(7, records.Length);

        foreach (var record in records)
        {
            var fields = record.Split(',');
            Assert.Equal(10, fields.Length);
            Assert.Equal("case", fields[0]);
            var id = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var expected = fields.Skip(2)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
            var path = BuildCase(id);
            var exact = path.BoundingBox();
            var fast = path.FastBoundingBox();

            AssertNear(expected[0], exact.Min.X);
            AssertNear(expected[1], exact.Min.Y);
            AssertNear(expected[2], exact.Max.X);
            AssertNear(expected[3], exact.Max.Y);
            AssertNear(expected[4], fast.Min.X);
            AssertNear(expected[5], fast.Min.Y);
            AssertNear(expected[6], fast.Max.X);
            AssertNear(expected[7], fast.Max.Y);
        }
    }

    private static Path080.BezierPath<Coord2> BuildCase(int id)
    {
        return id switch
        {
            0 => Path080.BezierPathBuilder<Coord2>.Start(new(-2d, 3d))
                .CurveTo((new(7d, -9d), new(-5d, 8d)), new(4d, -1d)).Build(),
            1 => Path080.BezierPathBuilder<Coord2>.Start(new(-3d, 2d))
                .CurveTo((new(-1d, 2d), new(1d, 2d)), new(3d, 2d)).Build(),
            2 => Path080.BezierPath<Coord2>.FromPoints(new(-10d, 4d), Array.Empty<Path080.PathSegment<Coord2>>()),
            3 => Path080.BezierPathBuilder<Coord2>.Start(new(-8d, -4d))
                .CurveTo((new(-6d, -10d), new(-3d, 7d)), new(-1d, 1d))
                .CurveTo((new(2d, -8d), new(5d, 9d)), new(8d, 2d)).Build(),
            4 => Path080.BezierPathBuilder<Coord2>.Start(new(1_000_006d, -1_999_988d))
                .CurveTo((new(999_979d, -2_000_036d), new(1_000_015d, -1_999_968d)),
                    new(999_988d, -2_000_004d)).Build(),
            5 => BuildCase(0).Reversed(),
            6 => Path080.BezierPathBuilder<Coord2>.Start(new(-10d, 4d))
                .CurveTo((new(-10d, 4d), new(-10d, 4d)), new(-10d, 4d)).Build(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    private static void AssertNear(double expected, double actual) =>
        Assert.InRange(Math.Abs(expected - actual), 0d, 1e-7d);
}
