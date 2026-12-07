using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class BitmapSampledContourV080Tests
{
    [Theory]
    [InlineData(ContourEdgeSide.Left, 0, 7, 8, 7, 9)]
    [InlineData(ContourEdgeSide.Right, 2, 8, 8, 8, 9)]
    [InlineData(ContourEdgeSide.Top, 1, 7, 8, 8, 8)]
    [InlineData(ContourEdgeSide.Bottom, 3, 7, 9, 8, 9)]
    public void EncodedEdgesRoundTripToExpectedGridCoordinates(ContourEdgeSide side, int edgeValue, int x, int y, int endX, int endY)
    {
        var size = new ContourSize(80, 80);
        var edge = ContourEdge.AtCoordinates(side, size, new ContourPosition(7, 8));
        Assert.Equal(edgeValue % 2 == 1, edge.IsHorizontal);
        Assert.Equal(edgeValue % 2 == 0, edge.IsVertical);
        Assert.Equal((new ContourPosition(x, y), new ContourPosition(endX, endY)), edge.ToContourCoords(size));
        var midpoint = edge.ToCoords(size);
        Assert.Equal((x + endX) / 2d, midpoint.X);
        Assert.Equal((y + endY) / 2d, midpoint.Y);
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
}

