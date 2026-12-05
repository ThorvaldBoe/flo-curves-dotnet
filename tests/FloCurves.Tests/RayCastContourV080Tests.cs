using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class RayCastContourV080Tests
{
    [Fact]
    public void ClipsSpansToContourWidthAndDropsEmptySpans()
    {
        var contour = new RayCastContour(_ => new[]
        {
            new Interval1D(-3d, 2d), new Interval1D(4d, 12d),
            new Interval1D(-8d, -1d), new Interval1D(10d, 12d),
            new Interval1D(6d, 6d)
        }, new ContourSize(10, 4));

        Assert.Equal(new[] { new Interval1D(0d, 2d), new Interval1D(4d, 10d) }, contour.InterceptsOnLine(1d));
    }

    [Fact]
    public void WithScalePassesScaledYAndPreservesOriginal()
    {
        var seen = new List<double>();
        var contour = new RayCastContour(y => { seen.Add(y); return new[] { new Interval1D(1d, 2d) }; }, new ContourSize(5, 5));
        var scaled = contour.WithScale(2.5d);

        Assert.Equal(new[] { new Interval1D(1d, 2d) }, scaled.InterceptsOnLine(3d));
        Assert.Equal(new[] { 7.5d }, seen);
        contour.InterceptsOnLine(3d);
        Assert.Equal(new[] { 7.5d, 3d }, seen);
    }

    [Fact]
    public void RoundsUpToPixelCoordinatesAndMergesTouchingOrOverlappingSpans()
    {
        var contour = new RayCastContour(_ => new[]
        {
            new Interval1D(0.1d, 1d), new Interval1D(1d, 2.1d),
            new Interval1D(2.01d, 3d), new Interval1D(5.1d, 5.2d)
        }, new ContourSize(8, 1));

        Assert.Equal(new[] { new Interval1D(1d, 3d), new Interval1D(6d, 6d) }.Where(i => !i.IsEmpty), contour.RoundedInterceptsOnLine(0d));
    }

    [Fact]
    public void CircleSpansProduceStableRoundedRowsAcrossFractionalRadii()
    {
        for (var step = 0; step <= 1000; step++)
        {
            var radius = step / 100d;
            var center = Math.Ceiling(radius) + 1d;
            var diameter = (int)center * 2 + 1;
            var contour = new RayCastContour(y =>
            {
                var offset = y - center;
                if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
                var halfWidth = Math.Sqrt(radius * radius - offset * offset);
                return new[] { new Interval1D(center - halfWidth, center + halfWidth) };
            }, new ContourSize(diameter, diameter));

            for (var y = 0; y < diameter; y++)
            {
                var spans = contour.RoundedInterceptsOnLine(y);
                var previousEnd = 0d;
                foreach (var span in spans)
                {
                    Assert.True(span.Start >= previousEnd && span.Start < span.End && span.End <= diameter);
                    previousEnd = span.End;
                }
            }
        }
    }
}

