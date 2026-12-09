using System.Globalization;
using FloCurves.Geometry;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests.Path;

public class PathClosestPointFixturesTests
{
    [Fact]
    public void ClosestPointRetainsFirstSectionForExactDistanceTies()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "path-closest-point-ties-0.8.0.csv");
        var lines = File.ReadAllLines(fixturePath);
        Assert.Equal(3, lines.Length);

        foreach (var line in lines.Skip(1))
        {
            var row = line.Split(',');
            var (path, query) = row[0] switch
            {
                "shared_vertex" => (BuildSharedVertexPath(), new Coord2(1d, 1d)),
                "coincident_sections" => (BuildCoincidentSectionsPath(), new Coord2(0.5d, 1d)),
                _ => throw new InvalidDataException($"Unknown fixture case: {row[0]}")
            };

            var expectedIndex = nuint.Parse(row[1], CultureInfo.InvariantCulture);
            var expectedT = double.Parse(row[2], CultureInfo.InvariantCulture);
            var expectedDistance = double.Parse(row[3], CultureInfo.InvariantCulture);
            var expectedPoint = new Coord2(
                double.Parse(row[4], CultureInfo.InvariantCulture),
                double.Parse(row[5], CultureInfo.InvariantCulture));

            var actual = Path080.PathAlgorithms.ClosestPoint(path, query);

            Assert.Equal(expectedIndex, actual.CurveIndex);
            Assert.InRange(Math.Abs(expectedT - actual.T), 0d, 1e-12d);
            Assert.InRange(Math.Abs(expectedDistance - actual.Distance), 0d, 1e-12d);
            Assert.InRange(expectedPoint.DistanceTo(actual.Point), 0d, 1e-12d);
        }
    }

    private static Path080.BezierPath<Coord2> BuildSharedVertexPath()
        => Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 0d))
            .CurveTo((new(4d / 3d, 0d), new(5d / 3d, 0d)), new(2d, 0d))
            .Build();

    private static Path080.BezierPath<Coord2> BuildCoincidentSectionsPath()
        => Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(1d / 3d, 0d), new(2d / 3d, 0d)), new(1d, 0d))
            .CurveTo((new(2d / 3d, 0d), new(1d / 3d, 0d)), new(0d, 0d))
            .Build();
}