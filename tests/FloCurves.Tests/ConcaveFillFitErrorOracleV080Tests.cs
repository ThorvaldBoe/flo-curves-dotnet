using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class ConcaveFillFitErrorOracleV080Tests
{
    [Fact]
    public void ConcaveFillFitErrorBoundariesMatchPinnedRustGeometry()
    {
        var cases = new Dictionary<string, OracleCase>();
        OracleCase? current = null;
        foreach (var line in File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                     "concave-fit-error-0.8.0.csv")))
        {
            var fields = line.Split(',');
            switch (fields[0])
            {
                case "case":
                    current = new OracleCase(fields[1], int.Parse(fields[2], CultureInfo.InvariantCulture));
                    cases.Add(current.Name, current);
                    break;
                case "path":
                    Assert.NotNull(current);
                    current!.Paths.Add(new OraclePath(int.Parse(fields[3], CultureInfo.InvariantCulture)));
                    break;
                case "curve":
                    Assert.NotNull(current);
                    var pathIndex = int.Parse(fields[2], CultureInfo.InvariantCulture);
                    var values = fields.Skip(4).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(8, values.Length);
                    current!.Paths[pathIndex].Curves.Add(values);
                    break;
                default:
                    throw new InvalidDataException($"Unknown concave fit-error fixture row '{line}'.");
            }
        }

        Assert.Equal(5, cases.Count);
        var fitErrors = new Dictionary<string, double>
        {
            ["zero"] = 0d,
            ["below_default"] = Math.BitDecrement(0.5d),
            ["default"] = 0.5d,
            ["above_default"] = Math.BitIncrement(0.5d),
            ["positive_infinity"] = double.PositiveInfinity
        };
        var vertices = new Coord2[]
        {
            new(0d, 0d), new(100d, 0d), new(100d, 40d),
            new(40d, 40d), new(40d, 100d), new(0d, 100d)
        };

        foreach (var (name, fitError) in fitErrors)
        {
            var expected = cases[name];
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(20d, 20d),
                new FillSettings().WithFitError(fitError), PolygonRayCast(vertices));

            Assert.NotNull(paths);
            Assert.Equal(expected.PathCount, paths!.Count);
            Assert.Equal(expected.Paths.Count, paths.Count);
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var actualCurves = paths[pathIndex].ToCurves().ToArray();
                var expectedCurves = expected.Paths[pathIndex].Curves;
                Assert.Equal(expected.Paths[pathIndex].CurveCount, expectedCurves.Count);
                Assert.Equal(expectedCurves.Count, actualCurves.Length);
                for (var curveIndex = 0; curveIndex < actualCurves.Length; curveIndex++)
                {
                    var curve = actualCurves[curveIndex];
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                        curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expectedCurves[curveIndex][coordinate]), 0d, 1e-6d);
                }
            }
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

    private sealed class OracleCase(string name, int pathCount)
    {
        public string Name { get; } = name;
        public int PathCount { get; } = pathCount;
        public List<OraclePath> Paths { get; } = [];
    }

    private sealed class OraclePath(int curveCount)
    {
        public int CurveCount { get; } = curveCount;
        public List<double[]> Curves { get; } = [];
    }
}
