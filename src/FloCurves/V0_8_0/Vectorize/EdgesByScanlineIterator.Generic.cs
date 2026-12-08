using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Consumes an edge-cell enumerator and yields its cells grouped by consecutive scanline.</summary>
public sealed class EdgesByScanlineIterator<TIterator> : IEnumerator<(nuint Y, IReadOnlyList<(nuint X, ContourCell Cell)> Cells)>
    where TIterator : IEnumerator<(ContourPosition Position, ContourCell Cell)>
{
    private readonly TIterator iterator;
    private bool hasPending;
    private (ContourPosition Position, ContourCell Cell) pending;
    private nuint? currentScanline;
    private (nuint Y, IReadOnlyList<(nuint X, ContourCell Cell)> Cells) current;

    public EdgesByScanlineIterator(TIterator iterator)
    {
        ArgumentNullException.ThrowIfNull(iterator);
        this.iterator = iterator;
        if (iterator.MoveNext())
        {
            pending = iterator.Current;
            hasPending = true;
            currentScanline = pending.Position.Y;
        }
    }

    public static EdgesByScanlineIterator<TIterator> From(TIterator iterator) => new(iterator);

    public (nuint Y, IReadOnlyList<(nuint X, ContourCell Cell)> Cells) Current => current;
    object System.Collections.IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (currentScanline is not nuint scanline || !hasPending)
            return false;

        var cells = new List<(nuint X, ContourCell Cell)> { (pending.Position.X, pending.Cell) };
        hasPending = false;

        while (iterator.MoveNext())
        {
            var next = iterator.Current;
            if (next.Position.Y != scanline)
            {
                pending = next;
                hasPending = true;
                currentScanline = next.Position.Y;
                current = (scanline, cells.ToArray());
                return true;
            }

            cells.Add((next.Position.X, next.Cell));
        }

        currentScanline = null;
        current = (scanline, cells.ToArray());
        return true;
    }

    public void Reset() => throw new NotSupportedException("A consumed edge iterator cannot be reset.");

    public void Dispose() => iterator.Dispose();
}
