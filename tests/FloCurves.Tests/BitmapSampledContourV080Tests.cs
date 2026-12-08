using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class BitmapSampledContourV080Tests
{
    [Theory]
    [InlineData((int)ContourEdgeSide.Left, 7, 8, 7, 8, 7, 9)]
    [InlineData((int)ContourEdgeSide.Right, 7, 8, 8, 8, 8, 9)]
    [InlineData((int)ContourEdgeSide.Top, 7, 8, 7, 8, 8, 8)]
    [InlineData((int)ContourEdgeSide.Bottom, 7, 8, 7, 9, 8, 9)]
    public void EdgeOrientationAtCoordinateUsesThePinnedGridEndpoints(int side,
        int x, int y, int startX, int startY, int endX, int endY)
    {
        var size = new ContourSize(80, 80);
        var edge = ContourEdge.AtCoordinates((ContourEdgeSide)side, size, new ContourPosition(x, y));
        var endpoints = edge.ToContourCoords(size);

        Assert.Equal(new ContourPosition(startX, startY), endpoints.Start);
        Assert.Equal(new ContourPosition(endX, endY), endpoints.End);
    }

    [Fact]
    public void TracedEdgesExposeGridCoordinatesAndMidpointsWithoutRawEdgeConstruction()
    {
        var size = new ContourSize(1, 1);
        var contour = new U8SampledContour(size, [1]);
        var edges = ContourTracing.TraceContoursFromSamples(contour).Single().ToArray();
        var actual = edges.Take(edges.Length - 1).Select(edge =>
        {
            var coordinates = edge.ToContourCoords(size);
            var midpoint = edge.ToCoords(size);
            Assert.Equal(coordinates.Start.Y == coordinates.End.Y, edge.IsHorizontal);
            Assert.Equal(coordinates.Start.X == coordinates.End.X, edge.IsVertical);
            Assert.Equal((coordinates.Start.X + coordinates.End.X) / 2d, midpoint.X);
            Assert.Equal((coordinates.Start.Y + coordinates.End.Y) / 2d, midpoint.Y);
            return coordinates;
        }).OrderBy(edge => edge.Start.Y).ThenBy(edge => edge.Start.X).ThenBy(edge => edge.End.Y).ThenBy(edge => edge.End.X);

        var expected = new[]
        {
            (Start: new ContourPosition(1, 0), End: new ContourPosition(1, 1)),
            (Start: new ContourPosition(0, 1), End: new ContourPosition(1, 1)),
            (Start: new ContourPosition(1, 1), End: new ContourPosition(2, 1)),
            (Start: new ContourPosition(1, 1), End: new ContourPosition(1, 2))
        }.OrderBy(edge => edge.Start.Y).ThenBy(edge => edge.Start.X).ThenBy(edge => edge.End.Y).ThenBy(edge => edge.End.X);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void BooleanAndByteMasksExposeMatchingSpansAndPointQueries()
    {
        var size = new ContourSize(6, 2);
        var boolMask = new BoolSampledContour(size, new[]
        {
            false, true, true, false, true, false,
            true, true, false, false, true, true
        });
        var byteMask = new U8SampledContour(size, new byte[]
        {
            0, 7, 1, 0, 2, 0,
            1, 1, 0, 0, 4, 9
        });

        Assert.Equal(new[] { new FloCurves.V0_8_0.Geometry.Interval1D(1, 3), new FloCurves.V0_8_0.Geometry.Interval1D(4, 5) }, boolMask.InterceptsOnLine(0));
        Assert.Equal(boolMask.InterceptsOnLine(0), byteMask.InterceptsOnLine(0));
        Assert.Equal(boolMask.InterceptsOnLine(0), boolMask.InterceptsOnLine(-0.5d));
        Assert.Equal(new[] { new FloCurves.V0_8_0.Geometry.Interval1D(0, 2), new FloCurves.V0_8_0.Geometry.Interval1D(4, 6) }, byteMask.InterceptsOnLine(1));
        Assert.True(boolMask.PointIsInside(new ContourPosition(1, 0)));
        Assert.False(boolMask.PointIsInside(new ContourPosition(0, 0)));
        Assert.False(byteMask.PointIsInside(new ContourPosition(3, 1)));
        Assert.True(byteMask.PointIsInside(new ContourPosition(6, 0)));
    }

    [Fact]
    public void BitmapEdgeCellsAgreeBetweenBooleanAndNonzeroByteSamples()
    {
        var size = new ContourSize(4, 3);
        var boolean = new BoolSampledContour(size, new[]
        {
            false, true, true, false,
            true, true, false, false,
            false, true, true, true
        });
        var bytes = new U8SampledContour(size, boolean.Samples.Select(value => value ? (byte)255 : (byte)0));
        Assert.Equal(boolean.EdgeCellIterator(), bytes.EdgeCellIterator());
    }

    [Fact]
    public void CustomSampledContoursInheritRustDefaultRoundedInterceptsAndEdgeIterator()
    {
        var size = new ContourSize(3, 1);
        ISampledContour contour = new RawOnlyContour(size);

        Assert.Equal(
            new[] { new FloCurves.V0_8_0.Geometry.IndexRange1D(1, 3) },
            contour.RoundedInterceptsOnLine(0));

        var bitmap = new BoolSampledContour(size, [false, true, true]);
        Assert.Equal(bitmap.EdgeCellIterator(), contour.EdgeCellIterator());
    }

    [Fact]
    public void CustomColumnContoursInheritRustDefaultRoundedIntercepts()
    {
        IColumnSampledContour contour = new RawOnlyContour(new ContourSize(1, 4));

        Assert.Equal(
            new[] { new FloCurves.V0_8_0.Geometry.IndexRange1D(1, 3) },
            contour.RoundedInterceptsOnColumn(0));
    }

    [Fact]
    public void RoundedInterceptsPreserveNativeWidthIndicesAboveDoublePrecision()
    {
        if (nuint.Size < sizeof(ulong)) return;
        var start = nuint.Parse("9007199254740993");
        var end = start + 2;
        ISampledContour contour = new ExactRoundedContour(new ContourSize(end, 1), start, end);

        Assert.Equal(new[] { new FloCurves.V0_8_0.Geometry.IndexRange1D(start, end) },
            contour.RoundedInterceptsOnLine(0));
    }

    [Fact]
    public void BitmapSampleCountMismatchFailsWhenTheMissingSampleIsRead()
    {
        var size = new ContourSize(2, 2);
        var boolean = new BoolSampledContour(size, [true]);
        var bytes = new U8SampledContour(size, new byte[] { 1 });

        Assert.True(boolean.PointIsInside(new ContourPosition(0, 0)));
        Assert.True(bytes.PointIsInside(new ContourPosition(0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => boolean.PointIsInside(new ContourPosition(1, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => bytes.PointIsInside(new ContourPosition(1, 0)));
    }

    private sealed class RawOnlyContour(ContourSize size) : IColumnSampledContour
    {
        public ContourSize Size { get; } = size;

        public IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> InterceptsOnLine(double y)
            => y < Size.Height ? Spans : Array.Empty<FloCurves.V0_8_0.Geometry.Interval1D>();

        public IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> InterceptsOnColumn(double x)
            => x < Size.Width ? Spans : Array.Empty<FloCurves.V0_8_0.Geometry.Interval1D>();

        private static IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> Spans =>
        [
            new(0.2d, 1.2d),
            new(1.2d, 2.1d),
            new(3.2d, 3.3d)
        ];
    }

    private sealed class ExactRoundedContour(ContourSize size, nuint start, nuint end) : ISampledContour
    {
        public ContourSize Size { get; } = size;
        public IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> InterceptsOnLine(double y)
            => Array.Empty<FloCurves.V0_8_0.Geometry.Interval1D>();
        public IReadOnlyList<FloCurves.V0_8_0.Geometry.IndexRange1D> RoundedInterceptsOnLine(double y)
            => [new(start, end)];
    }
}

