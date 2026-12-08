using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class DaubBrushDistanceFieldV080Tests
{
    [Fact]
    public void CloneCopiesDaubsThroughTheCallerCloneOperation()
    {
        var brush = CircularDistanceField.WithRadius(4d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(
        [
            (brush, new ContourPosition(1, 1)),
            (brush, new ContourPosition(7, 3))
        ]);
        var clonedDaubCount = 0;

        var clone = field.Clone(daub =>
        {
            clonedDaubCount++;
            return daub;
        });

        Assert.NotSame(field, clone);
        Assert.Equal(2, clonedDaubCount);
        Assert.Equal(field.Size, clone.Size);
        Assert.Equal(field.DistanceAtPoint(new ContourPosition(3, 3)), clone.DistanceAtPoint(new ContourPosition(3, 3)));
        Assert.Equal(field.InterceptsOnLine(3d), clone.InterceptsOnLine(3d));
        Assert.Equal(field.InterceptsOnColumn(3d), clone.InterceptsOnColumn(3d));
    }

    [Fact]
    public void EmptyDaubSetHasEmptyBoundsAndNoFiniteDistances()
    {
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([]);

        Assert.Equal(new ContourSize(0, 0), field.Size);
        Assert.Equal(double.MaxValue, field.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Empty(field.InterceptsOnLine(0d));
        Assert.Empty(field.InterceptsOnColumn(0d));
        Assert.Same(field, field.AsContour);
    }

    [Fact]
    public void BoundsIncludeEachPlacedDaubAndUncoveredSamplesRemainOutside()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(
        [
            (brush, new ContourPosition(5, 5)),
            (brush, new ContourPosition(5, 18))
        ]);

        Assert.Equal(new ContourSize(28, 41), field.Size);
        Assert.Equal(-10d, field.DistanceAtPoint(new ContourPosition(16, 16)));
        Assert.Equal(-10d, field.DistanceAtPoint(new ContourPosition(16, 29)));
        Assert.Equal(double.MaxValue, field.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(double.MaxValue, field.DistanceAtPoint(new ContourPosition(0, 41)));
        Assert.True(ContourQueries.PointIsInside(field, new ContourPosition(15, 8)));
        Assert.True(ContourQueries.PointIsInside(field, new ContourPosition(15, 21)));
    }

    [Fact]
    public void DuplicateAndOverlappingDaubsUseTheMinimumSignedDistance()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(
        [
            (brush, new ContourPosition(5, 5)),
            (brush, new ContourPosition(5, 5)),
            (brush, new ContourPosition(15, 5))
        ]);

        Assert.Equal(-10d, field.DistanceAtPoint(new ContourPosition(16, 16)));
        Assert.Equal(-10d, field.DistanceAtPoint(new ContourPosition(26, 16)));
        Assert.Equal(new[] { new Interval1D(6d, 36d) }, field.InterceptsOnLine(16d));
        Assert.Equal(new[] { new Interval1D(6d, 26d) }, field.InterceptsOnColumn(16d));
        Assert.Equal(new[] { new IndexRange1D(6, 36) }, field.RoundedInterceptsOnLine(16d));
        Assert.Equal(new[] { new IndexRange1D(6, 26) }, field.RoundedInterceptsOnColumn(16d));
    }

    [Fact]
    public void DaubsWithEqualRowAndColumnOriginsRetainInputOrder()
    {
        var accessOrder = new List<int>();
        var daubs = Enumerable.Range(0, 32)
            .Select(index => (new TestDistanceField(1d, index, accessOrder), new ContourPosition(0, 0)))
            .ToArray();
        var field = DaubBrushDistanceField<TestDistanceField>.FromDaubs(daubs);

        Assert.Equal(1d, field.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(Enumerable.Range(0, 32), accessOrder);
    }

    [Fact]
    public void DistanceUnionIgnoresNaNLikeRustFloatMinimum()
    {
        var nanField = DaubBrushDistanceField<TestDistanceField>.FromDaubs(
        [
            (new TestDistanceField(double.NaN), new ContourPosition(0, 0)),
            (new TestDistanceField(-3d), new ContourPosition(0, 0))
        ]);
        var reversed = DaubBrushDistanceField<TestDistanceField>.FromDaubs(
        [
            (new TestDistanceField(-3d), new ContourPosition(0, 0)),
            (new TestDistanceField(double.NaN), new ContourPosition(0, 0))
        ]);

        Assert.Equal(-3d, nanField.DistanceAtPoint(new ContourPosition(0, 0)));
        Assert.Equal(-3d, reversed.DistanceAtPoint(new ContourPosition(0, 0)));
    }

    [Fact]
    public void ASingleDaubPreservesItsContourAndEdgeOrdering()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([(brush, new ContourPosition(0, 0))]);

        Assert.Equal(brush.EdgeCellIterator(), field.EdgeCellIterator());
        Assert.Equal(brush.InterceptsOnLine(11d), field.InterceptsOnLine(11d));
        Assert.Equal(brush.InterceptsOnColumn(11d), field.InterceptsOnColumn(11d));
    }

    [Fact]
    public void NaNRowAndColumnQueriesAreRejectedLikeTheRustRangeChecks()
    {
        var brush = CircularDistanceField.WithRadius(2d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([(brush, new ContourPosition(0, 0))]);

        Assert.Empty(field.InterceptsOnLine(double.NaN));
        Assert.Empty(field.InterceptsOnColumn(double.NaN));
    }

    [Fact]
    public void CircularBrushCreatesCenteredDaubsAndRejectsInvalidPlacements()
    {
        var brush = new CircularBrush();

        var result = brush.CreateDaub(40.25d, 50.75d, 3.2d);

        Assert.NotNull(result);
        Assert.Equal(new ContourPosition(34, 44), result.Value.Position);
        Assert.Equal(3.2d, result.Value.Daub.Radius);
        Assert.Null(brush.CreateDaub(4d, 20d, 3.2d));
        Assert.Null(brush.CreateDaub(20d, 20d, 0d));
    }

    [Fact]
    public void ScaledBrushVariantsPreserveRustSubtractionOrderAtLargeCoordinates()
    {
        var field = CircularDistanceField.WithRadius(0d);
        const double radius = 1e308d;
        var centerTimesScale = 1.5d * (radius * (1d / 3d));

        var scaled = ScaledBrush<CircularDistanceField>.FromDistanceField(field);
        var columnScaled = ColumnScaledBrush<CircularDistanceField>.FromDistanceField(field);

        Assert.Null(scaled.CreateDaub(centerTimesScale, centerTimesScale, radius));
        Assert.Null(columnScaled.CreateDaub(centerTimesScale, centerTimesScale, radius));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 18)]
    [InlineData(12, 7)]
    [InlineData(22, 22)]
    public void UnionEdgeScanMatchesRasterizedRoundedSpans(int secondX, int secondY)
    {
        var brush = CircularDistanceField.WithRadius(5.5d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(
        [
            (brush, new ContourPosition(2, 3)),
            (brush, new ContourPosition(checked((nuint)secondX), checked((nuint)secondY)))
        ]);

        var width = checked((int)field.Size.Width);
        var height = checked((int)field.Size.Height);
        var bitmap = new bool[checked(width * height)];
        for (var y = 0; y < height; y++)
        foreach (var span in field.RoundedInterceptsOnLine(y))
        for (var x = (int)span.Start; x < (int)span.End; x++)
            bitmap[checked(x + y * width)] = true;

        var rasterized = new BoolSampledContour(field.Size, bitmap);
        Assert.Equal(rasterized.EdgeCellIterator(), field.EdgeCellIterator());
    }

    [Fact]
    public void ThreeHundredCircleDoughnutTracesAsTwoCorrectRadiusLoops()
    {
        var brush = CircularDistanceField.WithRadius(5d);
        var daubs = Enumerable.Range(0, 300).Select(index =>
        {
            var angle = index / 300d * 2d * Math.PI;
            var x = Math.Sin(angle) * 30d + 30d;
            var y = Math.Cos(angle) * 30d + 30d;
            return (brush, new ContourPosition(checked((nuint)Math.Floor(x + 0.5d)), checked((nuint)Math.Floor(y + 0.5d))));
        });
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(daubs);
        ScaledDistanceFieldV080Tests.CheckContourAgainstBitmap(field);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);
        Assert.Equal(2, paths.Count);

        var center = new Coord2(37d, 37d);
        foreach (var path in paths)
        {
            var distances = path.ToCurves().SelectMany(curve => Enumerable.Range(0, 100)
                .Select(step => curve.PointAtPos(step / 100d).DistanceTo(center))).ToArray();
            var minDistance = distances.Min();
            var maxDistance = distances.Max();
            Assert.True(Math.Abs(minDistance - 25d) <= 1d || Math.Abs(minDistance - 35d) <= 1d);
            Assert.True(Math.Abs(maxDistance - 25d) <= 1d || Math.Abs(maxDistance - 35d) <= 1d);
        }
    }

    [Fact]
    public void PinnedSingleDaubSampleTraceStaysNearItsCircle()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([(brush, new ContourPosition(5, 5))]);
        var paths = ContourTracing.TracePathsFromSamples<Coord2>(field, 0.1d);

        AssertSingleDaubCircleTrace(paths, maximumError: 2d);
    }

    [Fact]
    public void PinnedSingleDaubDistanceTraceUsesItsSignedDistanceBoundary()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([(brush, new ContourPosition(5, 5))]);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);

        AssertSingleDaubCircleTrace(paths, maximumError: 1d);
    }

    [Fact]
    public void PinnedDuplicateCircleDaubsStillTraceAsOneAccurateLoop()
    {
        var brush = CircularDistanceField.WithRadius(10d);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(
        [
            (brush, new ContourPosition(5, 5)),
            (CircularDistanceField.WithRadius(10d), new ContourPosition(5, 5))
        ]);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);

        AssertSingleDaubCircleTrace(paths, maximumError: 1d);
    }

    [Fact]
    public void PinnedFractionalCirclePlacementTracesWithinTheRequestedRadius()
    {
        var center = new Coord2(123.4d, 345.6d);
        const double radius = 32.1d;
        var placed = CircularDistanceField.CenteredAtPosition(center, radius);
        Assert.NotNull(placed);
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs([placed.Value]);
        var path = Assert.Single(ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d));

        foreach (var curve in path.ToCurves())
        for (var step = 0; step < 100; step++)
        {
            var distance = curve.PointAtPos(step / 100d).DistanceTo(center);
            Assert.True(Math.Abs(distance - radius) < 0.2d,
                $"The traced circle has radial error {Math.Abs(distance - radius)} at {curve.PointAtPos(step / 100d)}.");
        }
    }
    [Fact]
    public void PinnedVariableRadiusBrushStrokeKeepsInterceptsConsistent()
    {
        var angle = 0.3d * 2d * Math.PI;
        var radius = (Math.Sin(angle) + 1d) * 200d;
        var startRadius = 200d - radius / 2d;
        var endRadius = radius / 2d;
        const double t = 0.4d;
        var origin = new Coord2(500d, 500d);
        var p0 = new Coord2(-Math.Cos(t / 2d) * 400d, Math.Sin(t / 3d) * 500d) + origin;
        var p1 = new Coord2(-Math.Cos(t * 2d / 3d) * 400d, Math.Sin(t / 4d) * 200d) + origin;
        var p2 = new Coord2(Math.Cos(t / 4d) * 200d, -Math.Sin(t * 2d / 3d) * 400d) + origin;
        var p3 = new Coord2(Math.Cos(t / 3d) * 500d, -Math.Sin(t / 2d) * 200d) + origin;
        var curve = Curve<Coord3>.FromPoints(new Coord3(p0, startRadius),
            (new Coord3(p1, (endRadius - startRadius) / 3d + startRadius),
             new Coord3(p2, 2d * (endRadius - startRadius) / 3d + startRadius)),
            new Coord3(p3, endRadius));
        var daubs = BrushStrokeSampling.DaubsFromCurve(new CircularBrush(), curve, 0.5d, 0.25d).Daubs;
        var field = DaubBrushDistanceField<CircularDistanceField>.FromDaubs(daubs);

        Assert.True(daubs.Count() > 1);
        ScaledDistanceFieldV080Tests.CheckContourAgainstBitmap(field);
    }

    private static void AssertSingleDaubCircleTrace(IReadOnlyList<BezierPath<Coord2>> paths, double maximumError)
    {
        var path = Assert.Single(paths);
        var expectedCenter = new Coord2(17.5d, 17.5d);
        var maximumObservedError = path.ToCurves().SelectMany(curve => Enumerable.Range(0, 100)
            .Select(step => Math.Abs(curve.PointAtPos(step / 100d).DistanceTo(expectedCenter) - 10d))).Max();
        Assert.True(maximumObservedError <= maximumError,
            $"Maximum radial error {maximumObservedError} exceeds {maximumError}.");
    }

    private sealed class TestDistanceField(double distance, int id = 0, List<int>? accessOrder = null) : IColumnSampledContour, ISampledSignedDistanceField<IColumnSampledContour>
    {
        public ContourSize Size => new(1, 1);
        public ContourSize FieldSize => Size;
        public IColumnSampledContour AsContour => this;
        public double DistanceAtPoint(ContourPosition position)
        {
            accessOrder?.Add(id);
            return distance;
        }
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => Array.Empty<Interval1D>();
        public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => Array.Empty<IndexRange1D>();
        public IReadOnlyList<Interval1D> InterceptsOnColumn(double x) => Array.Empty<Interval1D>();
        public IReadOnlyList<IndexRange1D> RoundedInterceptsOnColumn(double x) => Array.Empty<IndexRange1D>();
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => Array.Empty<(ContourPosition, ContourCell)>();
    }
}
