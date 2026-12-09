using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class PathConcaveFillMinGapV080Tests
{
    [Fact]
    public void MinGapBoundaryMatchesPinnedRustOracle()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            OperatingSystem.IsWindows() ? "concave-min-gap-boundary-0.8.0.csv" : "concave-min-gap-boundary-0.8.0-linux.csv"));
        var cases = new List<OracleCase>();
        OracleCase? current = null;
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            switch (fields[0])
            {
                case "case":
                    current = new OracleCase(
                        int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                        double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                        fields[3] == "None" ? null : 5d,
                        int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture));
                    cases.Add(current);
                    break;
                case "path":
                    Assert.NotNull(current);
                    current!.Paths.Add(new OraclePath(int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture)));
                    break;
                case "curve":
                    Assert.NotNull(current);
                    var pathIndex = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
                    var values = fields.Skip(3).Select(value => double.Parse(value,
                        System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(8, values.Length);
                    current!.Paths[pathIndex].Curves.Add(values);
                    break;
                case "topology":
                    Assert.NotNull(current);
                    current!.Topology.Add((
                        int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                        int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                        bool.Parse(fields[3])));
                    break;
            }
        }

        Assert.Equal(5, cases.Count);
        foreach (var expected in cases)
        {
            var vertices = CreatePolygon(expected.Width);
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(100d, 20d),
                new FillSettings().WithMinGap(expected.MinGap), PolygonRayCast(vertices));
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

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(201, 121));
            Assert.Equal(15, expected.Topology.Count);
            foreach (var (x, y, inside) in expected.Topology)
                Assert.Equal(inside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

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
                collisions.Add((rayPosition,
                    new RayCollision<Coord2, int>(from + ray * rayPosition, index)));
            }
            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };

    private sealed class OracleCase(int id, double width, double? minGap, int pathCount)
    {
        public int Id { get; } = id;
        public double Width { get; } = width;
        public double? MinGap { get; } = minGap;
        public int PathCount { get; } = pathCount;
        public List<OraclePath> Paths { get; } = [];
        public List<(int X, int Y, bool Inside)> Topology { get; } = [];
    }

    private sealed class OraclePath(int curveCount)
    {
        public int CurveCount { get; } = curveCount;
        public List<double[]> Curves { get; } = [];
    }
}


