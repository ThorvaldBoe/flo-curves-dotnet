using FloCurves.Supplemental.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Tests;

public class ContourInterceptsIteratorV031Tests
{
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
        public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        {
            LastLine = y;
            return Array.Empty<Interval1D>();
        }
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
            => Array.Empty<(ContourPosition, ContourCell)>();
    }
}