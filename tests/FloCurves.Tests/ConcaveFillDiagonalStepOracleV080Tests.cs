using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class ConcaveFillDiagonalStepOracleV080Tests
{
    [Fact]
    public void DiagonalConcaveFillStepBoundaryMatchesPinnedRustGeometryAndTopology()
    {
        var expected = ReadExpected();
        Assert.Equal(3, expected.Count);
        Assert.All(expected.Values, item => Assert.Equal(16, item.CurveCount));

        var steps = new Dictionary<string, double>
        {
            ["below"] = Math.BitDecrement(50d),
            ["equal"] = 50d,
            ["above"] = Math.BitIncrement(50d)
        };
        Coord2[] vertices =
        [
            new(400d, 0d), new(700d, 400d), new(140d, 520d),
            new(360d, 280d), new(120d, 460d), new(0d, 300d)
        ];

        foreach (var (name, step) in steps)
        {
            var reference = expected[name];
            Assert.Equal(BitConverter.DoubleToInt64Bits(step), BitConverter.DoubleToInt64Bits(reference.Step));
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(380d, 140d),
                new FillSettings().WithStep(step), PolygonRayCast(vertices));
            Assert.NotNull(paths);
            Assert.Equal(reference.PathCount, paths!.Count);
            Assert.Equal(reference.CurveCount, paths.Sum(path => path.ToCurves().Count()));

            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var curves = paths[pathIndex].ToCurves().ToArray();
                Assert.Equal(reference.Paths[pathIndex].Count, curves.Length);
                for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
                {
                    var curve = curves[curveIndex];
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                        curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    var wanted = reference.Paths[pathIndex][curveIndex];
                    Assert.Equal(8, wanted.Length);
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - wanted[coordinate]), 0d, 1e-6d);
                }
            }

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(701, 561));
            Assert.Equal(4, reference.Topology.Count);
            foreach (var (x, y, inside) in reference.Topology)
                Assert.Equal(inside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    private static Dictionary<string, ExpectedCase> ReadExpected()
    {
        var result = new Dictionary<string, ExpectedCase>();
        ExpectedCase? current = null;
        foreach (var line in File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                     "concave-step-diagonal-0.8.0.csv")))
        {
            var fields = line.Split(',');
            switch (fields[0])
            {
                case "case":
                    current = new ExpectedCase(fields[1],
                        double.Parse(fields[2], CultureInfo.InvariantCulture),
                        int.Parse(fields[3], CultureInfo.InvariantCulture),
                        int.Parse(fields[4], CultureInfo.InvariantCulture));
                    result.Add(current.Name, current);
                    break;
                case "curve":
                    Assert.NotNull(current);
                    current!.Paths[int.Parse(fields[2], CultureInfo.InvariantCulture)].Add(
                        fields.Skip(4).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
                    break;
                case "topology":
                    Assert.NotNull(current);
                    current!.Topology.Add((int.Parse(fields[2], CultureInfo.InvariantCulture),
                        int.Parse(fields[3], CultureInfo.InvariantCulture), bool.Parse(fields[4])));
                    break;
                default:
                    throw new InvalidDataException($"Unknown diagonal step fixture row '{line}'.");
            }
        }
        return result;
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

    private sealed class ExpectedCase(string name, double step, int pathCount, int curveCount)
    {
        public string Name { get; } = name;
        public double Step { get; } = step;
        public int PathCount { get; } = pathCount;
        public int CurveCount { get; } = curveCount;
        public List<List<double[]>> Paths { get; } = Enumerable.Range(0, pathCount).Select(_ => new List<double[]>()).ToList();
        public List<(int X, int Y, bool Inside)> Topology { get; } = [];
    }
}