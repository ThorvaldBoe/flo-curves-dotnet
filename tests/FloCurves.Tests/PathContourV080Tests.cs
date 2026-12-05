using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class PathContourV080Tests
{
    [Fact]
    public void CircleRowsStayNearTheCircleAndMatchThePinnedInterceptCount()
    {
        const double radius = 300d;
        var center = new Coord2(500d, 500d);
        var path = new Circle<Coord2>(center, radius).ToPath();
        var contour = PathContour<Coord2>.FromPath(new IBezierPath<Coord2>[] { path }, new ContourSize(1000, 1000));
        var interceptCount = 0;

        for (var y = 0; y < 1000; y++)
        foreach (var span in contour.InterceptsOnLine(y))
        {
            interceptCount++;
            Assert.InRange(Math.Abs(new Coord2(span.Start, y).DistanceTo(center) - radius), 0d, 2d);
            Assert.InRange(Math.Abs(new Coord2(span.End, y).DistanceTo(center) - radius), 0d, 2d);
        }

        Assert.InRange(interceptCount, 599, 602);
    }

    [Fact]
    public void CircleRowsAndColumnsProduceIdenticalRasterPixels()
    {
        var path = new Circle<Coord2>(new Coord2(500d, 500d), 300d).ToPath();
        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(1000, 1000));
        var pixelsFromRows = new bool[contour.Size.Height][];
        for (var y = 0; y < contour.Size.Height; y++)
        {
            var row = pixelsFromRows[y] = new bool[contour.Size.Width];
            foreach (var span in contour.RoundedInterceptsOnLine(y))
            for (var x = (int)span.Start; x < (int)span.End; x++) row[x] = true;
        }

        for (var x = 0; x < contour.Size.Width; x++)
        {
            var column = new bool[contour.Size.Height];
            foreach (var span in contour.RoundedInterceptsOnColumn(x))
            for (var y = (int)span.Start; y < (int)span.End; y++) column[y] = true;
            for (var y = 0; y < contour.Size.Height; y++)
                Assert.True(pixelsFromRows[y][x] == column[y],
                    $"Row/column mismatch at ({x}, {y}); row={string.Join(';', contour.RoundedInterceptsOnLine(y))}, column={string.Join(';', contour.RoundedInterceptsOnColumn(x))}");
        }
    }

    [Fact]
    public void ConcentricPathsUseEvenOddFillForDoughnutRowsAndColumns()
    {
        var center = new Coord2(500d, 500d);
        var outer = new Circle<Coord2>(center, 300d).ToPath();
        var inner = new Circle<Coord2>(center, 200d).ToPath();
        var contour = PathContour<Coord2>.FromPath(new IBezierPath<Coord2>[] { outer, inner }, new ContourSize(1000, 1000));
        var interceptCount = 0;

        for (var y = 0; y < contour.Size.Height; y++)
        {
            var row = contour.RoundedInterceptsOnLine(y);
            var column = contour.RoundedInterceptsOnColumn(y);
            Assert.Equal(row.Count, column.Count);
            Assert.InRange(row.Count, 0, 2);
            interceptCount += contour.InterceptsOnLine(y).Count;
        }

        Assert.InRange(interceptCount, 997, 1003);
    }

    [Fact]
    public void CenterPathReturnsRestorationOffsetAndKeepsBorder()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(-2d, 3d))
            .LineTo(new Coord2(18d, 3d))
            .LineTo(new Coord2(18d, 13d))
            .LineTo(new Coord2(-2d, 13d))
            .LineTo(new Coord2(-2d, 3d))
            .Build();

        var (contour, offset) = PathContour<Coord2>.CenterPath(new[] { path }, 4);

        Assert.Equal(new Coord2(-7d, -2d), offset);
        Assert.Equal(new ContourSize(30, 20), contour.Size);
        Assert.NotEmpty(contour.InterceptsOnLine(10d));
        Assert.Empty(contour.InterceptsOnLine(0d));
        Assert.True(ContourQueries.PointIsInside(contour, new ContourPosition(5, 10)));
        Assert.False(ContourQueries.PointIsInside(contour, new ContourPosition(0, 10)));
    }
}
