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
}
