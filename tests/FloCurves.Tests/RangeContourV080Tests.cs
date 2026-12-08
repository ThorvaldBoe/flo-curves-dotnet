using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

using FloCurves.Supplemental.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class RangeContourV080Tests
{
    [Fact]
    public void AddBasicContourMergesSpansWithFractionalOffsets()
    {
        var contour = new RangeContour();
        contour.AddContour(new RectSpanContour(new(64, 64), new(0d, 64d)), (32d, 32d));

        Assert.Equal(new[] { new Interval1D(32d, 96d) }, contour.InterceptsOnLine(48d));
        Assert.Empty(contour.InterceptsOnLine(16d));
        Assert.Empty(contour.InterceptsOnLine(96d));
    }

    [Fact]
    public void AddNonOverlappingContoursPreservesSeparateSpans()
    {
        var contour = new RangeContour();
        contour.AddContour(Rect(64d), (32d, 32d));
        contour.AddContour(Rect(64d), (128d, 32d));

        Assert.Equal(new[] { new Interval1D(32d, 96d), new Interval1D(128d, 192d) }, contour.InterceptsOnLine(48d));
        Assert.Empty(contour.InterceptsOnLine(16d));
        Assert.Empty(contour.InterceptsOnLine(96d));
    }

    [Theory]
    [InlineData(32d, 128d, 80d)]
    [InlineData(32d, 80d, 128d)]
    [InlineData(80d, 32d, 128d)]
    public void OverlappingContourOrdersMergeIntoOneSpan(double firstX, double secondX, double thirdX)
    {
        var contour = new RangeContour();
        contour.AddContour(Rect(64d), (firstX, 32d));
        contour.AddContour(Rect(64d), (secondX, 32d));
        contour.AddContour(Rect(64d), (thirdX, 32d));

        Assert.Equal(new[] { new Interval1D(32d, 192d) }, contour.InterceptsOnLine(48d));
        Assert.Empty(contour.InterceptsOnLine(16d));
        Assert.Empty(contour.InterceptsOnLine(96d));
    }

    [Fact]
    public void PartialOverlapLeavesTheUnconnectedSpanSeparate()
    {
        var contour = new RangeContour();
        contour.AddContour(Rect(64d), (32d, 32d));
        contour.AddContour(Rect(64d), (128d, 32d));
        contour.AddContour(Rect(32d), (80d, 32d));

        Assert.Equal(new[] { new Interval1D(32d, 112d), new Interval1D(128d, 192d) }, contour.InterceptsOnLine(48d));
    }

    [Fact]
    public void IncomingSpanCanJoinTheLeftAndRightOfAnExistingSpan()
    {
        var contour = new RangeContour();
        contour.AddContour(Rect(32d), (80d, 32d));
        contour.AddContour(Rect(64d), (32d, 32d));
        contour.AddContour(Rect(64d), (128d, 32d));

        Assert.Equal(new[] { new Interval1D(32d, 112d), new Interval1D(128d, 192d) }, contour.InterceptsOnLine(48d));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TotalOverlapKeepsTheUnion(bool largerFirst)
    {
        var contour = new RangeContour();
        if (largerFirst)
        {
            contour.AddContour(Rect(64d), (32d, 32d));
            contour.AddContour(Rect(128d), (0d, 0d));
        }
        else
        {
            contour.AddContour(Rect(128d), (0d, 0d));
            contour.AddContour(Rect(64d), (32d, 32d));
        }

        Assert.Equal(new[] { new Interval1D(0d, 128d) }, contour.InterceptsOnLine(48d));
        Assert.Equal(new[] { new Interval1D(0d, 128d) }, contour.InterceptsOnLine(16d));
        Assert.Empty(contour.InterceptsOnLine(128d));
    }

    [Fact]
    public void FractionalOffsetUsesFlooredYAndKeepsFractionalX()
    {
        var contour = new RangeContour();
        contour.AddContour(new RectSpanContour(new(4, 2), new(1.25d, 3d)), (2.5d, 1.75d));

        Assert.Equal(new ContourSize(6, 4), contour.Size);
        Assert.Equal(new[] { new Interval1D(3.75d, 5.5d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(3.75d, 5.5d) }, contour.InterceptsOnLine(2d));
    }

    [Fact]
    public void NanLineCoordinatesUseRustFloatToIntegerConversion()
    {
        var contour = new RangeContour();
        contour.AddContour(new RectSpanContour(new(1, 1), new(0d, 1d)), (0d, 0d));

        Assert.Equal(contour.InterceptsOnLine(0d), contour.InterceptsOnLine(double.NaN));
        Assert.Empty(contour.InterceptsOnLine(double.NegativeInfinity));
        Assert.Empty(contour.InterceptsOnLine(double.PositiveInfinity));
    }

    [Fact]
    public void ColumnRangeContourCopiesAndAddsBothScanDirections()
    {
        var bitmap = new ColumnBitmapContour(new(3, 2), [true, true, false, false, true, true]);
        var copied = ColumnRangeContour.FromContour(bitmap);

        Assert.Equal(new[] { new Interval1D(0d, 2d) }, copied.InterceptsOnLine(0d));
        Assert.Equal(new[] { new Interval1D(1d, 3d) }, copied.InterceptsOnLine(1d));
        Assert.Equal(bitmap.EdgeCellIterator(), copied.EdgeCellIterator());
        Assert.Equal(new[] { new Interval1D(0d, 1d) }, copied.InterceptsOnColumn(0d));
        Assert.Equal(new[] { new Interval1D(0d, 2d) }, copied.InterceptsOnColumn(1d));
        Assert.Equal(new[] { new Interval1D(1d, 2d) }, copied.InterceptsOnColumn(2d));

        var shifted = new ColumnRangeContour();
        shifted.AddContour(bitmap, (1d, 1d));
        Assert.Equal(new ContourSize(4, 3), shifted.Size);
        Assert.Equal(new[] { new Interval1D(1d, 3d) }, shifted.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(1d, 3d) }, shifted.InterceptsOnColumn(2d));
    }

    private static RectSpanContour Rect(double width)
    {
        var size = checked((nuint)(int)width);
        return new RectSpanContour(new ContourSize(size, size), new(0d, width));
    }

    private sealed class RectSpanContour(ContourSize size, Interval1D span) : ISampledContour
    {
        public ContourSize Size => size;
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => [span];
        public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => [span];
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => throw new NotSupportedException();
    }

    private sealed class ColumnBitmapContour : IColumnSampledContour
    {
        private readonly bool[] pixels;
        public ColumnBitmapContour(ContourSize size, bool[] pixels) { Size = size; this.pixels = pixels; }
        public ContourSize Size { get; }
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        {
            var row = (int)Math.Floor(y);
            if (row < 0 || (nuint)row >= Size.Height) return [];
            var width = checked((int)Size.Width);
            return Spans(width, x => pixels[checked(x + row * width)]);
        }
        public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
        {
            var column = (int)Math.Floor(x);
            if (column < 0 || (nuint)column >= Size.Width) return [];
            var height = checked((int)Size.Height);
            var width = checked((int)Size.Width);
            return Spans(height, y => pixels[checked(column + y * width)]);
        }
        public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
        public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => InterceptsOnColumn(x);
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
        private static IReadOnlyList<Interval1D> Spans(int length, Func<int, bool> isInside)
        {
            var result = new List<Interval1D>();
            var start = -1;
            for (var index = 0; index <= length; index++)
            {
                var inside = index < length && isInside(index);
                if (inside && start < 0) start = index;
                else if (!inside && start >= 0) { result.Add(new(start, index)); start = -1; }
            }
            return result;
        }
    }
}
