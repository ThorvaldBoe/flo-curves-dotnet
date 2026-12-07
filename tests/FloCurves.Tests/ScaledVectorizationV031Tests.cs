using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class ScaledVectorizationV031Tests
{
    [Fact]
    public void ScaledContourAppliesFractionalOffsetsToTheMatchingSourceScanline()
    {
        var source = new GridContour();
        var scaled = new ScaledContour<GridContour>(source, 2d, (0.5d, 0.25d));

        Assert.Same(source, scaled.SourceContour);
        Assert.Equal(new ContourSize(7, 7), scaled.Size);
        Assert.Equal(new[] { new Interval1D(2.5d, 4.5d) }, scaled.InterceptsOnLine(2.25d));
    }

    [Fact]
    public void ColumnScaledContourTransformsBothQueryAxes()
    {
        var scaled = new ScaledColumnContour<GridContour>(new GridContour(), 2d, (0.5d, 0.25d));

        Assert.Equal(new[] { new Interval1D(2.5d, 4.5d) }, scaled.InterceptsOnLine(2.25d));
        Assert.Equal(new[] { new Interval1D(2.25d, 4.25d) }, scaled.InterceptsOnColumn(2.5d));
    }

    [Fact]
    public void ScaledDistanceFieldsInterpolateAndScaleSignedDistances()
    {
        var source = new F64SampledDistanceField(new(2, 2), [-1d, 1d, -1d, 1d]);
        var scaled = new ScaledDistanceField<F64SampledDistanceField>(source, 2d, (0.5d, 0.25d));

        Assert.Same(source, scaled.SourceDistanceField);
        Assert.Equal(new ContourSize(5, 5), scaled.Size);
        Assert.Equal(-1d, scaled.DistanceAtPoint(new ContourPosition(1, 2)), precision: 12);
        Assert.Equal(new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(0.5d, 2.5d),
            Assert.Single(scaled.InterceptsOnLine(0.25d)));
    }

    [Fact]
    public void ColumnScaledDistanceFieldSupportsScaledColumnQueries()
    {
        var source = CircularDistanceField.WithRadius(1d);
        var scaled = new ColumnScaledDistanceField<CircularDistanceField>(source, 2d, (0.5d, 0.25d));

        Assert.Equal(new ContourSize(11, 11), scaled.Size);
        Assert.True(scaled.DistanceAtPoint(new ContourPosition(5, 5)) < 0d);
        Assert.Single(scaled.InterceptsOnColumn(5d));
    }

    [Fact]
    public void ScaledBrushesReturnScaledVersionedDaubs()
    {
        var rowBrush = ScaledBrush<F64SampledDistanceField>.FromDistanceField(
            new F64SampledDistanceField(new(2, 2), [-1d, -1d, -1d, -1d]));
        var rowDaub = Assert.NotNull(rowBrush.CreateDaub(20d, 30d, 5d));
        Assert.Equal(new ContourPosition(16, 26), rowDaub.Position);
        Assert.Equal(new ContourSize(6, 6), rowDaub.Daub.Size);

        var columnBrush = ColumnScaledBrush<CircularDistanceField>.FromDistanceField(CircularDistanceField.WithRadius(2d));
        var columnDaub = Assert.NotNull(columnBrush.CreateDaub(20d, 30d, 3d));
        Assert.Equal(new ContourPosition(17, 27), columnDaub.Position);
        Assert.Equal(new ContourSize(4, 4), columnDaub.Daub.Size);
    }

    private sealed class GridContour : IColumnSampledContour
    {
        public ContourSize Size => new(3, 3);
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
            => Math.Floor(y) == 1d ? [new Interval1D(1d, 2d)] : [];
        public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
            => Math.Floor(x) == 1d ? [new Interval1D(1d, 2d)] : [];
    }
}
