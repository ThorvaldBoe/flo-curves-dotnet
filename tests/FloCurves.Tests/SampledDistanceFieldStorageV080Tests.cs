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

    [Fact]
    public void ZeroWidthSampledFieldsAcceptNativeWidthHeightAndReturnEmptyRows()
    {
        var size = new ContourSize(0, (nuint)int.MaxValue + (nuint)1);
        var rowPastInt32 = (double)int.MaxValue + 1d;

        var boolean = new BoolSampledContour(size, Array.Empty<bool>());
        var bytes = new U8SampledContour(size, Array.Empty<byte>());
        var f32 = new F32SampledDistanceField(size, Array.Empty<float>());
        var f64 = new F64SampledDistanceField(size, Array.Empty<double>());
        var u8Distance = new U8SampledDistanceField(size, Array.Empty<byte>());

        Assert.Empty(boolean.InterceptsOnLine(rowPastInt32));
        Assert.Empty(bytes.InterceptsOnLine(rowPastInt32));
        Assert.Empty(f32.InterceptsOnLine(rowPastInt32));
        Assert.Empty(f64.InterceptsOnLine(rowPastInt32));
        Assert.Empty(u8Distance.InterceptsOnLine(rowPastInt32));
    }
}
