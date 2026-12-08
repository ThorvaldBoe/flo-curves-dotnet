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
}
