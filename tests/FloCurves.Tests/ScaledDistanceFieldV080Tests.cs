using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;
using FloCurves.V0_8_0.Arc;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class ScaledDistanceFieldV080Tests
{
    [Fact]
    public void ScaledContourCloneUsesTheSourceCloneOperationAndPreservesColumnCapability()
    {
        var source = CircularDistanceField.WithRadius(10d);
        var contour = new ScaledColumnContour<CircularDistanceField>(source, 2d, (0.5d, 0.25d));

        var clone = contour.Clone(value => value);

        Assert.NotSame(contour, clone);
        Assert.IsType<ScaledColumnContour<CircularDistanceField>>(clone);
        Assert.Equal(contour.Size, clone.Size);
        Assert.Equal(contour.InterceptsOnLine(22.25d), clone.InterceptsOnLine(22.25d));
        Assert.Equal(contour.InterceptsOnColumn(22.5d), clone.InterceptsOnColumn(22.5d));

        var rowOnly = new ScaledContour<F64SampledDistanceField>(
            new F64SampledDistanceField(new ContourSize(1, 1), [2d]), 1.5d, (0.25d, 0.5d));
        var rowOnlyClone = rowOnly.Clone(value => new F64SampledDistanceField(value.Size, value.Samples));
        Assert.NotSame(rowOnly, rowOnlyClone);
        Assert.Equal(rowOnly.Size, rowOnlyClone.Size);
        Assert.Equal(rowOnly.InterceptsOnLine(1d), rowOnlyClone.InterceptsOnLine(1d));
    }

    [Fact]
    public void ScaledContourTransformsRowsColumnsAndGridSize()
    {
        var source = CircularDistanceField.WithRadius(10d);
        var contour = new ScaledColumnContour<CircularDistanceField>(source, 2d, (0.5d, 0.25d));

        Assert.Equal(new ContourSize(47, 47), contour.Size);
        Assert.Equal(new[] { new Interval1D(2.5d, 42.5d) }, contour.InterceptsOnLine(22.25d));
        Assert.Equal(new[] { new Interval1D(2.25d, 42.25d) }, contour.InterceptsOnColumn(22.5d));
        Assert.Equal(new[] { new IndexRange1D(3, 43) }, contour.RoundedInterceptsOnLine(22.25d));
        Assert.Equal(new[] { new IndexRange1D(3, 43) }, contour.RoundedInterceptsOnColumn(22.5d));
    }

    [Fact]
    public void ScaledDistanceUsesBilinearInterpolationAndScalesDistanceUnits()
    {
        var source = new F64SampledDistanceField(new ContourSize(2, 2), [0d, 2d, 4d, 6d]);
        var field = new ScaledDistanceField<F64SampledDistanceField>(source, 2d, (0.5d, 0.25d));

        Assert.Equal(new ContourSize(5, 5), field.Size);
        Assert.Equal(4d, field.DistanceAtPoint(new ContourPosition(1, 1)), 12);
        Assert.Equal(0d, field.DistanceAtPoint(new ContourPosition(0, 0)), 12);
        Assert.Same(field, field.AsContour);
        Assert.False(field is IColumnSampledContour);
        var rowOnlyContour = new ScaledContour<F64SampledDistanceField>(source.AsContour, 2d, (0d, 0d));
        Assert.False(rowOnlyContour is IColumnSampledContour);

        IDaubBrush<ScaledDistanceField<F64SampledDistanceField>> rowOnlyBrush =
            ScaledBrush<F64SampledDistanceField>.FromDistanceField(source);
        var rowOnlyDaub = rowOnlyBrush.CreateDaub(5d, 5d, 1d);
        Assert.NotNull(rowOnlyDaub);
        Assert.False(rowOnlyDaub.Value.Daub is IColumnSampledContour);

        var nanXDaub = rowOnlyBrush.CreateDaub(double.NaN, 5d, 1d);
        Assert.NotNull(nanXDaub);
        Assert.Equal((nuint)0, nanXDaub.Value.Position.X);
        var nanYDaub = rowOnlyBrush.CreateDaub(5d, double.NaN, 1d);
        Assert.NotNull(nanYDaub);
        Assert.Equal((nuint)0, nanYDaub.Value.Position.Y);
    }

    [Fact]
    public void DegenerateScaleFactorsKeepThePinnedUnvalidatedArithmetic()
    {
        var source = new F64SampledDistanceField(new ContourSize(2, 2), [2d, 2d, 2d, 2d]);
        var zeroScale = new ScaledDistanceField<F64SampledDistanceField>(source, 0d, (0d, 0d));
        var negativeScale = new ScaledDistanceField<F64SampledDistanceField>(source, -1d, (0d, 0d));

        Assert.Equal(new ContourSize(0, 0), zeroScale.Size);
        Assert.True(double.IsNaN(zeroScale.DistanceAtPoint(new ContourPosition(0, 0))));
        Assert.Equal(new ContourSize(0, 0), negativeScale.Size);
        Assert.Equal(-2d, negativeScale.DistanceAtPoint(new ContourPosition(0, 0)));
    }

    [Fact]
    public void ScalingAnAnalyticCircleTracksItsScaledCenterAndRadius()
    {
        const double scale = 0.5d;
        var field = new ScaledDistanceField<CircularDistanceField>(CircularDistanceField.WithRadius(10d), scale, (0d, 0d));

        Assert.Equal(new ContourSize(12, 12), field.Size);
        Assert.Equal(Math.Sqrt(0.5d) - 5d, field.DistanceAtPoint(new ContourPosition(5, 5)), 12);
        Assert.InRange(Math.Abs(field.DistanceAtPoint(new ContourPosition(7, 5)) - ((Math.Sqrt(1.5d * 1.5d + 0.5d * 0.5d) - 5d))), 0d, 0.35d);
    }

    [Fact]
    public void ScaledBrushPlacesFractionallyAlignedFieldsAndCanFeedDaubUnions()
    {
        var baseField = CircularDistanceField.WithRadius(20d);
        var brush = ColumnScaledBrush<CircularDistanceField>.FromDistanceField(baseField);
        var placed = brush.CreateDaub(50.25d, 60.75d, 10d);

        Assert.NotNull(placed);
        Assert.Equal(new ContourPosition(44, 54), placed.Value.Position);
        Assert.Equal(new ContourSize(11, 11), placed.Value.Daub.Size);
        Assert.True(placed.Value.Daub.DistanceAtPoint(new ContourPosition(5, 5)) < 0d);
        Assert.Null(brush.CreateDaub(50d, 60d, 0d));
        Assert.Null(brush.CreateDaub(50d, 60d, -1d));
        Assert.Null(brush.CreateDaub(50d, 60d, double.NaN));

        var field = DaubBrushDistanceField<ColumnScaledDistanceField<CircularDistanceField>>.FromDaubs([placed.Value]);
        Assert.True(field.DistanceAtPoint(new ContourPosition(49, 59)) < 0d);
    }

    [Fact]
    public void PinnedCircleDistanceSweepStaysWithinScaleSpecificErrorBounds()
    {
        var center = new Coord2(500d, 500d);
        const double radius = 300d;
        var path = new Circle<Coord2>(center, radius).ToPath();
        var source = PathDistanceField<Coord2>.FromPath([path], new ContourSize(1000, 1000));

        foreach (var (scale, maxAllowedError) in new[]
        {
            (3d, 1.2d), (2d, 0.8d), (1d, 0.4d), (0.5d, 0.2d), (0.4d, 0.16d),
            (0.3d, 0.12d), (0.25d, 0.1d), (0.05d, 0.02d), (0.01d, 0.004d)
        })
        {
            var field = new ScaledDistanceField<PathDistanceField<Coord2>>(source, scale, (0d, 0d));
            var expectedCenter = center * scale;
            var expectedRadius = radius * scale;
            var trim = (int)Math.Ceiling(scale / 2d);
            var width = checked((int)field.Size.Width) - trim;
            var height = checked((int)field.Size.Height) - trim;
            var maxError = 0d;
            var totalError = 0d;
            var count = 0;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var actual = field.DistanceAtPoint(new ContourPosition((nuint)x, (nuint)y));
                var expected = new Coord2(x, y).DistanceTo(expectedCenter) - expectedRadius;
                var error = Math.Abs(actual - expected);
                Assert.True(double.IsFinite(error), $"Non-finite error at ({x}, {y}) for scale {scale}.");
                Assert.True(error < 2d, $"Error {error} at ({x}, {y}) exceeds the source local limit for scale {scale}.");
                maxError = Math.Max(maxError, error);
                totalError += error;
                count++;
            }

            var averageError = totalError / count;
            Assert.True(averageError < maxAllowedError, $"Average error {averageError} exceeds {maxAllowedError} at scale {scale}.");
            Assert.True(maxError < maxAllowedError, $"Maximum error {maxError} exceeds {maxAllowedError} at scale {scale}.");
        }
    }

    [Fact]
    public void ScaledDistanceFieldTracingPreservesCircleGeometryAndFractionalOffset()
    {
        const double radius = 300d;
        var center = new Coord2(500d, 500d);
        var path = new Circle<Coord2>(center, radius).ToPath();
        var source = PathDistanceField<Coord2>.FromPath([path], new ContourSize(1000, 1000));

        foreach (var (scale, offset, expectedCenter, errorLimit, segmentLimit) in new[]
        {
            (0.5d, (0d, 0d), new Coord2(251d, 251d), 0.3d, 32),
            (0.5d, (0.3d, 0.4d), new Coord2(251.3d, 251.4d), 0.3d, 32),
            (1d / 3d, (0d, 0d), new Coord2(500d / 3d + 1d, 500d / 3d + 1d), 1d, 32),
            (1.5d, (0d, 0d), new Coord2(750d, 750d), 2d, 42)
        })
        {
            var field = new ScaledDistanceField<PathDistanceField<Coord2>>(source, scale, offset);
            var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.1d);
            Assert.Single(paths);
            var maxError = 0d;
            foreach (var curve in paths[0].ToCurves())
            for (var step = 0; step < 100; step++)
            {
                var point = curve.PointAtPos(step / 100d);
                maxError = Math.Max(maxError, Math.Abs(point.DistanceTo(expectedCenter) - radius * scale));
            }
            Assert.True(maxError < errorLimit, $"Maximum trace error {maxError} exceeds {errorLimit} at scale {scale}.");
            Assert.True(paths[0].Segments.Count < segmentLimit,
                $"Trace uses {paths[0].Segments.Count} segments, expected fewer than {segmentLimit} at scale {scale}.");
        }
    }

    [Fact]
    public void ScaledContourSampleTracingPreservesHalfSizeCircle()
    {
        const double radius = 300d;
        var path = new Circle<Coord2>(new Coord2(500d, 500d), radius).ToPath();
        var source = PathContour<Coord2>.FromPath([path], new ContourSize(1000, 1000));
        var scaled = new ScaledContour<PathContour<Coord2>>(source, 0.5d, (0d, 0d));
        var paths = ContourTracing.TracePathsFromSamples<Coord2>(scaled, 2d);

        Assert.Single(paths);
        Assert.True(paths[0].Segments.Count < 32);
        foreach (var curve in paths[0].ToCurves())
        for (var step = 0; step < 100; step++)
        {
            var point = curve.PointAtPos(step / 100d);
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(251d, 251d)) - radius / 2d), 0d, 2d);
        }
    }

    [Fact]
    public void PinnedScaledBrushCurveFixtureHasConsistentContourAndSmoothTrace()
    {
        var field = CreateScaledBrushField(463, fromPath: false);

        CheckContourAgainstBitmap(field);
        var paths = ContourTracing.TracePathsFromDistanceField<Coord2>(field, 0.5d);
        Assert.Single(paths);
        Assert.True(IsSmooth(paths[0]));
    }

    [Fact]
    public void PinnedScaledBrushCurveFixtureHasConsistentContourAndSmoothInterceptTrace()
    {
        var field = CreateScaledBrushField(463, fromPath: false);

        CheckContourAgainstBitmap(field);
        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(field, 0.5d);
        Assert.Single(paths);
        Assert.True(IsSmooth(paths[0]));
    }

    [Fact]
    public void PinnedScaledBrushPathFixtureHasConsistentContourAndSmoothInterceptTrace()
    {
        var field = CreateScaledBrushField(463, fromPath: true);

        CheckContourAgainstBitmap(field);
        var paths = ContourTracing.TracePathsFromIntercepts<Coord2>(field, 0.5d);
        Assert.Single(paths);
        Assert.True(IsSmooth(paths[0]));
    }

    private static DaubBrushDistanceField<ColumnScaledDistanceField<PathDistanceField<Coord2>>> CreateScaledBrushField(int counter, bool fromPath)
    {
        const double baseRadius = 32d;
        var circle = new Circle<Coord2>(new Coord2(baseRadius + 1d, baseRadius + 1d), baseRadius).ToPath();
        var (baseField, _) = PathDistanceField<Coord2>.CenterPath([circle], 0);
        var brush = ColumnScaledBrush<PathDistanceField<Coord2>>.FromDistanceField(baseField);
        var curve = SourceBrushCurve(counter);
        IEnumerable<(ColumnScaledDistanceField<PathDistanceField<Coord2>> Daub, ContourPosition Position)> daubs;
        if (fromPath)
        {
            var path = BezierPathBuilder<Coord3>.Start(curve.StartPoint)
                .CurveTo(curve.ControlPoints, curve.EndPoint).Build();
            daubs = BrushStrokeSampling.DaubsFromPath(brush, path, 0.5d, 0.25d).Daubs;
        }
        else
        {
            daubs = BrushStrokeSampling.DaubsFromCurve(brush, curve, 0.5d, 0.25d).Daubs;
        }
        var list = daubs.ToArray();
        Assert.True(list.Length > 1);
        return DaubBrushDistanceField<ColumnScaledDistanceField<PathDistanceField<Coord2>>>.FromDaubs(list);
    }

    internal static Curve<Coord3> SourceBrushCurve(int counter)
    {
        var angle = counter / 400d * 2d * Math.PI;
        var radius = (Math.Sin(angle) + 1d) * 200d;
        var startRadius = 200d - radius / 2d;
        var endRadius = radius / 2d;
        var t = counter / 40d;
        var p0 = new Coord2(-Math.Cos(t / 2d) * 400d, Math.Sin(t / 3d) * 500d) + new Coord2(500d, 500d);
        var p1 = new Coord2(-Math.Cos(t * 2d / 3d) * 400d, Math.Sin(t / 4d) * 200d) + new Coord2(500d, 500d);
        var p2 = new Coord2(Math.Cos(t / 4d) * 200d, -Math.Sin(t * 2d / 3d) * 400d) + new Coord2(500d, 500d);
        var p3 = new Coord2(Math.Cos(t / 3d) * 500d, -Math.Sin(t / 2d) * 200d) + new Coord2(500d, 500d);
        return Curve<Coord3>.FromPoints(new Coord3(p0, startRadius),
            (new Coord3(p1, (endRadius - startRadius) / 3d + startRadius),
             new Coord3(p2, 2d * (endRadius - startRadius) / 3d + startRadius)),
            new Coord3(p3, endRadius));
    }

    internal static void CheckContourAgainstBitmap(ISampledContour contour)
    {
        var emptyRows = 0;
        var width = checked((int)contour.Size.Width);
        var height = checked((int)contour.Size.Height);
        var bitmap = new bool[checked(width * height)];
        for (var y = 0; y < height; y++)
        {
            var spans = contour.RoundedInterceptsOnLine(y);
            if (spans.Count == 0) emptyRows++;
            for (var index = 0; index < spans.Count; index++)
            {
                Assert.InRange<nuint>(spans[index].Start, 0, (nuint)width);
                Assert.InRange<nuint>(spans[index].End, spans[index].Start, (nuint)width);
                if (index > 0) Assert.True(spans[index - 1].End < spans[index].Start);
                for (var x = (int)spans[index].Start; x < (int)spans[index].End; x++)
                    bitmap[x + y * width] = true;
            }
        }
        Assert.True(emptyRows < 320);
        var rasterized = new BoolSampledContour(contour.Size, bitmap);
        Assert.Equal(rasterized.EdgeCellIterator(), contour.EdgeCellIterator());
    }

    internal static bool IsSmooth(BezierPath<Coord2> path)
    {
        foreach (var curve in path.ToCurves())
        {
            var (control1, control2) = curve.ControlPoints;
            var startToEnd = curve.StartPoint.DistanceTo(curve.EndPoint);
            if (curve.StartPoint.DistanceTo(control1) > startToEnd * 20d
                || control2.DistanceTo(curve.EndPoint) > startToEnd * 20d) return false;
        }
        return true;
    }
}
