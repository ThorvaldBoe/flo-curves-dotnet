using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class CircularBrushStressV080Tests
{
    [Fact]
    public void PinnedCounter463IsSmoothWithDistanceFieldTracing()
    {
        var field = FieldFromCurve(463);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.5d);
        Assert.All(paths, path => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(path)));
    }

    [Fact]
    public void PinnedCounters464Through506RemainSmoothWithDistanceFieldTracing()
    {
        for (var counter = 464; counter < 507; counter++)
        {
            var field = FieldFromCurve(counter);
            var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.5d);
            Assert.All(paths, path => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(path), $"Counter {counter}"));
        }
    }

    [Fact]
    public void PinnedCounters370Through389RemainSmoothThroughCurvePipeline()
    {
        for (var counter = 370; counter < 390; counter++)
        {
            var curve = ScaledDistanceFieldV080Tests.SourceBrushCurve(counter);
            var paths = BrushStrokeSampling.TracePathsFromCurve<Coord3, Coord2, CircularDistanceField>(
                new CircularBrush(), curve, 0.5d, 0.25d);
            Assert.All(paths, path => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(path), $"Counter {counter}"));
        }
    }

    [Fact]
    public void PinnedCounters370Through389RemainSmoothThroughPathPipeline()
    {
        for (var counter = 370; counter < 390; counter++)
        {
            var curve = ScaledDistanceFieldV080Tests.SourceBrushCurve(counter);
            var path = BezierPathBuilder<Coord3>.Start(curve.StartPoint)
                .CurveTo(curve.ControlPoints, curve.EndPoint).Build();
            var paths = BrushStrokeSampling.TracePathsFromPath<Coord3, Coord2, CircularDistanceField>(
                new CircularBrush(), path, 0.5d, 0.25d);
            Assert.All(paths, result => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(result), $"Counter {counter}"));
        }
    }

    [Fact]
    public void PinnedCounters370Through389RemainSmoothThroughPathInterceptPipeline()
    {
        for (var counter = 370; counter < 390; counter++)
        {
            var curve = ScaledDistanceFieldV080Tests.SourceBrushCurve(counter);
            var path = BezierPathBuilder<Coord3>.Start(curve.StartPoint)
                .CurveTo(curve.ControlPoints, curve.EndPoint).Build();
            var paths = BrushStrokeSampling.TracePathsFromPathUsingIntercepts<Coord3, Coord2, CircularDistanceField>(
                new CircularBrush(), path, 0.5d, 0.25d);
            Assert.NotEmpty(paths);
            Assert.All(paths, result => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(result), $"Counter {counter}"));
        }
    }

    [Fact]
    public void PinnedCounter463IsSmoothWithInterceptTracing()
    {
        var field = FieldFromCurve(463);
        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(field, 0.5d);
        Assert.All(paths, path => Assert.True(ScaledDistanceFieldV080Tests.IsSmooth(path)));
    }

    [Theory]
    [InlineData(463)]
    [InlineData(507)]
    [InlineData(466)]
    [InlineData(379)]
    public void PinnedCircularBrushFieldsMatchTheirRoundedSpanRaster(int counter)
        => ScaledDistanceFieldV080Tests.CheckContourAgainstBitmap(FieldFromCurve(counter));

    private static DaubBrushDistanceField<CircularDistanceField> FieldFromCurve(int counter)
    {
        var curve = ScaledDistanceFieldV080Tests.SourceBrushCurve(counter);
        var daubs = BrushStrokeSampling.DaubsFromCurve(new CircularBrush(), curve, 0.5d, 0.25d).Daubs;
        return DaubBrushDistanceField<CircularDistanceField>.FromDaubs(daubs);
    }
}
