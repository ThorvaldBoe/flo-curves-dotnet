using FloCurves;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathContourChiselParityV080Tests
{
    [Fact]
    public void ChiselMarchingSquaresEdgesStayWithinPinnedPointSpacing()
    {
        var (contour, _) = CenteredChisel();
        var loops = ContourTracing.TraceContoursFromSamples(contour);
        Assert.NotEmpty(loops);

        foreach (var loop in loops)
        {
            var points = loop.Select(edge => edge.ToCoords(contour.Size)).ToArray();
            AssertPointSpacing(points);
        }
    }

    [Fact]
    public void ChiselInterceptContoursStayWithinPinnedPointSpacing()
    {
        var (contour, _) = CenteredChisel();
        var loops = ContourTracing.TraceContoursFromIntercepts<Coord2>(contour);
        Assert.NotEmpty(loops);

        foreach (var loop in loops) AssertPointSpacing(loop);
    }

    [Fact]
    public void ChiselInterceptFittedPathMeetsPinnedCurveAndCornerErrorLimits()
    {
        var chisel = CreateChisel();
        var (contour, offset) = PathContour<Coord2>.CenterPath([chisel], 4);
        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(contour, 0.1d);
        var path = Assert.Single(paths);
        Assert.True(path.Segments.Count < 32);
        var sourceCurves = chisel.ToCurves();
        var maximumError = 0d;

        foreach (var curve in path.ToCurves())
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d) + offset - new Coord2(1d, 1d);
            var nearestDistance = sourceCurves.Min(sourceCurve =>
            {
                var t = BezierAlgorithms.NearestPointOnCurve(sourceCurve, point);
                return sourceCurve.PointAtPos(t).DistanceTo(point);
            });
            var isCorner = new[]
            {
                new Coord2(0d, 0d), new Coord2(12d, 36d),
                new Coord2(36d, 48d), new Coord2(24d, 12d)
            }.Any(corner => point.DistanceTo(corner) < 1.5d);

            if (isCorner) Assert.True(nearestDistance < 1d, $"Corner deviation {nearestDistance} at {point}.");
            else maximumError = Math.Max(maximumError, nearestDistance);
        }

        Assert.True(maximumError < 0.4d, $"Maximum non-corner error was {maximumError}.");
    }

    [Fact]
    public void ChiselPathDistanceFieldTraceMeetsPinnedCurveErrorAndCountLimits()
    {
        // Port of path_distance_field_tests.rs::trace_chisel_paths.
        var chisel = CreateChisel();
        var (field, offset) = PathDistanceField<Coord2>.CenterPath([chisel], 4);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);
        var path = Assert.Single(paths);
        var sourceCurves = chisel.ToCurves().ToArray();
        var tracedCurves = path.ToCurves().ToArray();

        Assert.True(tracedCurves.Length < 24, $"Distance-field trace used {tracedCurves.Length} curves.");
        var maximumError = 0d;
        foreach (var curve in tracedCurves)
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d) + offset - new Coord2(1d, 1d);
            var nearestDistance = sourceCurves.Min(sourceCurve => sourceCurve.DistanceTo(point));
            maximumError = Math.Max(maximumError, nearestDistance);
            Assert.True(Math.Abs(nearestDistance) < 0.4d,
                $"Traced point is {nearestDistance} from the source chisel curve.");
        }

        Assert.True(maximumError < 0.4d, $"Maximum chisel trace error was {maximumError}.");
    }

    private static (PathContour<Coord2> Contour, Coord2 Offset) CenteredChisel()
        => PathContour<Coord2>.CenterPath([CreateChisel()], 4);

    private static BezierPath<Coord2> CreateChisel()
        => BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(12d, 36d))
            .LineTo(new Coord2(36d, 48d))
            .LineTo(new Coord2(24d, 12d))
            .LineTo(new Coord2(0d, 0d))
            .Build();

    private static void AssertPointSpacing(IReadOnlyList<Coord2> points)
    {
        for (var index = 1; index < points.Count; index++)
        {
            var distance = points[index - 1].DistanceTo(points[index]);
            Assert.True(distance > 0.1d, $"Adjacent points are too close: {points[index - 1]} to {points[index]} ({distance}).");
            Assert.True(distance < 2d, $"Adjacent points are too far apart: {points[index - 1]} to {points[index]} ({distance}).");
        }
    }
}
