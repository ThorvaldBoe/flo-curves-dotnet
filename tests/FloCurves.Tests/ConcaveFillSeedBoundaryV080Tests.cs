using System.Globalization;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class ConcaveFillSeedBoundaryV080Tests
{
    [Fact]
    public void ConcaveFillSeedPositionsMatchPinnedRustGeometryAndTopology()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "concave-start-boundary-0.8.0-windows.csv"
            : "concave-start-boundary-0.8.0-linux.csv";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var cases = new Dictionary<string, OracleCase>(StringComparer.Ordinal);
        OracleCase? current = null;
        foreach (var line in File.ReadLines(fixturePath))
        {
            var fields = line.Split(',');
            switch (fields[0])
            {
                case "case":
                    current = new OracleCase(fields[1],
                        new Coord2(double.Parse(fields[2], CultureInfo.InvariantCulture),
                            double.Parse(fields[3], CultureInfo.InvariantCulture)),
                        int.Parse(fields[4], CultureInfo.InvariantCulture));
                    cases.Add(current.Name, current);
                    break;
                case "path":
                    Assert.NotNull(current);
                    current!.Paths.Add(new OraclePath(int.Parse(fields[3], CultureInfo.InvariantCulture)));
                    break;
                case "curve":
                    Assert.NotNull(current);
                    var pathIndex = int.Parse(fields[2], CultureInfo.InvariantCulture);
                    var curveIndex = int.Parse(fields[3], CultureInfo.InvariantCulture);
                    var coordinates = fields.Skip(4).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(8, coordinates.Length);
                    current!.Paths[pathIndex].Curves.Add((curveIndex, coordinates));
                    break;
                case "topology":
                    Assert.NotNull(current);
                    current!.Topology.Add((int.Parse(fields[2], CultureInfo.InvariantCulture),
                        int.Parse(fields[3], CultureInfo.InvariantCulture), bool.Parse(fields[4])));
                    break;
                default:
                    throw new InvalidDataException($"Unknown concave-fill seed fixture row '{line}'.");
            }
        }

        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["interior"] = new(20d, 20d),
            ["reflex_vertical"] = new(39.999d, 40.001d),
            ["reflex_horizontal"] = new(40.001d, 39.999d),
            ["outer_corner"] = new(1d, 1d),
            ["outer_edge"] = new(99d, 1d),
            ["upper_arm"] = new(39d, 99d),
            ["outer_vertex"] = new(0d, 0d),
            ["bottom_edge"] = new(50d, 0d),
            ["right_edge"] = new(100d, 20d),
            ["reflex_corner"] = new(40d, 40d),
            ["concave_vertical_edge"] = new(40d, 70d),
            ["concave_horizontal_edge"] = new(70d, 40d),
            ["upper_outer_vertex"] = new(40d, 100d),
            ["outside_left"] = new(-1d, 50d),
            ["notch_outside"] = new(60d, 60d),
            ["outside_right"] = new(101d, 20d),
            ["outside_above"] = new(20d, 101d)
        };
        Assert.Equal(expectedSeeds.Keys.OrderBy(name => name), cases.Keys.OrderBy(name => name));
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 40d),
            new(40d, 40d), new(40d, 100d), new(0d, 100d)
        ];

        foreach (var expected in cases.Values)
        {
            Assert.Equal(expectedSeeds[expected.Name], expected.Seed);
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(expected.Seed,
                new FillSettings(), PolygonRayCast(vertices));
            Assert.NotNull(paths);
            Assert.Equal(expected.PathCount, paths!.Count);
            Assert.Equal(expected.Paths.Count, paths.Count);
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var actualCurves = paths[pathIndex].ToCurves().ToArray();
                var expectedPath = expected.Paths[pathIndex];
                Assert.Equal(expectedPath.CurveCount, actualCurves.Length);
                Assert.Equal(expectedPath.CurveCount, expectedPath.Curves.Count);
                foreach (var (curveIndex, wanted) in expectedPath.Curves)
                {
                    Assert.InRange(curveIndex, 0, actualCurves.Length - 1);
                    var curve = actualCurves[curveIndex];
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                        curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - wanted[coordinate]), 0d, 1e-6d);
                }
            }

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(101, 101));
            Assert.Equal(7, expected.Topology.Count);
            foreach (var (x, y, inside) in expected.Topology)
                Assert.Equal(inside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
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

    private sealed class OracleCase(string name, Coord2 seed, int pathCount)
    {
        public string Name { get; } = name;
        public Coord2 Seed { get; } = seed;
        public int PathCount { get; } = pathCount;
        public List<OraclePath> Paths { get; } = [];
        public List<(int X, int Y, bool Inside)> Topology { get; } = [];
    }

    private sealed class OraclePath(int curveCount)
    {
        public int CurveCount { get; } = curveCount;
        public List<(int Index, double[] Coordinates)> Curves { get; } = [];
    }
}
