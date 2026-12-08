using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class ContourTracingV031Tests
{
    [Fact]
    public void SinglePixelTracesOneClosedLoopFromTheVersionedBitmapContract()
    {
        var contour = new BoolSampledContour(new(3, 3),
        [
            false, false, false,
            false, true, false,
            false, false, false
        ]);

        var loop = Assert.Single(ContourTracing.TraceContoursFromSamples(contour));

        Assert.Equal(loop[0], loop[^1]);
        Assert.Equal(5, loop.Count);
    }

    [Fact]
    public void EdgeTracingEnumeratesItsSourceOnce()
    {
        var contour = new BoolSampledContour(new(3, 3),
        [
            false, false, false,
            false, true, false,
            false, false, false
        ]);
        var sourceEdges = contour.EdgeCellIterator().ToArray();
        var enumerations = 0;

        IEnumerable<(ContourPosition Position, ContourCell Cell)> OnePass()
        {
            if (++enumerations > 1) throw new InvalidOperationException("The edge source may only be enumerated once.");
            return sourceEdges;
        }

        var loop = Assert.Single(ContourTracing.TraceContoursFromEdges(OnePass(), contour.Size));

        Assert.Equal(1, enumerations);
        Assert.Equal(loop[0], loop[^1]);
    }

    [Fact]
    public void DistanceFieldTracingFitsAClosedPathWithThe031Fitter()
    {
        var field = new F64SampledDistanceField(new(3, 3),
        [
            1d, 1d, 1d,
            1d, -1d, 1d,
            1d, 1d, 1d
        ]);

        var points = Assert.Single(ContourTracing.TraceContoursFromDistanceField<Coord2>(field));
        Assert.Equal(points[0], points[^1]);
        var path = Assert.Single(ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.25d));

        Assert.NotEmpty(path.Segments);
        Assert.Equal(path.StartPoint, path.Segments[^1].EndPoint);
    }
    [Fact]
    public void CirclePathFromSamplesMatchesPinned031RadialError()
    {
        // Mirrors flo_curves 0.3.1 tests/bezier/vectorize/marching_squares_tests.rs::circle_path_from_contours.
        const int size = 100;
        const double radius = 30d;
        var center = size / 2d;
        var contour = new BoolSampledContour(new(size, size), Enumerable.Range(0, size * size).Select(position =>
        {
            var x = position % size - center;
            var y = position / size - center;
            return x * x + y * y <= radius * radius;
        }));

        var circle = Assert.Single(ContourTracing.TracePathsFromSamples<Coord2>(contour, 1.5d));
        var maxError = circle.ToCurves().SelectMany(curve => Enumerable.Range(0, 100)
            .Select(step => Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(new Coord2(center + 1d, center + 1d)) - radius)))
            .Max();

        Assert.True(maxError <= 1.5d, $"Maximum radial error {maxError} exceeds 1.5.");
    }

    [Fact]
    public void CirclePathFromDistanceFieldMatchesPinned031CurveCountAndRadialError()
    {
        // Mirrors flo_curves 0.3.1 tests/bezier/vectorize/marching_squares_tests.rs::circle_path_from_distance_field.
        const int size = 100;
        const double radius = 30d;
        var center = size / 2d;
        var field = new F64SampledDistanceField(new(size, size), Enumerable.Range(0, size * size).Select(position =>
        {
            var x = position % size - center;
            var y = position / size - center;
            return Math.Sqrt(x * x + y * y) - radius;
        }));

        var circle = Assert.Single(ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d));
        var curves = circle.ToCurves();
        Assert.True(curves.Length < 10, $"Path has {curves.Length} curves.");
        var maxError = curves.SelectMany(curve => Enumerable.Range(0, 100)
            .Select(step => Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(new Coord2(center + 1d, center + 1d)) - radius)))
            .Max();

        Assert.True(maxError <= 0.2d, $"Maximum radial error {maxError} exceeds 0.2.");
    }

    [Fact]
    public void TripleDiagonalSamplesTraceThreeClosedLoopsAsPinnedBy031()
    {
        // Mirrors flo_curves 0.3.1 tests/bezier/vectorize/marching_squares_tests.rs::triple_loops.
        var contour = new U8SampledContour(new(3, 3),
        [
            1, 0, 0,
            0, 1, 0,
            0, 0, 1
        ]);

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        Assert.Equal(3, loops.Count);
        Assert.All(loops, loop =>
        {
            Assert.NotEmpty(loop);
            Assert.Equal(loop[0], loop[^1]);
        });
    }

    [Fact]
    public void PerimeterWithoutGridEdgeSamplesTracesTwoClosedLoopsAsPinnedBy031()
    {
        // Mirrors flo_curves 0.3.1 tests/bezier/vectorize/marching_squares_tests.rs::perimeter_without_edges.
        var contour = new U8SampledContour(new(5, 5),
        [
            0, 0, 0, 0, 0,
            0, 1, 1, 1, 0,
            0, 1, 0, 1, 0,
            0, 1, 1, 1, 0,
            0, 0, 0, 0, 0
        ]);

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        Assert.Equal(2, loops.Count);
        Assert.All(loops, loop =>
        {
            Assert.NotEmpty(loop);
            Assert.Equal(loop[0], loop[^1]);
        });
    }
}
