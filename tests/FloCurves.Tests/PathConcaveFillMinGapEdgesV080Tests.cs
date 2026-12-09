using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class PathConcaveFillMinGapEdgesV080Tests
{
    [Fact]
    public void ExceptionalAndNegativeMinGapValuesMatchPinnedRustOracle()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "concave-min-gap-edges-0.8.0.csv"));
        var cases = new List<OracleCase>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
            {
                cases.Add(new OracleCase(fields[1], DecodeMinGap(fields[1]),
                    int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture)));
            }
            else if (fields[0] == "topology")
            {
                var current = Assert.Single(cases.Where(item => item.Name == fields[1]));
                current.Topology.Add((
                    int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                    bool.Parse(fields[4])));
            }
        }

        Assert.Equal(6, cases.Count);
        foreach (var expected in cases)
        {
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(100d, 20d),
                new FillSettings().WithMinGap(expected.MinGap), PolygonRayCast(CreatePolygon(4.9d)));
            Assert.NotNull(paths);
            Assert.Equal(expected.PathCount, paths!.Count);
            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(201, 121));
            Assert.Equal(15, expected.Topology.Count);
            foreach (var (x, y, isInside) in expected.Topology)
                Assert.Equal(isInside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    private static double? DecodeMinGap(string name) => name switch
    {
        "negative" => -5d,
        "zero" => 0d,
        "nan" => double.NaN,
        "positive_infinity" => double.PositiveInfinity,
        "negative_infinity" => double.NegativeInfinity,
        "none" => null,
        _ => throw new InvalidDataException($"Unknown min-gap oracle case '{name}'.")
    };

    private static Coord2[] CreatePolygon(double channelWidth)
    {
        var left = 100d - channelWidth / 2d;
        var right = 100d + channelWidth / 2d;
        return
        [
            new(0d, 0d), new(200d, 0d), new(200d, 38d), new(right, 38d),
            new(right, 76d), new(200d, 76d), new(200d, 120d), new(0d, 120d),
            new(0d, 80d), new(left, 80d), new(left, 44d), new(0d, 44d)
        ];
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> PolygonRayCast(
        IReadOnlyList<Coord2> vertices)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<(double Position, RayCollision<Coord2, int> Hit)>();
            for (var index = 0; index < vertices.Count; index++)
            {
                var start = vertices[index];
                var edge = vertices[(index + 1) % vertices.Count] - start;
                var delta = start - from;
                var determinant = ray.X * edge.Y - ray.Y * edge.X;
                if (Math.Abs(determinant) < 1e-12d) continue;
                var rayPosition = (delta.X * edge.Y - delta.Y * edge.X) / determinant;
                var edgePosition = (delta.X * ray.Y - delta.Y * ray.X) / determinant;
                if (edgePosition < -1e-12d || edgePosition > 1d + 1e-12d) continue;
                collisions.Add((rayPosition, new RayCollision<Coord2, int>(from + ray * rayPosition, index)));
            }

            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };

    private sealed class OracleCase(string name, double? minGap, int pathCount)
    {
        public string Name { get; } = name;
        public double? MinGap { get; } = minGap;
        public int PathCount { get; } = pathCount;
        public List<(int X, int Y, bool Inside)> Topology { get; } = [];
    }
}
