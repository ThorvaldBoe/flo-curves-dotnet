using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class PathContainsPointWindingV031Tests
{
    [Fact]
    public void ReversedSquareWindingMatchesPinnedRustContainment()
    {
        IBezierPath<Coord2> reversedSquare = BezierPath<Coord2>.FromPoints(new(1d, 2d), new[]
        {
            new PathSegment<Coord2>(new(1d, 4d), new(1d, 6d), new(1d, 8d)),
            new PathSegment<Coord2>(new(3d, 8d), new(6d, 8d), new(9d, 8d)),
            new PathSegment<Coord2>(new(9d, 6d), new(9d, 4d), new(9d, 2d)),
            new PathSegment<Coord2>(new(6d, 2d), new(3d, 2d), new(1d, 2d))
        });
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-contains-point-square-reversed-0.3.1.csv"));

        Assert.Equal(14, fixture.Length);
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            Assert.Equal("point", fields[0]);
            var x = double.Parse(fields[1], CultureInfo.InvariantCulture);
            var y = double.Parse(fields[2], CultureInfo.InvariantCulture);
            var expected = bool.Parse(fields[3]);
            var actual = PathAlgorithms.ContainsPoint(reversedSquare, new Coord2(x, y));
            Assert.True(expected == actual,
                $"Reversed winding at ({x:R},{y:R}): Rust={expected}, C#={actual}");
        }
    }
}
