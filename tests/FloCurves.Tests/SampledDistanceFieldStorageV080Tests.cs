using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class SampledDistanceFieldStorageV080Tests
{
    [Fact]
    public void F32FieldsConvertSamplesToDoubleAndReturnMaxOutsideTheRaster()
    {
        var field = new F32SampledDistanceField(new ContourSize(2, 2), new[] { -1f, 0f, 2f, -3f });
        Assert.Equal(-3d, field.DistanceAtPoint(new ContourPosition(1, 1)));
        Assert.Equal(double.MaxValue, field.DistanceAtPoint(new ContourPosition(2, 0)));
        Assert.Equal(new[] { new Interval1D(0d, 1d) }, field.InterceptsOnLine(0d));
        Assert.Equal(new[] { new Interval1D(1d, 2d) }, field.InterceptsOnLine(1d));
        Assert.Empty(field.InterceptsOnLine(2d));
    }

    [Fact]
    public void U8FieldsUse127AsZeroAndKeepThePinnedFlatIndexAccess()
    {
        var field = new U8SampledDistanceField(new ContourSize(2, 2), new byte[] { 126, 127, 128, 255 });
        Assert.Equal(-1d, field.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(0d, field.DistanceAtPoint(new ContourPosition(1, 0)));
        Assert.Equal(1d, field.DistanceAtPoint(new ContourPosition(2, 0)));
        Assert.Equal(new[] { new Interval1D(0d, 1d) }, field.InterceptsOnLine(0d));
        Assert.Empty(field.InterceptsOnLine(1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => field.DistanceAtPoint(new ContourPosition(0, 2)));

        // Rust's U8 contour adapter uses flat indexing without clipping y to the declared height.
        var oversized = new U8SampledDistanceField(new ContourSize(2, 1), new byte[] { 126, 127, 126, 128 });
        Assert.Equal(new[] { new Interval1D(0d, 1d) }, oversized.InterceptsOnLine(1d));
    }
}
