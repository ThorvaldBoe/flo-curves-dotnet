using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class CircularDistanceFieldV080Tests
{
    [Fact]
    public void CircularDistanceFieldEqualityMatchesPinnedDerivedPartialEq()
    {
        var first = CircularDistanceField.WithRadius(5d).WithCenterOffset(0.25d, 0.5d);
        var equal = CircularDistanceField.WithRadius(5d).WithCenterOffset(0.25d, 0.5d);
        var differentCenter = CircularDistanceField.WithRadius(5d).WithCenterOffset(0.5d, 0.25d);
        var differentRadius = CircularDistanceField.WithRadius(6d).WithCenterOffset(0.25d, 0.5d);

        Assert.Equal(first, equal);
        Assert.True(first == equal);
        Assert.Equal(first.GetHashCode(), equal.GetHashCode());
        Assert.NotEqual(first, differentCenter);
        Assert.NotEqual(first, differentRadius);
        Assert.False(first == differentCenter);
        Assert.True(first != differentCenter);
    }

    [Fact]
    public void RadiusSetsCenteredGridAndSignedDistance()
    {
        var circle = CircularDistanceField.WithRadius(10d);

        Assert.Equal(new ContourSize(23, 23), circle.Size);
        Assert.Equal(-10d, circle.DistanceAtPoint(new ContourPosition(11, 11)));
        Assert.Equal(0d, circle.DistanceAtPoint(new ContourPosition(21, 11)));
        Assert.Equal(circle, circle.AsContour);
    }

    [Fact]
    public void RadiusThreeHundredHasNegativeCenterDistanceWithinSourceTolerance()
    {
        var circle = CircularDistanceField.WithRadius(300d);
        var centerDistance = circle.DistanceAtPoint(new ContourPosition(301, 301));

        Assert.True(centerDistance < 0d);
        Assert.True(Math.Abs(centerDistance + 300d) < 1d);
    }

    [Fact]
    public void RadiusDiameterPreservesNativeUnsignedWidthBeyondInt32()
    {
        var circle = CircularDistanceField.WithRadius(1_073_741_823d);
        var expectedDiameter = (nuint)2_147_483_649;

        Assert.Equal(expectedDiameter, circle.Size.Width);
        Assert.Equal(expectedDiameter, circle.Size.Height);
    }

    [Fact]
    public void CenterOffsetDiameterPreservesNativeUnsignedWidthBeyondInt32()
    {
        var circle = CircularDistanceField.WithRadius(1d).WithCenterOffset(1_073_741_822d, 0d);
        var expectedDiameter = (nuint)2_147_483_649;

        Assert.Equal(expectedDiameter, circle.Size.Width);
        Assert.Equal(expectedDiameter, circle.Size.Height);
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
        Assert.Equal(new[] { new IndexRange1D(2, 7) }, circle.RoundedInterceptsOnLine(3d));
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
    public void EvenAndOddCircleGridWidthsMatchSourceAssertions()
    {
        Assert.Equal((nuint)35, CircularDistanceField.WithRadius(16d).Size.Width);
        Assert.Equal((nuint)35, CircularDistanceField.WithRadius(16d)
            .WithCenterOffset(0.3d, 0.3d).Size.Width);
        Assert.Equal((nuint)33, CircularDistanceField.WithRadius(15d).Size.Width);
        Assert.Equal((nuint)33, CircularDistanceField.WithRadius(15d)
            .WithCenterOffset(0.3d, 0.4d).Size.Width);
    }

    [Fact]
    public void CenterOffsetGridUsesRustFloatMaxWhenOneCenterIsNan()
    {
        var nanX = CircularDistanceField.WithRadius(16d).WithCenterOffset(double.NaN, 0.4d);
        var nanY = CircularDistanceField.WithRadius(16d).WithCenterOffset(0.3d, double.NaN);

        Assert.Equal(new ContourSize(35, 35), nanX.Size);
        Assert.Equal(new ContourSize(35, 35), nanY.Size);
        Assert.True(double.IsNaN(nanX.CenterX));
        Assert.True(double.IsNaN(nanY.CenterY));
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
        AssertRasterMatchesRoundedSpans(circle);
    }

    [Fact]
    public void PinnedSampleTracingFitsTheRadiusThirtyCircle()
    {
        const double radius = 30d;
        var circle = CircularDistanceField.WithRadius(radius);
        var center = new Coord2(circle.CenterX + 1d, circle.CenterY + 1d);
        var paths = ContourTracing.TracePathsFromSamples<Coord2>(circle, 1.5d);

        AssertCircleTrace(paths, center, radius, maxError: 1.5d, maxSegments: null);
    }

    [Fact]
    public void PinnedInterceptTracingFitsTheRadiusThreeHundredCircleWithinThirtyTwoCurves()
    {
        const double radius = 300d;
        var circle = CircularDistanceField.WithRadius(radius);
        var center = new Coord2(circle.CenterX + 1d, circle.CenterY + 1d);
        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(circle, 0.05d);

        AssertCircleTrace(paths, center, radius, maxError: 0.1d, maxSegments: 32);
    }

    [Theory]
    [InlineData(30d, 12, 0.2d)]
    [InlineData(300d, 20, 0.2d)]
    public void PinnedDistanceFieldTracingPreservesCircleGeometry(double radius, int maxSegments, double maxError)
    {
        var circle = CircularDistanceField.WithRadius(radius);
        var center = new Coord2(circle.CenterX + 1d, circle.CenterY + 1d);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(circle, 0.1d);

        AssertCircleTrace(paths, center, radius, maxError, maxSegments);
    }

    [Fact]
    public void PinnedOffsetDistanceFieldTraceUsesFractionalCenter()
    {
        const double radius = 30d;
        const double offset = 0.3d;
        var circle = CircularDistanceField.WithRadius(radius).WithCenterOffset(offset, offset);
        var center = new Coord2(circle.CenterX + 1d, circle.CenterY + 1d);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(circle, 0.1d);

        AssertCircleTrace(paths, center, radius, maxError: 0.2d, maxSegments: null);
    }

    [Fact]
    public void PinnedRadiusAndOffsetSweepsMatchTheirRoundedSpanRasters()
    {
        for (var step = 0; step < 1000; step++)
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(step / 10d));

        for (var step = 0; step < 1000; step++)
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(step / 10d).WithCenterOffset(0.3d, 0.4d));

        for (var step = 0; step < 1000; step++)
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(step / 100d));

        for (var step = 0; step < 1000; step++)
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(step / 100d).WithCenterOffset(0.3d, 0.4d));

        for (var step = 10; step < 1000; step++)
        {
            var radius = step / 10d;
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(radius)
                .WithCenterOffset(Math.Abs(Math.Sin(radius * 0.1d)), Math.Abs(Math.Cos(radius * 0.3d))));
        }

        for (var step = 999; step >= 0; step--)
        {
            var radius = step / 100d;
            AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(radius)
                .WithCenterOffset(Math.Abs(Math.Sin(radius)), Math.Abs(Math.Cos(radius * 3d))));
        }
    }

    [Fact]
    public void PinnedUnusualFractionalOffsetsKeepTheirRasterEdgesConsistent()
    {
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(0.97d)
            .WithCenterOffset(0.8248857133384501d, 0.9733020710633487d));
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(2.5d).WithCenterOffset(0.3d, 0.4d));
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(4.5d).WithCenterOffset(0.3d, 0.4d));
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(16d).WithCenterOffset(0.3d, 0.3d));
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(16d).WithCenterOffset(0.3d, 0.4d));
        AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(15d).WithCenterOffset(0.3d, 0.4d));
    }

    [Fact]
    public void PinnedRadiusThirtyTwoOffsetUsesTheSourceRasterInput()
        => AssertRasterMatchesRoundedSpans(
            CircularDistanceField.WithRadius(32d).WithCenterOffset(0.1d, 0.2d));

    [Fact]
    public void PinnedLargeCircleMatchesItsRoundedSpanRaster()
        => AssertRasterMatchesRoundedSpans(CircularDistanceField.WithRadius(2345.1234d));

    private static void AssertCircleTrace(IReadOnlyList<BezierPath<Coord2>> paths, Coord2 center, double radius,
        double maxError, int? maxSegments)
    {
        var path = Assert.Single(paths);
        var curves = path.ToCurves().ToArray();
        Assert.NotEmpty(curves);
        if (maxSegments is not null) Assert.True(curves.Length < maxSegments.Value, $"Trace used {curves.Length} curves.");

        var observedError = 0d;
        foreach (var curve in curves)
        for (var step = 0; step < 100; step++)
            observedError = Math.Max(observedError,
                Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(center) - radius));
        Assert.True(observedError <= maxError, $"Maximum radial error {observedError} exceeds {maxError}.");
    }

    private static void AssertRasterMatchesRoundedSpans(CircularDistanceField circle)
    {
        var width = checked((int)circle.Size.Width);
        var height = checked((int)circle.Size.Height);
        var bitmap = new bool[checked(width * height)];
        var emptyRows = 0;
        for (var y = 0; y < height; y++)
        {
            var spans = circle.RoundedInterceptsOnLine(y);
            if (spans.Count == 0) emptyRows++;
            for (var index = 0; index < spans.Count; index++)
            {
                Assert.InRange(spans[index].Start, 0d, (double)circle.Size.Width);
                Assert.InRange(spans[index].End, spans[index].Start, (double)circle.Size.Width);
                if (index > 0) Assert.True(spans[index - 1].End < spans[index].Start);
                for (var x = (int)spans[index].Start; x < (int)spans[index].End; x++)
                    bitmap[checked(x + y * width)] = true;
            }
        }

        Assert.True(emptyRows < 8, $"Circle has {emptyRows} empty scanlines; pinned Rust allows fewer than 8.");
        var rasterized = new BoolSampledContour(circle.Size, bitmap);
        Assert.Equal(rasterized.EdgeCellIterator(), circle.EdgeCellIterator());
    }
}
