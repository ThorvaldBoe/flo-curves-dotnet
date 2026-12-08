using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class InterceptScanEdgeIteratorV080Tests
{
    [Fact]
    public void FromIteratorMatchesContourEdgeScan()
    {
        var contour = new BoolSampledContour(new ContourSize(3, 2), new[]
        {
            false, true, false,
            false, false, false
        });
        IEnumerable<IEnumerable<Interval1D>> Rows()
        {
            for (nuint y = 0; y < contour.Size.Height; y++) yield return contour.RoundedInterceptsOnLine((double)y);
        }

        var fromIterator = InterceptScanEdgeIterator.FromIterator(Rows()).ToArray();

        Assert.Equal(contour.EdgeCellIterator(), fromIterator);
    }

    [Fact]
    public void FromIteratorEnumeratesSourceScanlinesOnlyOnce()
    {
        var enumerationCount = 0;
        IEnumerable<IEnumerable<Interval1D>> Rows()
        {
            if (++enumerationCount > 1) throw new InvalidOperationException("The scanline source may only be enumerated once.");
            yield return Array.Empty<Interval1D>();
            yield return new[] { new Interval1D(1d, 2d) };
            yield return Array.Empty<Interval1D>();
        }

        var edgeIterator = InterceptScanEdgeIterator.FromIterator(Rows());
        Assert.Equal(1, enumerationCount);
        var edges = edgeIterator.ToArray();
        var secondPass = edgeIterator.ToArray();

        Assert.Equal(1, enumerationCount);
        Assert.Equal(4, edges.Length);
        Assert.All(edges, edge => Assert.InRange(edge.Position.Y, (nuint)0, (nuint)2));
        Assert.Empty(secondPass);
    }

    [Fact]
    public void ScanYieldsTheFirstEdgeForAContourTallerThanInt32()
    {
        var contour = new DelegateContour(
            new ContourSize(1, (nuint)int.MaxValue + 1),
            y => y == 0d ? [new Interval1D(0d, 1d)] : Array.Empty<Interval1D>());

        using var iterator = InterceptScanEdgeIterator.Scan(contour).GetEnumerator();

        Assert.True(iterator.MoveNext());
        Assert.Equal(new ContourPosition(0, 0), iterator.Current.Position);
        Assert.Equal(ContourCell.FromCorners(false, false, false, true), iterator.Current.Cell);
    }

    [Fact]
    public void ScanPreservesXPositionsBeyondInt32()
    {
        var firstX = (double)int.MaxValue + 10d;
        var contour = new DelegateContour(
            new ContourSize((nuint)int.MaxValue + 20, 1),
            y => y == 0d ? [new Interval1D(firstX, firstX + 1d)] : Array.Empty<Interval1D>());

        using var iterator = InterceptScanEdgeIterator.Scan(contour).GetEnumerator();

        Assert.True(iterator.MoveNext());
        Assert.Equal((nuint)firstX, iterator.Current.Position.X);
        Assert.Equal((nuint)0, iterator.Current.Position.Y);
    }

    private sealed class DelegateContour(
        ContourSize size,
        Func<double, IReadOnlyList<Interval1D>> roundedSpans) : ISampledContour
    {
        public ContourSize Size => size;
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => roundedSpans(y);
        public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => roundedSpans(y);
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
            => InterceptScanEdgeIterator.Scan(this);
    }
}
