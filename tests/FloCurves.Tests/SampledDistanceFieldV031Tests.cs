using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class SampledDistanceFieldV031Tests
{
    [Fact]
    public void TypedDistanceFieldsExposeDistancesAndTheirOwnContourViews()
    {
        var f32 = new F32SampledDistanceField(new(3, 1), [-1f, 0f, -2f]);
        var f64 = new F64SampledDistanceField(new(3, 1), [-1d, 0d, -2d]);
        var u8 = new U8SampledDistanceField(new(3, 1), [126, 127, 0]);

        Assert.Same(f32, f32.AsContour);
        Assert.Same(f64, f64.AsContour);
        Assert.Same(u8, u8.AsContour);
        Assert.Equal(-2d, f32.DistanceAtPoint(new ContourPosition(2, 0)));
        Assert.Equal(-2d, f64.DistanceAtPoint(new ContourPosition(2, 0)));
        Assert.Equal(-127d, u8.DistanceAtPoint(new ContourPosition(2, 0)));
        var expected = new[] { new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(0d, 1d), new(2d, 3d) };
        Assert.Equal(expected, f32.InterceptsOnLine(0d));
        Assert.Equal(expected, f64.InterceptsOnLine(0d));
        Assert.Equal(expected, u8.InterceptsOnLine(0d));
    }

    [Fact]
    public void GenericDistanceFieldAdapterUsesNegativeValuesAsInside()
    {
        var source = new TestDistanceField();
        var contour = new ContourFromDistanceField<TestDistanceField>(source);

        Assert.Same(source, contour.DistanceField);
        Assert.Equal(new[] { new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(0d, 2d) }, contour.InterceptsOnLine(0d));
        Assert.Empty(contour.InterceptsOnLine(1d));
    }

    private sealed class TestDistanceField : ISampledSignedDistanceField
    {
        public ContourSize FieldSize => new(4, 1);
        public double DistanceAtPoint(ContourPosition position)
            => position.Y == 0 && position.X < 2 ? -1d : 1d;
    }
}
