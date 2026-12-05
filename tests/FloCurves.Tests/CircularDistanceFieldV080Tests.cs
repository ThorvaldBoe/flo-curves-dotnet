using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class CircularDistanceFieldV080Tests
{
    [Fact]
    public void RadiusSetsCenteredGridAndSignedDistance()
    {
        var circle = CircularDistanceField.WithRadius(10d);

        Assert.Equal(new ContourSize(23, 23), circle.Size);
        Assert.Equal(-10d, circle.DistanceAtPoint(new ContourPosition(11, 11)));
        Assert.Equal(0d, circle.DistanceAtPoint(new ContourPosition(21, 11)));
        Assert.Same(circle, circle.AsContour);
    }

    [Fact]
    public void NegativeRadiusIsClampedAndZeroCircleHasEmptySpans()
    {
        var circle = CircularDistanceField.WithRadius(-2d);

        Assert.Equal(0d, circle.Radius);
        Assert.Equal(new ContourSize(3, 3), circle.Size);
        Assert.Empty(circle.InterceptsOnLine(0d));
        Assert.Empty(circle.InterceptsOnColumn(0d));
        Assert.Equal(2d, circle.DistanceAtPoint(new ContourPosition(1, 3)));
    }

    [Fact]
    public void RowAndColumnSpansAreAnalyticAndRoundedUp()
    {
        var circle = CircularDistanceField.WithRadius(2.5d);

        var expectedSpan = new Interval1D(4d - Math.Sqrt(5.25d), 4d + Math.Sqrt(5.25d));
        Assert.Equal(new[] { expectedSpan }, circle.InterceptsOnLine(3d));
        Assert.Equal(new[] { expectedSpan }, circle.InterceptsOnColumn(3d));
        Assert.Equal(new[] { new Interval1D(2d, 7d) }, circle.RoundedInterceptsOnLine(3d));
        Assert.Empty(circle.InterceptsOnLine(0d));
    }

    [Fact]
    public void CenterOffsetPreservesRadiusAndUsesLargerCenterForGridSize()
    {
        var circle = CircularDistanceField.WithRadius(16d).WithCenterOffset(0.3d, 0.4d);

        Assert.Equal(new ContourSize(35, 35), circle.Size);
        Assert.Equal(16d, circle.Radius);
        Assert.Equal(17.3d, circle.CenterX, 12);
        Assert.Equal(17.4d, circle.CenterY, 12);
        Assert.True(circle.DistanceAtPoint(new ContourPosition(17, 17)) < 0d);
    }

    [Fact]
    public void CenteredAtPositionReturnsIntegerOriginAndFractionalOffset()
    {
        var result = CircularDistanceField.CenteredAtPosition(40.25d, 50.75d, 3.2d);

        Assert.NotNull(result);
        Assert.Equal(new ContourPosition(34, 44), result.Value.Position);
        Assert.Equal(3.2d, result.Value.Field.Radius);
        Assert.Equal(5.25d, result.Value.Field.CenterX, 12);
        Assert.Equal(5.75d, result.Value.Field.CenterY, 12);
        Assert.Null(CircularDistanceField.CenteredAtPosition(4d, 20d, 3.2d));
        Assert.Null(CircularDistanceField.CenteredAtPosition(20d, 20d, 0d));
    }

    [Theory]
    [InlineData(0d, 0d)]
    [InlineData(0.4d, 0.3d)]
    [InlineData(8.5d, 0.3d)]
    [InlineData(16.1d, 0.3d)]
    public void ScannedEdgesMatchTheRoundedSpanRaster(double radius, double offset)
    {
        var circle = CircularDistanceField.WithRadius(radius).WithCenterOffset(offset, offset / 2d);
        var bitmap = new bool[circle.Size.Width * circle.Size.Height];
        for (var y = 0; y < circle.Size.Height; y++)
        {
            foreach (var span in circle.RoundedInterceptsOnLine(y))
            for (var x = (int)span.Start; x < (int)span.End; x++)
                bitmap[x + y * circle.Size.Width] = true;
        }

        var rasterized = new BoolSampledContour(circle.Size, bitmap);
        Assert.Equal(rasterized.EdgeCellIterator(), circle.EdgeCellIterator());
    }
}
