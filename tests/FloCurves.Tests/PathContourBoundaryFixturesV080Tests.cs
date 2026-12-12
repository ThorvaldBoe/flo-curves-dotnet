using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathContourBoundaryFixturesV080Tests
{
    [Fact]
    public void SquarePathContourMatchesPinnedHalfOpenBoundaryMatrix()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(2d, 2d))
            .LineTo(new(8d, 2d)).LineTo(new(8d, 8d)).LineTo(new(2d, 8d)).LineTo(new(2d, 2d)).Build();
        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(12, 12));
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-contour-square-boundaries-0.8.0.csv"));

        Assert.Equal(43, fixture.Length);
        foreach (var line in fixture.Skip(1))
        {
            var fields = line.Split(',');
            var x = nuint.Parse(fields[0], CultureInfo.InvariantCulture);
            var y = nuint.Parse(fields[1], CultureInfo.InvariantCulture);
            var expected = bool.Parse(fields[2]);
            var actual = ContourQueries.PointIsInside(contour, new ContourPosition(x, y));
            Assert.Equal(expected, actual);
        }
    }
}