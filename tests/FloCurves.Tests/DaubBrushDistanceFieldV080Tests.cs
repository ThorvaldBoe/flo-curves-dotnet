using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public class DaubBrushDistanceFieldV080Tests
{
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
        Assert.Equal(new[] { new Interval1D(6d, 36d) }, field.RoundedInterceptsOnLine(16d));
        Assert.Equal(new[] { new Interval1D(6d, 26d) }, field.RoundedInterceptsOnColumn(16d));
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
            (brush, new ContourPosition(secondX, secondY))
        ]);

        var bitmap = new bool[field.Size.Width * field.Size.Height];
        for (var y = 0; y < field.Size.Height; y++)
        foreach (var span in field.RoundedInterceptsOnLine(y))
        for (var x = (int)span.Start; x < (int)span.End; x++)
            bitmap[x + y * field.Size.Width] = true;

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
            return (brush, new ContourPosition((int)Math.Floor(x + 0.5d), (int)Math.Floor(y + 0.5d)));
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
}
