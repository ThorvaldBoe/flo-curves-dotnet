using FloCurves.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Geometry;

/// <summary>0.3.1 x-axis sweep operations for finding candidate bounding-box overlaps.</summary>
public static class SweepOperations
{
    /// <summary>Sweeps items ordered by minimum X and returns overlapping pairs.</summary>
    public static IEnumerable<(TItem First, TItem Second)> SweepSelf<TItem, TPoint>(
        IEnumerable<TItem> orderedItems, Func<TItem, Bounds<TPoint>> boundsFor)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(orderedItems);
        ArgumentNullException.ThrowIfNull(boundsFor);

        var active = new List<(Bounds<TPoint> Bounds, TItem Item)>();
        foreach (var item in orderedItems)
        {
            var bounds = boundsFor(item);
            while (active.Count > 0 && active[^1].Bounds.Max.X < bounds.Min.X)
                active.RemoveAt(active.Count - 1);

            var pending = new List<(TItem First, TItem Second)>();
            foreach (var (candidateBounds, candidate) in active)
                if (candidateBounds.Overlaps(bounds)) pending.Add((candidate, item));

            InsertByMaxX(active, (bounds, item));
            for (var index = pending.Count - 1; index >= 0; index--)
                yield return pending[index];
        }
    }

    /// <summary>Sweeps two minimum-X-ordered sequences and returns source-to-target overlaps.</summary>
    public static IEnumerable<(TItem Source, TItem Target)> SweepAgainst<TItem, TPoint>(
        IEnumerable<TItem> orderedSource, IEnumerable<TItem> orderedTarget,
        Func<TItem, Bounds<TPoint>> boundsFor)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(orderedSource);
        ArgumentNullException.ThrowIfNull(orderedTarget);
        ArgumentNullException.ThrowIfNull(boundsFor);

        using var sourceIterator = orderedSource.GetEnumerator();
        var hasSource = sourceIterator.MoveNext();
        var sourceLastMinX = double.MinValue;
        var active = new List<(Bounds<TPoint> Bounds, TItem Item)>();

        foreach (var target in orderedTarget)
        {
            var targetBounds = boundsFor(target);
            while (active.Count > 0 && active[^1].Bounds.Max.X < targetBounds.Min.X)
                active.RemoveAt(active.Count - 1);

            while (sourceLastMinX <= targetBounds.Max.X)
            {
                if (!hasSource) break;
                var source = sourceIterator.Current;
                var sourceBounds = boundsFor(source);
                InsertByMaxX(active, (sourceBounds, source));
                sourceLastMinX = sourceBounds.Min.X;
                hasSource = sourceIterator.MoveNext();
            }

            var pending = new List<(TItem Source, TItem Target)>();
            foreach (var (sourceBounds, source) in active)
                if (sourceBounds.Overlaps(targetBounds)) pending.Add((source, target));

            for (var index = pending.Count - 1; index >= 0; index--)
                yield return pending[index];
        }
    }

    private static void InsertByMaxX<TItem, TPoint>(List<(Bounds<TPoint> Bounds, TItem Item)> active,
        (Bounds<TPoint> Bounds, TItem Item) value) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var min = 0;
        var max = active.Count;
        while (min < max)
        {
            var middle = min + (max - min) / 2;
            var currentMaxX = active[middle].Bounds.Max.X;
            // Rust stores the active set in descending max-X order so the smallest
            // max-X item is last and can be removed as soon as it falls behind the sweep.
            if (currentMaxX > value.Bounds.Max.X)
                min = middle + 1;
            else if (currentMaxX < value.Bounds.Max.X)
                max = middle;
            else
            {
                min = middle;
                break;
            }
        }
        active.Insert(min, value);
    }
}
