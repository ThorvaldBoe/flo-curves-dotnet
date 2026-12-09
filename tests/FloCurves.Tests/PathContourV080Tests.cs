using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathContourV080Tests
{
    [Fact]
    public void CloneCopiesPathContourEntriesAndPreservesIntercepts()
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(8d, 1d)).LineTo(new Coord2(8d, 8d))
            .LineTo(new Coord2(1d, 8d)).LineTo(new Coord2(1d, 1d)).Build();
        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(10, 10));

        var clone = contour.Clone();

        Assert.NotSame(contour, clone);
        Assert.Equal(contour.Size, clone.Size);
        Assert.Equal(contour.InterceptsOnLine(4d), clone.InterceptsOnLine(4d));
        Assert.Equal(contour.InterceptsOnColumn(4d), clone.InterceptsOnColumn(4d));
    }

    [Fact]
    public void DuplicateInterceptSideCheckMatchesRustForNaNTangents()
    {
        Assert.False(PathContour<Coord2>.SameTangentSide(double.NaN, double.NaN));
        Assert.False(PathContour<Coord2>.SameTangentSide(double.NaN, 1d));
        Assert.True(PathContour<Coord2>.SameTangentSide(0d, double.NaN));
    }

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

        Assert.InRange(interceptCount, 600, 602);
    }

    [Fact]
    public void CircleRowsAndColumnsProduceIdenticalRasterPixels()
    {
        var path = new Circle<Coord2>(new Coord2(500d, 500d), 300d).ToPath();
        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(1000, 1000));
        var width = checked((int)contour.Size.Width);
        var height = checked((int)contour.Size.Height);
        var pixelsFromRows = new bool[height][];
        for (var y = 0; y < height; y++)
        {
            var row = pixelsFromRows[y] = new bool[width];
            foreach (var span in contour.RoundedInterceptsOnLine(y))
            for (var x = (int)span.Start; x < (int)span.End; x++) row[x] = true;
        }

        for (var x = 0; x < width; x++)
        {
            var column = new bool[height];
            foreach (var span in contour.RoundedInterceptsOnColumn(x))
            for (var y = (int)span.Start; y < (int)span.End; y++) column[y] = true;
            for (var y = 0; y < height; y++)
                Assert.True(pixelsFromRows[y][x] == column[y],
                    $"Row/column mismatch at ({x}, {y}); row={string.Join(';', contour.RoundedInterceptsOnLine(y))}, column={string.Join(';', contour.RoundedInterceptsOnColumn(x))}");
        }
    }

    [Fact]
    public void PathContourCircleTracingFitsOneFinitePathNearItsSourceCircle()
    {
        const double radius = 300d;
        var path = new Circle<Coord2>(new Coord2(500d, 500d), radius).ToPath();
        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(1000, 1000));
        var traced = ContourTracing.TracePathsFromSamples<Coord2>(contour, 2d);
        var tracedPath = Assert.Single(traced);
        var curves = tracedPath.ToCurves().ToArray();

        Assert.NotEmpty(curves);
        Assert.True(curves.Length < 40, $"Result has {curves.Length} curves.");
        foreach (var curve in curves)
        for (var sample = 0; sample < 100; sample++)
        {
            var point = curve.PointAtPos(sample / 100d);
            var distance = point.DistanceTo(new Coord2(501d, 501d));
            Assert.True(distance - radius < 2d, $"Sample {point} was {distance} from the Rust fixture center.");
        }
    }

    [Fact]
    public void DirectCircleFitWithoutDistanceFieldMatchesPinnedRustTolerance()
    {
        // Port of path_distance_field_tests.rs::trace_circle_without_distance_field.
        const double radius = 300d;
        var center = new Coord2(500d, 500d);
        var circlePath = new Circle<Coord2>(center, radius).ToPath();
        var circlePoints = circlePath.ToCurves<Curve<Coord2>>()
            .SelectMany(curve => CurveWalking.WalkCurveEvenlyMap(
                curve, 1d, 0.1d, section => section.PointAtPos(1d)))
            .ToArray();
        var tracedCircle = CurveFitting.FitCurve<Coord2>(circlePoints, 0.1d);

        Assert.NotNull(tracedCircle);
        Assert.True(tracedCircle.Count < 20, $"Result has {tracedCircle.Count} curves.");

        var sampleNumber = 0;
        foreach (var curve in tracedCircle)
        for (var sample = 0; sample < 100; sample++)
        {
            sampleNumber++;
            var point = curve.PointAtPos(sample / 100d);
            var distance = point.DistanceTo(center);
            Assert.True(distance - radius < 1d,
                $"Point #{sampleNumber} at distance {distance:R} from {center}.");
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

        static void CheckSpanRadii(IReadOnlyList<IndexRange1D> spans, Func<double, Coord2> pointAt)
        {
            static void CheckRadius(Coord2 point, Coord2 center, double radius)
                => Assert.True(Math.Abs(point.DistanceTo(center) - radius) < 2d,
                    $"Point {point} was not within 2px of radius {radius}.");

            if (spans.Count == 1)
            {
                CheckRadius(pointAt((double)spans[0].Start), new Coord2(500d, 500d), 300d);
                CheckRadius(pointAt((double)spans[0].End), new Coord2(500d, 500d), 300d);
            }
            else if (spans.Count == 2)
            {
                CheckRadius(pointAt((double)spans[0].Start), new Coord2(500d, 500d), 300d);
                CheckRadius(pointAt((double)spans[0].End), new Coord2(500d, 500d), 200d);
                CheckRadius(pointAt((double)spans[1].Start), new Coord2(500d, 500d), 200d);
                CheckRadius(pointAt((double)spans[1].End), new Coord2(500d, 500d), 300d);
            }
        }

        var height = checked((int)contour.Size.Height);
        for (var y = 0; y < height; y++)
        {
            var row = contour.RoundedInterceptsOnLine(y);
            var column = contour.RoundedInterceptsOnColumn(y);
            Assert.Equal(row.Count, column.Count);
            Assert.InRange(row.Count, 0, 2);
            CheckSpanRadii(row, x => new Coord2(x, y));
            CheckSpanRadii(column, yValue => new Coord2(y, yValue));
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

    [Fact]
    public void CenteringAnEmptyPathSetUsesThePinnedEmptyBounds()
    {
        var (contour, offset) = PathContour<Coord2>.CenterPath(Array.Empty<BezierPath<Coord2>>(), border: 3);

        Assert.Equal(new Coord2(-4d, -4d), offset);
        Assert.Equal(new ContourSize(8, 8), contour.Size);
        Assert.Empty(contour.InterceptsOnLine(0d));
        Assert.Empty(contour.InterceptsOnColumn(0d));
    }

    [Fact]
    public void SingleCubicLoopPairsItsTwoScanlineCrossingsAndDropsItsZeroWidthClosure()
    {
        var loop = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .CurveTo((new Coord2(0d, 4d), new Coord2(4d, 4d)), new Coord2(0d, 0d))
            .Build();
        var contour = PathContour<Coord2>.FromPath([loop], new ContourSize(5, 4));

        Assert.Empty(contour.InterceptsOnLine(0d));
        var span = Assert.Single(contour.InterceptsOnLine(1d));
        var rootOffset = Math.Sqrt(2d / 3d);
        Assert.InRange(Math.Abs(span.Start - (1d - rootOffset) / 2d), 0d, 1e-8d);
        Assert.InRange(Math.Abs(span.End - (1d + rootOffset) / 2d), 0d, 1e-8d);
    }

    [Fact]
    public void SingleCubicLoopVerticalTangentColumnHasNoFilledSpan()
    {
        var loop = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .CurveTo((new Coord2(0d, 4d), new Coord2(4d, 4d)), new Coord2(0d, 0d))
            .Build();
        var contour = PathContour<Coord2>.FromPath([loop], new ContourSize(5, 4));

        const double tangentX = 16d / 9d;
        const double offset = 1e-6d;
        Assert.Empty(contour.InterceptsOnColumn(tangentX));
        Assert.Empty(contour.InterceptsOnColumn(tangentX + offset));

        var nearTangent = Assert.Single(contour.InterceptsOnColumn(tangentX - offset));
        Assert.True(nearTangent.Start < nearTangent.End);
        Assert.InRange(Math.Abs((nearTangent.Start + nearTangent.End) / 2d - 8d / 3d), 0d, 0.01d);
        var horizontalCrossings = Assert.Single(contour.InterceptsOnLine(8d / 3d));
        Assert.InRange(Math.Abs(horizontalCrossings.Start - 8d / 9d), 0d, 1e-8d);
        Assert.InRange(Math.Abs(horizontalCrossings.End - 16d / 9d), 0d, 1e-8d);
    }

    [Fact]
    public void PolygonVertexColumnsAndRowsKeepTheirSharedBoundaryCrossings()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d))
            .LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d))
            .LineTo(new Coord2(1d, 1d))
            .Build();
        var contour = PathContour<Coord2>.FromPath([rectangle], new ContourSize(7, 7));
        var expected = new[] { new Interval1D(1d, 5d) };

        Assert.Equal(expected, contour.InterceptsOnLine(1d));
        Assert.Equal(expected, contour.InterceptsOnLine(5d));
        Assert.Equal(expected, contour.InterceptsOnColumn(1d));
        Assert.Equal(expected, contour.InterceptsOnColumn(5d));
    }
}
