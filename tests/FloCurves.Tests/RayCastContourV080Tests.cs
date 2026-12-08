using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class RayCastContourV080Tests
{
    [Fact]
    public void CloneCopiesScaleAndReusesTheInterceptDelegate()
    {
        var calls = new List<double>();
        var contour = new RayCastContour(y =>
        {
            calls.Add(y);
            return [new Interval1D(1d, 3d)];
        }, new ContourSize(5, 5)).WithScale(2d);

        var clone = contour.Clone();

        Assert.NotSame(contour, clone);
        Assert.Equal(contour.Size, clone.Size);
        Assert.Equal(contour.InterceptsOnLine(2d), clone.InterceptsOnLine(2d));
        Assert.Equal(new[] { 4d, 4d }, calls);
    }

    [Fact]
    public void CloneCanCopyCapturedInterceptStateWithACallerCallback()
    {
        var originalState = new InterceptState();
        Func<double, IReadOnlyList<Interval1D>> intercept = _ =>
        {
            originalState.Calls++;
            return [new Interval1D(originalState.Calls, originalState.Calls + 1d)];
        };
        var contour = new RayCastContour(intercept, new ContourSize(10, 5)).WithScale(2d);
        contour.InterceptsOnLine(1d);
        var clonedState = new InterceptState();

        var clone = contour.Clone(_ =>
        {
            clonedState = new InterceptState(originalState.Calls);
            return _ =>
            {
                clonedState.Calls++;
                return [new Interval1D(clonedState.Calls, clonedState.Calls + 1d)];
            };
        });

        Assert.Equal(new[] { new Interval1D(2d, 3d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(3d, 4d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(2d, 3d) }, clone.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(4d, 5d) }, contour.InterceptsOnLine(1d));
        Assert.Equal(new[] { new Interval1D(3d, 4d) }, clone.InterceptsOnLine(1d));
    }

    [Fact]
    public void ClipsSpansToContourWidthAndDropsEmptySpans()
    {
        var contour = new RayCastContour(_ => new[]
        {
            new Interval1D(-3d, 2d), new Interval1D(4d, 12d),
            new Interval1D(-8d, -1d), new Interval1D(10d, 12d),
            new Interval1D(6d, 6d)
        }, new ContourSize(10, 4));

        Assert.Equal(new[] { new Interval1D(0d, 2d), new Interval1D(4d, 10d) }, contour.InterceptsOnLine(1d));
    }

    [Fact]
    public void WithScalePassesScaledYAndPreservesOriginal()
    {
        var seen = new List<double>();
        var contour = new RayCastContour(y => { seen.Add(y); return new[] { new Interval1D(1d, 2d) }; }, new ContourSize(5, 5));
        var scaled = contour.WithScale(2.5d);

        Assert.Equal(new[] { new Interval1D(1d, 2d) }, scaled.InterceptsOnLine(3d));
        Assert.Equal(new[] { 7.5d }, seen);
        contour.InterceptsOnLine(3d);
        Assert.Equal(new[] { 7.5d, 3d }, seen);
    }

    [Fact]
    public void RoundsUpToPixelCoordinatesAndMergesTouchingOrOverlappingSpans()
    {
        var contour = new RayCastContour(_ => new[]
        {
            new Interval1D(0.1d, 1d), new Interval1D(1d, 2.1d),
            new Interval1D(2.01d, 3d), new Interval1D(5.1d, 5.2d)
        }, new ContourSize(8, 1));

        Assert.Equal(new[] { new IndexRange1D(1, 3), new IndexRange1D(6, 6) }.Where(i => !i.IsEmpty), contour.RoundedInterceptsOnLine(0d));
    }

    [Fact]
    public void CircleSpansProduceStableRoundedRowsAcrossFractionalRadii()
    {
        for (var step = 0; step <= 1000; step++)
        {
            var radius = step / 100d;
            AssertContourMatchesRoundedSpanBitmap(CreateCircle(radius));
        }
    }

    [Fact]
    public void CircleSpansMatchRoundedBitmapAcrossThePinnedWideRadiusSweep()
    {
        // Port of ray_cast_contour_tests.rs::many_circles (radii 0.0 through 99.9).
        for (var step = 0; step < 1000; step++)
            AssertContourMatchesRoundedSpanBitmap(CreateCircle(step / 10d));
    }

    [Fact]
    public void LargeCircleSpansMatchThePinnedRoundedBitmap()
    {
        // Port of ray_cast_contour_tests.rs::big_circle.
        AssertContourMatchesRoundedSpanBitmap(CreateCircle(2345.1234d));
    }

    [Fact]
    public void CirclePathFromRayCastContourMatchesPinnedRustTolerance()
    {
        // Port of ray_cast_contour_tests.rs::circle_path_from_contours.
        const double radius = 30d;
        var contour = CreateCircle(radius);
        var center = Math.Floor(contour.Size.Width / 2d) + 1d;
        var circle = Assert.Single(ContourTracing.TracePathsFromSamples<Coord2>(contour, 1.5d));
        var maxError = 0d;

        foreach (var curve in circle.ToCurves())
        for (var sample = 0; sample < 100; sample++)
        {
            var point = curve.PointAtPos(sample / 100d);
            var distance = point.DistanceTo(new Coord2(center, center));
            maxError = Math.Max(maxError, Math.Abs(distance - radius));
        }

        Assert.True(maxError <= 1.5d, $"Maximum radial error was {maxError:R}px.");
    }

    private static RayCastContour CreateCircle(double radius)
    {
        var center = Math.Ceiling(radius) + 1d;
        var diameter = (int)center * 2 + 1;
        return new RayCastContour(y =>
        {
            var offset = y - center;
            if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
            var halfWidth = Math.Sqrt(radius * radius - offset * offset);
            return new[] { new Interval1D(center - halfWidth, center + halfWidth) };
        }, new ContourSize(checked((nuint)diameter), checked((nuint)diameter)));
    }

    private sealed class InterceptState(int calls = 0)
    {
        public int Calls { get; set; } = calls;
    }

    private static void AssertContourMatchesRoundedSpanBitmap(RayCastContour contour)
    {
        var size = contour.Size;
        var width = checked((int)size.Width);
        var height = checked((int)size.Height);
        var samples = new bool[checked(width * height)];
        var emptyRows = 0;

        for (var y = 0; y < height; y++)
        {
            var spans = contour.RoundedInterceptsOnLine(y);
            if (spans.Count == 0) emptyRows++;

            foreach (var span in spans)
            for (var x = (int)span.Start; x < (int)span.End; x++)
            {
                var index = checked(x + y * width);
                Assert.False(samples[index], $"Rounded spans overlap at ({x}, {y}).");
                samples[index] = true;
            }
        }

        Assert.True(emptyRows < 8, $"Expected fewer than eight empty rows, got {emptyRows}.");
        var bitmap = new BoolSampledContour(size, samples);
        Assert.Equal(bitmap.EdgeCellIterator(), contour.EdgeCellIterator());
    }

    [Fact]
    public void PinnedMediumCircleEdgeCellsMatchTheRoundedSpanBitmap()
    {
        const double radius = 32d;
        var center = Math.Ceiling(radius) + 1d;
        var diameter = (int)center * 2 + 1;
        var size = new ContourSize(checked((nuint)diameter), checked((nuint)diameter));
        var contour = new RayCastContour(y =>
        {
            var offset = y - center;
            if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
            var halfWidth = Math.Sqrt(radius * radius - offset * offset);
            return new[] { new Interval1D(center - halfWidth, center + halfWidth) };
        }, size);

        var width = checked((int)size.Width);
        var height = checked((int)size.Height);
        var samples = new bool[checked(width * height)];
        for (var y = 0; y < height; y++)
            foreach (var span in contour.RoundedInterceptsOnLine(y))
                for (var x = (int)span.Start; x < (int)span.End; x++)
                    samples[checked(x + y * width)] = true;

        var bitmap = new BoolSampledContour(size, samples);
        Assert.Equal(bitmap.EdgeCellIterator(), contour.EdgeCellIterator());
    }
}

