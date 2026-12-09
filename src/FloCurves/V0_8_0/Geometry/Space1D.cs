using FloCurves.Internal;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>An index that maps non-overlapping one-dimensional regions to the data occupying them.</summary>
public sealed class Space1D<TData>
{
    private readonly IReadOnlyList<TData> values;
    private readonly IReadOnlyList<Region> regions;

    private sealed record Region(Interval1D Range, int[] Handles);

    private Space1D(IReadOnlyList<TData> values, IReadOnlyList<Region> regions)
        => (this.values, this.regions) = (values, regions);

    public static Space1D<TData> Empty() => new(Array.Empty<TData>(), Array.Empty<Region>());

    /// <summary>Copies the interval index and clones each stored datum with the supplied clone operation.</summary>
    public Space1D<TData> Clone(Func<TData, TData> cloneData)
    {
        ArgumentNullException.ThrowIfNull(cloneData);
        var clonedValues = values.Select(cloneData).ToArray();
        var clonedRegions = regions
            .Select(region => new Region(region.Range, region.Handles.ToArray()))
            .ToArray();
        return new Space1D<TData>(clonedValues, clonedRegions);
    }

    /// <summary>Returns the input data in insertion order, including entries with empty intervals.</summary>
    public IReadOnlyList<TData> Data => values;

    public static Space1D<TData> FromData(IEnumerable<(Interval1D Range, TData Data)> data)
    {
        var inputs = data.ToArray();
        if (inputs.Length == 0) return Empty();
        var ordered = Enumerable.Range(0, inputs.Length)
            .Select(handle => (inputs[handle].Range, Handle: handle))
            .OrderBy(item => item.Range.Start, Comparer<double>.Create(RustFloatMath.TotalCompare))
            .ThenBy(item => item.Handle)
            .ToArray();
        var combined = new List<Region>();
        var remaining = new List<(Interval1D Range, List<int> Handles)>();
        var newRemaining = new List<(Interval1D Range, List<int> Handles)>();

        foreach (var (inputRange, handle) in ordered)
        {
            var range = inputRange;
            while (remaining.Count > 0)
            {
                var (lastRange, lastHandles) = remaining[^1];
                if (lastRange.End > range.Start) break;

                if (combined.Count > 0)
                {
                    var lastCombined = combined[^1];
                    if (lastCombined.Range.Start == lastRange.Start)
                        combined[^1] = new Region(lastCombined.Range, lastCombined.Handles.Concat(lastHandles).ToArray());
                    else
                        combined.Add(new Region(lastRange, lastHandles.ToArray()));
                }
                else
                {
                    combined.Add(new Region(lastRange, lastHandles.ToArray()));
                }
                remaining.RemoveAt(remaining.Count - 1);
            }

            newRemaining.Clear();
            for (var index = remaining.Count - 1; index >= 0; index--)
            {
                var (activeRange, activeHandles) = remaining[index];
                if (activeRange.End > range.Start && activeRange.Start < range.Start)
                {
                    combined.Add(new Region(new Interval1D(activeRange.Start, range.Start), activeHandles.ToArray()));
                    activeRange = new Interval1D(range.Start, activeRange.End);
                }

                if (range.Start == range.End)
                {
                    newRemaining.Add((activeRange, activeHandles));
                }
                else if (activeRange.End <= range.End)
                {
                    activeHandles.Add(handle);
                    range = new Interval1D(activeRange.End, range.End);
                    newRemaining.Add((activeRange, activeHandles));
                }
                else
                {
                    var rangeHandles = new List<int>(activeHandles) { handle };
                    newRemaining.Add((range, rangeHandles));
                    range = new Interval1D(range.End, range.End);
                    activeRange = new Interval1D(range.End, activeRange.End);
                    newRemaining.Add((activeRange, activeHandles));
                }
            }

            if (range.Start != range.End) newRemaining.Add((range, [handle]));
            (remaining, newRemaining) = (newRemaining, remaining);
            if (remaining.Count > 1) remaining.Reverse();
        }

        for (var index = remaining.Count - 1; index >= 0; index--)
            combined.Add(new Region(remaining[index].Range, remaining[index].Handles.ToArray()));
        return new Space1D<TData>(inputs.Select(item => item.Data).ToArray(), combined);
    }

    /// <summary>Returns each datum whose half-open interval contains the specified point.</summary>
    public IReadOnlyList<TData> DataAtPoint(double point)
    {
        var index = FindRegion(point);
        return index < 0 ? Array.Empty<TData>() : GetData(regions[index].Handles);
    }

    /// <summary>Returns each datum overlapping a region once, in first encountered region order.</summary>
    public IReadOnlyList<TData> DataInRegion(Interval1D range)
    {
        var result = new List<TData>();
        var seen = new HashSet<int>();
        for (var index = SearchIndex(range.Start); index < regions.Count; index++)
        {
            var region = regions[index];
            if (region.Range.Start >= range.End) break;
            foreach (var handle in region.Handles)
                if (seen.Add(handle)) result.Add(values[handle]);
        }
        return result;
    }

    /// <summary>Returns all non-overlapping regions and their active data; a datum can appear in multiple regions.</summary>
    public IReadOnlyList<(Interval1D Range, IReadOnlyList<TData> Data)> AllRegions()
        => regions.Select(region => (region.Range, (IReadOnlyList<TData>)GetData(region.Handles))).ToArray();

    /// <summary>Returns regions whose starts precede range.End, beginning at the region containing range.Start.</summary>
    public IReadOnlyList<(Interval1D Range, IReadOnlyList<TData> Data)> RegionsInRange(Interval1D range)
    {
        if (regions.Count == 0) return Array.Empty<(Interval1D, IReadOnlyList<TData>)>();
        var index = SearchIndex(range.Start);
        var result = new List<(Interval1D, IReadOnlyList<TData>)>();
        for (; index < regions.Count && regions[index].Range.Start < range.End; index++)
            result.Add((regions[index].Range, GetData(regions[index].Handles)));
        return result;
    }

    private int FindRegion(double point)
    {
        var index = LowerBound(point);
        if (index < regions.Count && RustFloatMath.TotalCompare(regions[index].Range.Start, point) == 0) return index;
        index--;
        return index >= 0 && regions[index].Range.Contains(point) ? index : -1;
    }

    private int SearchIndex(double point)
    {
        var index = LowerBound(point);
        if (index < regions.Count && RustFloatMath.TotalCompare(regions[index].Range.Start, point) == 0) return index;
        if (index == 0) return 0;
        return regions[index - 1].Range.End > point ? index - 1 : index;
    }

    private int LowerBound(double point)
    {
        var low = 0;
        var high = regions.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (RustFloatMath.TotalCompare(regions[middle].Range.Start, point) < 0) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    private TData[] GetData(IEnumerable<int> handles) => handles.Select(handle => values[handle]).ToArray();
}
