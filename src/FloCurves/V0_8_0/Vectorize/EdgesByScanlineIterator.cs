using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Groups consecutive y-ordered edge cells into their source scanlines.</summary>
public static class EdgesByScanlineIterator
{
    public static IEnumerable<(int Y, IReadOnlyList<(int X, ContourCell Cell)> Cells)> GroupByScanline(
        IEnumerable<(ContourPosition Position, ContourCell Cell)> edgeCells)
    {
        ArgumentNullException.ThrowIfNull(edgeCells);
        using var iterator = edgeCells.GetEnumerator();
        if (!iterator.MoveNext()) yield break;

        var currentY = iterator.Current.Position.Y;
        var cells = new List<(int X, ContourCell Cell)> { (iterator.Current.Position.X, iterator.Current.Cell) };
        while (iterator.MoveNext())
        {
            var next = iterator.Current;
            if (next.Position.Y == currentY)
            {
                cells.Add((next.Position.X, next.Cell));
                continue;
            }

            yield return (currentY, cells.ToArray());
            currentY = next.Position.Y;
            cells.Clear();
            cells.Add((next.Position.X, next.Cell));
        }

        yield return (currentY, cells.ToArray());
    }
}
