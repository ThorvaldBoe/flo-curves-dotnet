using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>Finds candidate 2D overlaps with x-axis sweep operations.</summary>
public static class SweepOperations
{
    /// <summary>Sweeps items that provide their own bounds, matching Rust's HasBoundingBox-based API.</summary>
    /// <remarks>Specify both generic arguments because C# cannot infer a point type from a generic constraint.</remarks>
    public static IEnumerable<(TItem First, TItem Second)> SweepSelf<TItem, TPoint>(IEnumerable<TItem> orderedItems)
        where TItem : IHasBoundingBox<TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => SweepSelf<TItem, TPoint>(orderedItems, item => item.GetBoundingBox<Bounds<TPoint>>());

    /// <summary>Sweeps two sets of items that provide their own bounds.</summary>
    /// <remarks>Specify both generic arguments because C# cannot infer a point type from a generic constraint.</remarks>
    public static IEnumerable<(TItem Source, TItem Target)> SweepAgainst<TItem, TPoint>(
        IEnumerable<TItem> orderedSource, IEnumerable<TItem> orderedTarget)
        where TItem : IHasBoundingBox<TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => SweepAgainst<TItem, TPoint>(orderedSource, orderedTarget, item => item.GetBoundingBox<Bounds<TPoint>>());

    /// <summary>
    /// Sweeps items ordered by their minimum X coordinate and returns overlapping pairs.
    /// The returned pairs are candidates based on bounding boxes.
    /// </summary>
    public static IEnumerable<(TItem First, TItem Second)> SweepSelf<TItem, TPoint>(IEnumerable<TItem> orderedItems,
        Func<TItem, Bounds<TPoint>> boundsFor)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(orderedItems);
        ArgumentNullException.ThrowIfNull(boundsFor);

        var active = new List<(Bounds<TPoint> Bounds, TItem Item)>();
        foreach (var item in orderedItems)
        {
            var bounds = boundsFor(item);
            while (active.Count > 0)
            {
                if (active[^1].Bounds.Max.X >= bounds.Min.X) break;
                active.RemoveAt(active.Count - 1);
            }

            var pending = new List<(TItem First, TItem Second)>();
            foreach (var candidate in active)
                if (candidate.Bounds.Overlaps(bounds)) pending.Add((candidate.Item, item));

            InsertByMaxX(active, (bounds, item));
            for (var index = pending.Count - 1; index >= 0; index--)
                yield return pending[index];
        }
    }

    /// <summary>
    /// Sweeps two sets ordered by minimum X and returns only source-to-target overlaps.
    /// </summary>
    public static IEnumerable<(TItem Source, TItem Target)> SweepAgainst<TItem, TPoint>(IEnumerable<TItem> orderedSource,
        IEnumerable<TItem> orderedTarget, Func<TItem, Bounds<TPoint>> boundsFor)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(orderedSource);
        ArgumentNullException.ThrowIfNull(orderedTarget);
        ArgumentNullException.ThrowIfNull(boundsFor);

        IEnumerator<TItem>? sourceIterator = null;
        var sourceInitialized = false;
        var hasSource = false;
        var sourceLastMinX = double.MinValue;
        var active = new List<(Bounds<TPoint> Bounds, TItem Item)>();

        try
        {
            foreach (var target in orderedTarget)
            {
                var targetBounds = boundsFor(target);
                if (!sourceInitialized)
                {
                    sourceIterator = orderedSource.GetEnumerator();
                    hasSource = sourceIterator.MoveNext();
                    sourceInitialized = true;
                }

                while (active.Count > 0)
                {
                    if (active[^1].Bounds.Max.X >= targetBounds.Min.X) break;
                    active.RemoveAt(active.Count - 1);
                }

                while (hasSource)
                {
                    if (sourceLastMinX > targetBounds.Max.X) break;
                    var source = sourceIterator!.Current;
                    var sourceBounds = boundsFor(source);
                    sourceLastMinX = sourceBounds.Min.X;
                    InsertByMaxX(active, (sourceBounds, source));
                    hasSource = sourceIterator.MoveNext();
                }

                var pending = new List<(TItem Source, TItem Target)>();
                foreach (var candidate in active)
                    if (candidate.Bounds.Overlaps(targetBounds))
                        pending.Add((candidate.Item, target));

                for (var index = pending.Count - 1; index >= 0; index--)
                    yield return pending[index];
            }
        }
        finally
        {
            sourceIterator?.Dispose();
        }
    }

    private static void InsertByMaxX<TItem, TPoint>(List<(Bounds<TPoint> Bounds, TItem Item)> active,
        (Bounds<TPoint> Bounds, TItem Item) value)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var min = 0;
        var max = active.Count;
        while (min < max)
        {
            var middle = min + (max - min) / 2;
            var currentMaxX = active[middle].Bounds.Max.X;
            // Rust keeps active bounds in descending max-X order so the smallest
            // max-X item is last and can be removed as the sweep advances.
            if (currentMaxX > value.Bounds.Max.X || currentMaxX == value.Bounds.Max.X)
                min = middle + 1;
            else
                max = middle;
        }

        // The pinned Rust toolchain returns the last matching index from
        // binary_search_by for duplicate keys, then inserts at that index (before
        // the last equal item). The search above finds the position after equal
        // keys, so step back once when an equal key exists.
        var insertionIndex = min > 0 && active[min - 1].Bounds.Max.X == value.Bounds.Max.X
            ? min - 1
            : min;
        active.Insert(insertionIndex, value);
    }
}
