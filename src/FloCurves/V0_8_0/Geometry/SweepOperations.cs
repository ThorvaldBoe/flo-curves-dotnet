using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>Finds candidate 2D overlaps with x-axis sweep operations.</summary>
public static class SweepOperations
{
    /// <summary>
    /// Sweeps items ordered by their minimum X coordinate and returns overlapping pairs.
    /// The returned pairs are candidates based on bounding boxes.
    /// </summary>
    public static IEnumerable<(TItem First, TItem Second)> SweepSelf<TItem>(IEnumerable<TItem> orderedItems,
        Func<TItem, Bounds<Coord2>> boundsFor)
    {
        var active = new List<(TItem Item, Bounds<Coord2> Bounds)>();
        foreach (var item in orderedItems)
        {
            var bounds = boundsFor(item);
            active.RemoveAll(entry => entry.Bounds.Max.X < bounds.Min.X);
            foreach (var candidate in active)
                if (candidate.Bounds.Overlaps(bounds))
                    yield return (candidate.Item, item);

            active.Add((item, bounds));
            active.Sort((first, second) => second.Bounds.Max.X.CompareTo(first.Bounds.Max.X));
        }
    }

    /// <summary>
    /// Sweeps two sets ordered by minimum X and returns only source-to-target overlaps.
    /// </summary>
    public static IEnumerable<(TItem Source, TItem Target)> SweepAgainst<TItem>(IEnumerable<TItem> orderedSource,
        IEnumerable<TItem> orderedTarget, Func<TItem, Bounds<Coord2>> boundsFor)
    {
        using var sourceIterator = orderedSource.GetEnumerator();
        var hasSource = sourceIterator.MoveNext();
        var sourceLastMinX = double.NegativeInfinity;
        var active = new List<(TItem Item, Bounds<Coord2> Bounds)>();

        foreach (var target in orderedTarget)
        {
            var targetBounds = boundsFor(target);
            active.RemoveAll(entry => entry.Bounds.Max.X < targetBounds.Min.X);

            while (hasSource && sourceLastMinX <= targetBounds.Max.X)
            {
                var source = sourceIterator.Current;
                var sourceBounds = boundsFor(source);
                sourceLastMinX = sourceBounds.Min.X;
                active.Add((source, sourceBounds));
                active.Sort((first, second) => second.Bounds.Max.X.CompareTo(first.Bounds.Max.X));
                hasSource = sourceIterator.MoveNext();
            }

            foreach (var candidate in active)
                if (candidate.Bounds.Overlaps(targetBounds))
                    yield return (candidate.Item, target);
        }
    }
}
