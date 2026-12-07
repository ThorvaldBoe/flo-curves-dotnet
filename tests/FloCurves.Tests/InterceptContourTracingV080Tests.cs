using FloCurves;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class InterceptContourTracingV080Tests
{
    [Fact]
    public void CenteredChiselInterceptTracingStaysOnItsSourcePath()
    {
        var chisel = CreateChisel();
        var (contour, offset) = PathContour<Coord2>.CenterPath(new[] { chisel }, 4);
        var tracedLoops = ContourTracing.TraceContoursFromIntercepts<Coord2>(contour);
        var points = Assert.Single(tracedLoops);
        Assert.True(points.Count > 10);

        var sourceCurves = chisel.ToCurves();
        var maximumError = 0d;
        foreach (var sample in points)
        {
            var originalPoint = sample + offset - new Coord2(1d, 1d);
            var nearestDistance = sourceCurves.Min(curve =>
            {
                var t = BezierAlgorithms.NearestPointOnCurve(curve, originalPoint);
                return curve.PointAtPos(t).DistanceTo(originalPoint);
            });
            maximumError = Math.Max(maximumError, nearestDistance);
        }
        Assert.InRange(maximumError, 0d, 0.01d);
    }

    [Fact]
    public void InterceptRefinementCanFitAClosedPath()
    {
        var chisel = CreateChisel();
        var (contour, _) = PathContour<Coord2>.CenterPath(new[] { chisel }, 4);

        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(contour, 0.1d);

        var path = Assert.Single(paths);
        Assert.NotEmpty(path.Segments);
        Assert.True(path.StartPoint.DistanceTo(path.Segments[^1].EndPoint) < 1e-8d);
    }

    private static BezierPath<Coord2> CreateChisel()
        => BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(12d, 36d))
            .LineTo(new Coord2(36d, 48d))
            .LineTo(new Coord2(24d, 12d))
            .LineTo(new Coord2(0d, 0d))
            .Build();
}
