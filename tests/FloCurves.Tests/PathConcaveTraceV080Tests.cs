using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathConcaveTraceV080Tests
{
    private sealed record ExpectedHit(double X, double Y, string What);

    [Fact]
    public void TraceOutlineConcaveMatchesPinnedOrderedCShapeHits()
    {
        var expected = new Dictionary<string, List<ExpectedHit>>();
        string? currentCase = null;
        var fixture = !OperatingSystem.IsWindows()
            ? "concave-trace-0.8.0-linux.csv"
            : "concave-trace-0.8.0-windows.csv";
        foreach (var line in File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture)))
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
            {
                currentCase = fields[1];
                expected.Add(currentCase, new List<ExpectedHit>());
            }
            else
            {
                Assert.Equal("hit", fields[0]);
                expected[currentCase!].Add(new ExpectedHit(Parse(fields[2]), Parse(fields[3]), fields[4]));
            }
        }

        Assert.Equal(194, expected["complete"].Count);
        Assert.Equal(206, expected["sparse"].Count);
        Assert.Equal(2, expected["sparse"].Count(hit => hit.What == "None"));

        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
            new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];
        var polygon = PolygonRayCast(vertices);
        Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> sparseCast = (from, to) =>
        {
            var ray = to - from;
            var angle = Math.Atan2(ray.Y, ray.X) % (2d * Math.PI);
            if (angle < 0d) angle += 2d * Math.PI;
            return angle < 0.3d ? Array.Empty<RayCollision<Coord2, int>>() : polygon(from, to);
        };

        Compare("complete", PathConcaveFillAlgorithms.TraceOutlineConcave(new Coord2(12d, 50d),
            new FillSettings(), polygon));
        var sparse = PathConcaveFillAlgorithms.TraceOutlineConcave(new Coord2(12d, 50d),
            new FillSettings(), sparseCast);
        Assert.Contains(sparse, hit => !hit.What.HasValue);
        Compare("sparse", sparse);

        void Compare(string name, IReadOnlyList<RayCollision<Coord2, OptionalValue<int>>> actual)
        {
            var reference = expected[name];
            Assert.Equal(reference.Count, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.InRange(Math.Abs(reference[index].X - actual[index].Position.X), 0d, 1e-9d);
                Assert.InRange(Math.Abs(reference[index].Y - actual[index].Position.Y), 0d, 1e-9d);
                var what = actual[index].What.HasValue ? $"Some:{actual[index].What.Value}" : "None";
                Assert.Equal(reference[index].What, what);
            }
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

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
}




\n