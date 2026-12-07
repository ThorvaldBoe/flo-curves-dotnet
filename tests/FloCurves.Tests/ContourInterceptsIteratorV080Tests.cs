using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class ContourInterceptsIteratorV080Tests
{
    [Fact]
    public void IteratorReturnsRoundedInterceptsOnceForEachContourRow()
    {
        var contour = new BoolSampledContour(new ContourSize(4, 3), new[]
        {
            false, true, true, false,
            true, true, false, false,
            false, false, false, false
        });

        var rows = new ContourInterceptsIterator(contour).ToArray();

        Assert.Equal(3, rows.Length);
        Assert.Equal(new[] { new Interval1D(1d, 3d) }, rows[0]);
        Assert.Equal(new[] { new Interval1D(0d, 2d) }, rows[1]);
        Assert.Empty(rows[2]);
    }

    [Fact]
    public void ParabolaInterceptIsPubliclyConstructible()
    {
        var value = new ParabolaIntercept(2.5d, new Parabola(3d, 4d));
        Assert.Equal(2.5d, value.InterceptXPosition);
        Assert.Equal(3d, value.Parabola.X);
        Assert.Equal(4d, value.Parabola.Y);
    }
}
