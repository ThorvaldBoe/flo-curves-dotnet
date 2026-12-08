using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.Supplemental.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class ContourInterceptsIteratorV080Tests
{
    [Fact]
    public void IteratorReturnsRoundedInterceptsOnceForEachContourRow()
    {
        var contour = new BoolSampledContour(new ContourSize(4, 3), new[]
        {
            false, true, true, false,
            true, true, false, false,
            false, false, false, false
        });

        var rows = new ContourInterceptsIterator(contour).ToArray();

        Assert.Equal(3, rows.Length);
        Assert.Equal(new[] { new IndexRange1D(1, 3) }, rows[0]);
        Assert.Equal(new[] { new IndexRange1D(0, 2) }, rows[1]);
        Assert.Empty(rows[2]);
    }

    [Fact]
    public void ParabolaInterceptIsPubliclyConstructible()
    {
        var value = new ParabolaIntercept(2.5d, new Parabola(3d, 4d));
        Assert.Equal(2.5d, value.InterceptXPosition);
        Assert.Equal(3d, value.Parabola.X);
        Assert.Equal(4d, value.Parabola.Y);
    }

    [Fact]
    public void LazyIteratorCanYieldRowsAboveInt32Height()
    {
        var contour = new TallContour();
        using var rows = new ContourInterceptsIterator(contour).GetEnumerator();

        Assert.True(rows.MoveNext());
        Assert.Empty(rows.Current);
        Assert.Equal(0d, contour.LastLine);
    }

    private sealed class TallContour : ISampledContour
    {
        public ContourSize Size { get; } = new(1, (nuint)int.MaxValue + 1);
        public double LastLine { get; private set; } = double.NaN;
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => Array.Empty<Interval1D>();
        public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y)
        {
            LastLine = y;
            return Array.Empty<IndexRange1D>();
        }
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
            => Array.Empty<(ContourPosition, ContourCell)>();
    }}
