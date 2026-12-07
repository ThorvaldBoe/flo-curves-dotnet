using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class SampledValueEqualityV080Tests
{
    [Fact]
    public void BitmapContoursCompareSizeAndSampleContents()
    {
        var boolContour = new BoolSampledContour(new ContourSize(2, 2), [true, false, false, true]);
        var equalBoolContour = new BoolSampledContour(new ContourSize(2, 2), [true, false, false, true]);
        var differentBoolContour = new BoolSampledContour(new ContourSize(2, 2), [true, false, true, false]);
        var byteContour = new U8SampledContour(new ContourSize(2, 2), [1, 0, 0, 1]);
        var equalByteContour = new U8SampledContour(new ContourSize(2, 2), [1, 0, 0, 1]);

        Assert.Equal(boolContour, equalBoolContour);
        Assert.Equal(boolContour.GetHashCode(), equalBoolContour.GetHashCode());
        Assert.NotEqual(boolContour, differentBoolContour);
        Assert.Equal(byteContour, equalByteContour);
        Assert.Equal(byteContour.GetHashCode(), equalByteContour.GetHashCode());
        equalByteContour.Samples[0] = 2;
        Assert.NotEqual(byteContour, equalByteContour);
    }

    [Fact]
    public void F32DistanceFieldsUseElementwiseIeeeEquality()
    {
        var field = new F32SampledDistanceField(new ContourSize(2, 1), [1f, -2f]);
        var equal = new F32SampledDistanceField(new ContourSize(2, 1), [1f, -2f]);
        var different = new F32SampledDistanceField(new ContourSize(2, 1), [1f, -3f]);
        var nan = new F32SampledDistanceField(new ContourSize(1, 1), [float.NaN]);
        var nanCopy = new F32SampledDistanceField(new ContourSize(1, 1), [float.NaN]);

        Assert.Equal(field, equal);
        Assert.Equal(field.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(field, different);
        Assert.NotEqual(nan, nanCopy);

        var fieldView = new ContourFromDistanceField<F32SampledDistanceField>(field);
        var equalView = new ContourFromDistanceField<F32SampledDistanceField>(equal);
        var differentView = new ContourFromDistanceField<F32SampledDistanceField>(different);
        Assert.Equal(fieldView, equalView);
        Assert.True(fieldView == equalView);
        Assert.NotEqual(fieldView, differentView);
    }

    [Fact]
    public void F64DistanceFieldsUseElementwiseIeeeEquality()
    {
        var field = new F64SampledDistanceField(new ContourSize(2, 1), [1d, -2d]);
        var equal = new F64SampledDistanceField(new ContourSize(2, 1), [1d, -2d]);
        var different = new F64SampledDistanceField(new ContourSize(2, 1), [1d, -3d]);
        var nan = new F64SampledDistanceField(new ContourSize(1, 1), [double.NaN]);
        var nanCopy = new F64SampledDistanceField(new ContourSize(1, 1), [double.NaN]);

        Assert.Equal(field, equal);
        Assert.Equal(field.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(field, different);
        Assert.NotEqual(nan, nanCopy);
    }

    [Fact]
    public void U8DistanceFieldsCompareSizeAndSampleContents()
    {
        var field = new U8SampledDistanceField(new ContourSize(2, 1), [0, 255]);
        var equal = new U8SampledDistanceField(new ContourSize(2, 1), [0, 255]);
        var different = new U8SampledDistanceField(new ContourSize(2, 1), [0, 254]);

        Assert.Equal(field, equal);
        Assert.Equal(field.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(field, different);
    }
}
