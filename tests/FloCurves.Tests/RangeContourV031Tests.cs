using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public sealed class RangeContourV031Tests
{
    [Fact]
    public void AddContourPreservesFractionalHorizontalOffsetsAndFlooredRows()
    {
        var contour = new RangeContour();
        contour.AddContour(new RowContour(new(4, 2), [new(1.25d, 3d), new(0.5d, 2.5d)]), (2.5d, 1.75d));

        Assert.Equal(new ContourSize(6, 4), contour.Size);
        Assert.Equal(new[] { new Interval1D(3.75d, 5.5d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(3d, 5d) }, contour.InterceptsOnLine(2d));
        Assert.Null(contour.GetIntercepts(0));
    }

    [Fact]
    public void FromContourCopiesRowsAndProducesEdgeCells()
    {
        var source = new RowContour(new(4, 3), [new(1d, 3d), new(1d, 3d), new(0d, 4d)]);
        var copied = RangeContour.FromContour(source);

        Assert.Equal(new ContourSize(3, 3), copied.Size);
        Assert.Equal(source.InterceptsOnLine(1d), copied.InterceptsOnLine(1d));
        Assert.NotEmpty(copied.EdgeCellIterator());
    }

    [Fact]
    public void ColumnRangeContourStoresBothScanDirections()
    {
        var source = new ColumnContour(new(3, 2), [new(0d, 2d), new(1d, 3d)], [new(0d, 1d), new(0d, 2d), new(1d, 2d)]);
        var copied = ColumnRangeContour.FromContour(source);

        Assert.Equal(new[] { new Interval1D(1d, 3d) }, copied.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(0d, 2d) }, copied.InterceptsOnColumn(1d));

        var shifted = new ColumnRangeContour();
        shifted.AddContour(source, (1d, 1d));
        Assert.Equal(new ContourSize(4, 3), shifted.Size);
        Assert.Equal(new[] { new Interval1D(1d, 3d) }, shifted.InterceptsOnColumn(2d));
    }

    [Fact]
    public void BitmapContoursAndEncodedEdgesKeepTheVersionedSampleCoordinates()
    {
        ISampledContour boolean = new BoolSampledContour(new(2, 2), [true, false, false, true]);
        ISampledContour bytes = new U8SampledContour(new(2, 2), [1, 0, 0, 9]);

        Assert.Equal(new[] { new Interval1D(0d, 1d) }, boolean.InterceptsOnLine(0d));
        Assert.Equal(new[] { new Interval1D(1d, 2d) }, bytes.InterceptsOnLine(1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ContourPosition(-1, 0));

        var horizontal = ContourEdge.AtCoordinates(ContourEdgeSide.Top, new(2, 2), new(1, 1));
        Assert.True(horizontal.IsHorizontal);
        Assert.Equal((new ContourPosition(1, 1), new ContourPosition(2, 1)), horizontal.ToContourCoords(new(2, 2)));
        Assert.Equal(new Coord2(1.5d, 1d), horizontal.ToCoords(new(2, 2)));
    }

    [Fact]
    public void RoundedInterceptsSaturateNegativeCoordinatesLikeRustUnsignedCasts()
    {
        var contour = new RowContour(new(2, 1), [new(-1.5d, 1.2d)]);

        Assert.Equal(new[] { new Interval1D(0d, 2d) }, ((ISampledContour)contour).RoundedInterceptsOnLine(0d));
    }

    private sealed class RowContour(ContourSize size, IReadOnlyList<Interval1D> spans) : ISampledContour
    {
        public ContourSize Size => size;
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
            => (int)Math.Floor(y) is >= 0 and < 2 ? [spans[(int)Math.Floor(y)]] : [];
    }

    private sealed class ColumnContour(
        ContourSize size,
        IReadOnlyList<Interval1D> rows,
        IReadOnlyList<Interval1D> columns) : IColumnSampledContour
    {
        public ContourSize Size => size;
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
            => (int)Math.Floor(y) is >= 0 and < 2 ? [rows[(int)Math.Floor(y)]] : [];
        public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
            => (int)Math.Floor(x) is >= 0 and < 3 ? [columns[(int)Math.Floor(x)]] : [];
    }

    [Fact]
    public void RoundedRowAndColumnSpansPreserveCoordinatesBeyondInt32()
    {
        const double first = 2147483648d;
        var contour = new ColumnContour(new(1, 1), [new(first, first + 1d)], [new(first, first + 1d)]);

        Assert.Equal(new[] { new Interval1D(first, first + 1d) },
            ((ISampledContour)contour).RoundedInterceptsOnLine(0d));
        Assert.Equal(new[] { new Interval1D(first, first + 1d) },
            ((IColumnSampledContour)contour).RoundedInterceptsOnColumn(0d));
    }}
