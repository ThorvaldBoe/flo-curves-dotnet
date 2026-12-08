using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class ContourFromDistanceFieldV080Tests
{
    [Fact]
    public void ArbitrarySignedDistanceFieldProducesInsideSpans()
    {
        var field = new TestDistanceField(new ContourSize(6, 2), new[]
        {
            1d, -1d, -2d, 1d, -1d, 1d,
            1d, 1d, 1d, 1d, 1d, 1d
        });

        var contour = new ContourFromDistanceField<TestDistanceField>(field);

        Assert.Equal(new[] { new Interval1D(1d, 3d), new Interval1D(4d, 5d) }, contour.InterceptsOnLine(0d));
        Assert.Empty(contour.InterceptsOnLine(1d));
        Assert.Empty(contour.InterceptsOnLine(2d));
    }

    [Fact]
    public void AdapterObservesUpdatesThroughAReferenceTypeDistanceField()
    {
        var samples = new[] { 1d, 1d, 1d, 1d, 1d };
        var field = new TestDistanceField(new ContourSize(5, 1), samples);
        var contour = new ContourFromDistanceField<TestDistanceField>(field);

        Assert.Empty(contour.InterceptsOnLine(0d));

        samples[1] = -1d;
        samples[2] = -1d;
        samples[4] = -1d;

        Assert.Equal(new[] { new Interval1D(1d, 3d), new Interval1D(4d, 5d) },
            contour.InterceptsOnLine(0d));
    }
    [Fact]
    public void AdapterClampsNegativeAndNanRowsLikeRustFloatToUnsignedCast()
    {
        var field = new TestDistanceField(new ContourSize(3, 1), new[] { 1d, -1d, 1d });
        var contour = new ContourFromDistanceField<TestDistanceField>(field);

        Assert.Equal(contour.InterceptsOnLine(0d), contour.InterceptsOnLine(-0.25d));
        Assert.Equal(contour.InterceptsOnLine(0d), contour.InterceptsOnLine(double.NaN));
    }

    [Fact]
    public void AdapterQueriesCustomFieldsAtRowsPastDeclaredHeight()
    {
        var contour = new ContourFromDistanceField<AlwaysInsideDistanceField>(new(new ContourSize(2, 1)));

        Assert.Equal(new[] { new Interval1D(0d, 2d) }, contour.InterceptsOnLine(1d));
    }

    private sealed class TestDistanceField(ContourSize size, double[] samples) : ISampledSignedDistanceField
    {
        public ContourSize FieldSize { get; } = size;
        public double DistanceAtPoint(ContourPosition position)
            => position.X >= 0 && position.Y >= 0 && position.X < FieldSize.Width && position.Y < FieldSize.Height
                ? samples[position.X + position.Y * FieldSize.Width]
                : double.MaxValue;
    }

    private sealed class AlwaysInsideDistanceField(ContourSize size) : ISampledSignedDistanceField
    {
        public ContourSize FieldSize { get; } = size;
        public double DistanceAtPoint(ContourPosition position) => -1d;
    }
}
