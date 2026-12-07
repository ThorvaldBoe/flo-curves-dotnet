using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class SampleContourPathFittingV080Tests
{
    [Fact]
    public void CircularSampleContourFitsOneCompactPathWithinPinnedError()
    {
        const double radius = 30d;
        var center = Math.Ceiling(radius) + 1d;
        var diameter = (int)center * 2 + 1;
        var contour = new RayCastContour(y =>
        {
            var offset = y - center;
            if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
            var halfWidth = Math.Sqrt(radius * radius - offset * offset);
            return new[] { new Interval1D(center - halfWidth, center + halfWidth) };
        }, new ContourSize(diameter, diameter));

        var paths = ContourTracing.TracePathsFromSamples<Coord2>(contour, 1.5d);

        var path = Assert.Single(paths);
        var curves = path.ToCurves();
        Assert.InRange(curves.Length, 1, 39);
        foreach (var curve in curves)
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d);
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(32d, 32d)) - radius), 0d, 1.5d);
        }
    }
}
