using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class CurveDistortionV080Tests
{
    [Fact]
    public void DistortingStraightCurveIntoSineWavePreservesMappingWithinPinnedTolerance()
    {
        // Port of distort.rs::line_to_sine_wave; retain its distance-walk sampling as well as denser supplemental samples.
        var source = Curve<Coord2>.FromPoints(new(100d, 100d),
            (new Coord2(100d, 100d), new Coord2(400d, 100d)), new(400d, 100d));
        var output = CurveDistortion.DistortCurve(source,
            (point, _) => new Coord2(point.X, point.Y + Math.Sin(point.X * 20d)), 1d, 1d);
        Assert.NotNull(output);
        Assert.NotEmpty(output!);
        foreach (var curve in output!)
        for (var index = 0; index <= 100; index++)
        {
            var point = curve.PointAtPos(index / 100d);
            var expected = 100d + Math.Sin(point.X * 20d);
            Assert.InRange(Math.Abs(point.Y - expected), 0d, 4d);
        }

        foreach (var curve in output!)
        foreach (var section in CurveWalking.WalkCurveEvenly(curve, 1d, 0.1d))
        {
            var (tMin, tMax) = section.OriginalCurveTValues();
            var tMid = (tMin + tMax) / 2d;
            var point = section.PointAtPos(tMid);
            var expected = 100d + Math.Sin(point.X * 20d);
            Assert.InRange(Math.Abs(point.Y - expected), 0d, 4d);
        }
    }

    [Fact]
    public void DistortingPathMapsItsStartAndFitsEachOutputSegment()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d)).LineTo(new(10d, 0d)).Build();
        var output = CurveDistortion.DistortPath(path,
            (point, _, _) => new Coord2(point.X, point.Y + Math.Sin(point.X)), 0.25d, 0.05d);
        Assert.NotNull(output);
        Assert.NotEmpty(output!.Segments);
        Assert.InRange(output.StartPoint.DistanceTo(new Coord2(0d, 0d)), 0d, 0.001d);
        Assert.InRange(output.Segments[^1].EndPoint.DistanceTo(new Coord2(10d, Math.Sin(10d))), 0d, 0.01d);
    }

    [Fact]
    public void DistortingEmptyPathReturnsNull()
    {
        var empty = BezierPath<Coord2>.FromPoints(new(0d, 0d), Array.Empty<PathSegment<Coord2>>());
        Assert.Null(CurveDistortion.DistortPath(empty, (point, _, _) => point, 1d, 0.1d));
    }
}
