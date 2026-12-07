using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class EdgesByScanlineIteratorV080Tests
{
    [Fact]
    public void EmptyInputProducesNoScanlines()
        => Assert.Empty(EdgesByScanlineIterator.GroupByScanline([]));

    [Fact]
    public void ConsecutiveRowsAreGroupedAndCellOrderIsPreserved()
    {
        var edges = new[]
        {
            (new ContourPosition(4, 2), new ContourCell(3)),
            (new ContourPosition(1, 2), new ContourCell(6)),
            (new ContourPosition(7, 5), new ContourCell(9)),
            (new ContourPosition(2, 5), new ContourCell(12)),
            (new ContourPosition(8, 1), new ContourCell(5))
        };

        var groups = EdgesByScanlineIterator.GroupByScanline(edges).ToArray();

        Assert.Equal(3, groups.Length);
        Assert.Equal(2, groups[0].Y);
        Assert.Equal(new[] { (4, new ContourCell(3)), (1, new ContourCell(6)) }, groups[0].Cells);
        Assert.Equal(5, groups[1].Y);
        Assert.Equal(new[] { (7, new ContourCell(9)), (2, new ContourCell(12)) }, groups[1].Cells);
        Assert.Equal(1, groups[2].Y);
        Assert.Equal(new[] { (8, new ContourCell(5)) }, groups[2].Cells);
    }

    [Fact]
    public void GroupingConsumesOnlyTheNextScanlineSentinelBeforeYielding()
    {
        var consumed = 0;
        IEnumerable<(ContourPosition Position, ContourCell Cell)> Edges()
        {
            foreach (var edge in new[]
            {
                (new ContourPosition(0, 0), new ContourCell(1)),
                (new ContourPosition(1, 0), new ContourCell(2)),
                (new ContourPosition(0, 1), new ContourCell(4)),
                (new ContourPosition(1, 1), new ContourCell(8))
            })
            {
                consumed++;
                yield return edge;
            }
        }

        using var groups = EdgesByScanlineIterator.GroupByScanline(Edges()).GetEnumerator();

        Assert.True(groups.MoveNext());
        Assert.Equal(0, groups.Current.Y);
        Assert.Equal(3, consumed);
        Assert.True(groups.MoveNext());
        Assert.Equal(1, groups.Current.Y);
        Assert.Equal(4, consumed);
    }
}
