using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class DistanceFieldFactoryV080Tests
{
    [Fact]
    public void FunctionSamplingUsesRowMajorIntegerCoordinates()
    {
        var calls = new List<(double X, double Y)>();
        var field = DistanceFieldFactory.CreateDistanceField((x, y) =>
        {
            calls.Add((x, y));
            return y * 10d + x - 1d;
        }, new ContourSize(3, 2));

        Assert.Equal(new[] { (0d, 0d), (1d, 0d), (2d, 0d), (0d, 1d), (1d, 1d), (2d, 1d) }, calls);
        Assert.Equal(new[] { -1d, 0d, 1d, 9d, 10d, 11d }, field.Samples);
        Assert.Equal(-1d, field.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(double.MaxValue, field.DistanceAtPoint(new ContourPosition(3, 0)));
    }

    [Fact]
    public void ZeroDistanceSamplesAreOutsideInTheGenericSignedFieldContourAdapter()
    {
        var field = new F64SampledDistanceField(new ContourSize(5, 2), new[]
        {
            1d, 0d, -1d, -2d, 2d,
            -1d, -1d, 0d, 1d, -1d
        });

        Assert.Same(field, field.AsContour);
        Assert.Equal(new ContourSize(5, 2), field.FieldSize);
        Assert.Equal(new[] { new Interval1D(2d, 4d) }, field.InterceptsOnLine(0d));
        Assert.Equal(new[] { new Interval1D(0d, 2d), new Interval1D(4d, 5d) }, field.InterceptsOnLine(1d));
        Assert.False(field.PointIsInside(new ContourPosition(1, 0)));
        Assert.True(field.PointIsInside(new ContourPosition(2, 0)));
        Assert.Empty(field.InterceptsOnLine(2d));
    }

    [Fact]
    public void EmptyWidthDoesNotEvaluateTheSamplingFunction()
    {
        var field = DistanceFieldFactory.CreateDistanceField((_, _) => throw new InvalidOperationException(), new ContourSize(0, 4));
        Assert.Empty(field.Samples);
        Assert.Equal(new ContourSize(0, 4), field.Size);
    }

    [Fact]
    public void SampleCountMismatchFailsWhenTheMissingSampleIsRead()
    {
        var f64 = new F64SampledDistanceField(new ContourSize(2, 2), new[] { 1d });
        var f32 = new F32SampledDistanceField(new ContourSize(2, 2), new[] { 1f });
        var u8 = new U8SampledDistanceField(new ContourSize(2, 2), new byte[] { 128 });

        Assert.Equal(1d, f64.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(1d, f32.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(1d, u8.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => f64.DistanceAtPoint(new ContourPosition(1, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => f32.DistanceAtPoint(new ContourPosition(1, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => u8.DistanceAtPoint(new ContourPosition(1, 0)));
    }
}
