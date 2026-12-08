using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class EdgesByScanlineIteratorV080Tests
{
    [Fact]
    public void EmptyInputProducesNoScanlines()
    {
        using var groups = Create([]);
        Assert.False(groups.MoveNext());
    }

    [Fact]
    public void ConsecutiveRowsAreGroupedAndCellOrderIsPreserved()
    {
        var edges = new[]
        {
            (new ContourPosition(4, 2), ContourCellTestData.FromValue((byte)3)),
            (new ContourPosition(1, 2), ContourCellTestData.FromValue((byte)6)),
            (new ContourPosition(7, 5), ContourCellTestData.FromValue((byte)9)),
            (new ContourPosition(2, 5), ContourCellTestData.FromValue((byte)12)),
            (new ContourPosition(8, 1), ContourCellTestData.FromValue((byte)5))
        };

        var groups = ReadAll(Create(edges));

        Assert.Equal(3, groups.Length);
        Assert.Equal((nuint)2, groups[0].Y);
        Assert.Equal(new[] { ((nuint)4, ContourCellTestData.FromValue((byte)3)), ((nuint)1, ContourCellTestData.FromValue((byte)6)) }, groups[0].Cells);
        Assert.Equal((nuint)5, groups[1].Y);
        Assert.Equal(new[] { ((nuint)7, ContourCellTestData.FromValue((byte)9)), ((nuint)2, ContourCellTestData.FromValue((byte)12)) }, groups[1].Cells);
        Assert.Equal((nuint)1, groups[2].Y);
        Assert.Equal(new[] { ((nuint)8, ContourCellTestData.FromValue((byte)5)) }, groups[2].Cells);
    }

    [Fact]
    public void GroupingConsumesOnlyTheNextScanlineSentinelBeforeYielding()
    {
        var consumed = 0;
        IEnumerable<(ContourPosition Position, ContourCell Cell)> Edges()
        {
            foreach (var edge in new[]
            {
                (new ContourPosition(0, 0), ContourCellTestData.FromValue((byte)1)),
                (new ContourPosition(1, 0), ContourCellTestData.FromValue((byte)2)),
                (new ContourPosition(0, 1), ContourCellTestData.FromValue((byte)4)),
                (new ContourPosition(1, 1), ContourCellTestData.FromValue((byte)8))
            })
            {
                consumed++;
                yield return edge;
            }
        }

        using var groups = Create(Edges());

        Assert.True(groups.MoveNext());
        Assert.Equal((nuint)0, groups.Current.Y);
        Assert.Equal(3, consumed);
        Assert.True(groups.MoveNext());
        Assert.Equal((nuint)1, groups.Current.Y);
        Assert.Equal(4, consumed);
    }

    private static EdgesByScanlineIterator<IEnumerator<(ContourPosition Position, ContourCell Cell)>> Create(
        IEnumerable<(ContourPosition Position, ContourCell Cell)> edges)
        => EdgesByScanlineIterator<IEnumerator<(ContourPosition Position, ContourCell Cell)>>.From(edges.GetEnumerator());

    private static (nuint Y, IReadOnlyList<(nuint X, ContourCell Cell)> Cells)[] ReadAll(
        EdgesByScanlineIterator<IEnumerator<(ContourPosition Position, ContourCell Cell)>> groups)
    {
        using (groups)
        {
            var result = new List<(nuint Y, IReadOnlyList<(nuint X, ContourCell Cell)> Cells)>();
            while (groups.MoveNext()) result.Add(groups.Current);
            return result.ToArray();
        }
    }
}
