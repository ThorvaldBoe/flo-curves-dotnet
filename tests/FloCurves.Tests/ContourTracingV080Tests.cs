using FloCurves;
using FloCurves.V0_8_0.Arc;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class ContourTracingV080Tests
{
    [Fact]
    public void SinglePixelProducesOneClosedMarchingSquaresLoop()
    {
        var contour = new BoolSampledContour(new ContourSize(3, 3), new[]
        {
            false, false, false,
            false, true, false,
            false, false, false
        });

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.Equal(5, loop.Count);
    }

    [Fact]
    public void FilledBlockProducesAClosedLoopWithOnlyValidEncodedEdges()
    {
        var values = new bool[36];
        for (var y = 1; y < 5; y++)
        for (var x = 1; x < 5; x++) values[y * 6 + x] = true;
        var contour = new BoolSampledContour(new ContourSize(6, 6), values);

        var loops = ContourTracing.TraceContoursFromSamples(contour);

        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.All(loop, edge => Assert.InRange(edge.Value, 0, 2 * 7 * 7 - 1));
    }

    [Fact]
    public void DistanceFieldTracingInterpolatesCircleBoundaryAndFitsAPath()
    {
        var center = new Coord2(128d, 128d);
        var path = new Circle<Coord2>(center, 80d).ToPath();
        var field = FloCurves.V0_8_0.Rasterize.PathDistanceField<Coord2>.FromPath(
            new FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>[] { path }, new ContourSize(256, 256));

        var loops = ContourTracing.TraceContoursFromDistanceField<Coord2>(field);
        var loop = Assert.Single(loops);
        Assert.Equal(loop[0], loop[^1]);
        Assert.True(loop.Count > 200);
        foreach (var point in loop)
            Assert.InRange(Math.Abs(point.DistanceTo(center) - 80d), 0d, 2d);

        var fitted = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 2d);
        var fittedPath = Assert.Single(fitted);
        Assert.NotEmpty(fittedPath.Segments);
        foreach (var curve in fittedPath.ToCurves())
        for (var step = 0; step < 20; step++)
            Assert.InRange(Math.Abs(curve.PointAtPos(step / 20d).DistanceTo(center) - 80d), 0d, 3d);
    }
}
