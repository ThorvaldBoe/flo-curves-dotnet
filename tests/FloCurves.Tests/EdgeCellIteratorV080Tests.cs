using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class EdgeCellIteratorV080Tests
{
    [Fact]
    public void SingleFilledSampleReturnsTheFourCornerCellsInScanOrder()
    {
        var contour = new RayCastContour(_ => new[] { new Interval1D(0d, 1d) }, new ContourSize(1, 1));

        Assert.Equal(new[]
        {
            (new ContourPosition(0, 0), new ContourCell(8)),
            (new ContourPosition(1, 0), new ContourCell(4)),
            (new ContourPosition(0, 1), new ContourCell(2)),
            (new ContourPosition(1, 1), new ContourCell(1))
        }, contour.EdgeCellIterator());
    }

    [Fact]
    public void CellHelpersFollowPinnedBitLayout()
    {
        var cell = ContourCell.FromCorners(true, false, true, false);
        Assert.Equal((byte)5, cell.Value);
        Assert.True(cell.IsOnEdge);
        Assert.False(cell.IsEmpty);
        Assert.False(cell.IsFull);
        Assert.Equal(new ContourCell(13), cell.Merge(new ContourCell(8)));
        Assert.Equal(new ContourCell(0), new ContourCell(5).ShiftLeft());
        Assert.True(new ContourCell(0).IsEmpty);
        Assert.True(new ContourCell(15).IsFull);
    }

    [Fact]
    public void SampledContourShiftAndMergeMatchPinnedCornerCases()
    {
        Assert.Equal(new ContourCell(5), ContourCell.FromCorners(true, true, true, true).ShiftLeft());
        Assert.Equal(new ContourCell(1), ContourCell.FromCorners(true, true, true, false).ShiftLeft());
        Assert.Equal(new ContourCell(4), ContourCell.FromCorners(true, false, true, true).ShiftLeft());
        Assert.Equal(new ContourCell(0), ContourCell.FromCorners(true, false, true, false).ShiftLeft());
        Assert.Equal(new ContourCell(5), ContourCell.FromCorners(false, true, false, true).ShiftLeft());
        Assert.Equal(new ContourCell(7), ContourCell.FromCorners(true, false, true, false)
            .Merge(ContourCell.FromCorners(true, true, false, false)));
    }

    [Fact]
    public void SampledBitmapEdgeCellsMatchFilledBorderAndPerimeterFixtures()
    {
        var filled = new U8SampledContour(new ContourSize(3, 3), Enumerable.Repeat((byte)1, 9));
        Assert.Equal(new[]
        {
            (new ContourPosition(0, 0), new ContourCell(8)),
            (new ContourPosition(1, 0), new ContourCell(12)),
            (new ContourPosition(2, 0), new ContourCell(12)),
            (new ContourPosition(3, 0), new ContourCell(4)),
            (new ContourPosition(0, 1), new ContourCell(10)),
            (new ContourPosition(3, 1), new ContourCell(5)),
            (new ContourPosition(0, 2), new ContourCell(10)),
            (new ContourPosition(3, 2), new ContourCell(5)),
            (new ContourPosition(0, 3), new ContourCell(2)),
            (new ContourPosition(1, 3), new ContourCell(3)),
            (new ContourPosition(2, 3), new ContourCell(3)),
            (new ContourPosition(3, 3), new ContourCell(1))
        }, filled.EdgeCellIterator());

        var bordered = new U8SampledContour(new ContourSize(5, 5), new byte[]
        {
            0, 0, 0, 0, 0,
            0, 1, 1, 1, 0,
            0, 1, 1, 1, 0,
            0, 1, 1, 1, 0,
            0, 0, 0, 0, 0
        });
        Assert.Equal(new[]
        {
            (new ContourPosition(1, 1), new ContourCell(8)),
            (new ContourPosition(2, 1), new ContourCell(12)),
            (new ContourPosition(3, 1), new ContourCell(12)),
            (new ContourPosition(4, 1), new ContourCell(4)),
            (new ContourPosition(1, 2), new ContourCell(10)),
            (new ContourPosition(4, 2), new ContourCell(5)),
            (new ContourPosition(1, 3), new ContourCell(10)),
            (new ContourPosition(4, 3), new ContourCell(5)),
            (new ContourPosition(1, 4), new ContourCell(2)),
            (new ContourPosition(2, 4), new ContourCell(3)),
            (new ContourPosition(3, 4), new ContourCell(3)),
            (new ContourPosition(4, 4), new ContourCell(1))
        }, bordered.EdgeCellIterator());

        var perimeter = new U8SampledContour(new ContourSize(3, 3), new byte[]
        {
            1, 1, 1,
            1, 0, 1,
            1, 1, 1
        });
        Assert.Equal(Enumerable.Range(0, 4).SelectMany(y => Enumerable.Range(0, 4)
            .Select(x => new ContourPosition(x, y))), perimeter.EdgeCellIterator().Select(edge => edge.Position));
    }

    [Fact]
    public void EdgeScanMatchesCellsReconstructedFromFractionalCircleRows()
    {
        const double radius = 16.1d;
        var center = Math.Ceiling(radius) + 1d;
        var side = (int)center * 2 + 1;
        var contour = new RayCastContour(y =>
        {
            var offset = y - center;
            if (Math.Abs(offset) > radius) return Array.Empty<Interval1D>();
            var halfWidth = Math.Sqrt(radius * radius - offset * offset);
            return new[] { new Interval1D(center - halfWidth, center + halfWidth) };
        }, new ContourSize(side, side));

        var rows = Enumerable.Range(0, side)
            .Select(y => contour.RoundedInterceptsOnLine(y).ToArray())
            .ToArray();
        var expected = new List<(ContourPosition Position, ContourCell Cell)>();
        for (var y = 0; y <= side; y++)
        for (var x = 0; x <= side; x++)
        {
            var top = y == 0 ? (false, false) : CornerBits(rows[y - 1], x);
            var bottom = y == side ? (false, false) : CornerBits(rows[y], x);
            var cell = ContourCell.FromCorners(top.Item1, top.Item2, bottom.Item1, bottom.Item2);
            if (cell.IsOnEdge) expected.Add((new ContourPosition(x, y), cell));
        }

        Assert.Equal(expected, contour.EdgeCellIterator());
    }

    [Fact]
    public void EmptyContourHasNoEdgeCells()
    {
        var contour = new RayCastContour(_ => Array.Empty<Interval1D>(), new ContourSize(0, 0));
        Assert.Empty(contour.EdgeCellIterator());
    }

    private static (bool Left, bool Right) CornerBits(IReadOnlyList<Interval1D> ranges, int x)
    {
        foreach (var range in ranges)
        {
            if (x > range.End) continue;
            if (x < range.Start) break;
            return (x > range.Start && x <= range.End, x >= range.Start && x < range.End);
        }
        return (false, false);
    }
}
