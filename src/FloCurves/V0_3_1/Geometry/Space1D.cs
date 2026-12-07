namespace FloCurves.Supplemental.V0_3_1.Geometry;

/// <summary>An index that maps non-overlapping one-dimensional regions to the data occupying them.</summary>
public sealed class Space1D<TData>
{
    private readonly IReadOnlyList<TData> values;
    private readonly IReadOnlyList<Region> regions;

    private sealed record Region(Interval1D Range, int[] Handles);

    private Space1D(IReadOnlyList<TData> values, IReadOnlyList<Region> regions)
        => (this.values, this.regions) = (values, regions);

    public static Space1D<TData> Empty() => new(Array.Empty<TData>(), Array.Empty<Region>());

    /// <summary>Returns the input data in insertion order, including entries with empty intervals.</summary>
    public IReadOnlyList<TData> Data => values;

    public static Space1D<TData> FromData(IEnumerable<(Interval1D Range, TData Data)> data)
    {
        var inputs = data.ToArray();
        if (inputs.Length == 0) return Empty();
        var events = new SortedDictionary<double, (List<int> Starts, List<int> Ends)>();
        for (var handle = 0; handle < inputs.Length; handle++)
        {
            var range = inputs[handle].Range;
            if (range.IsEmpty) continue;
            if (!events.TryGetValue(range.Start, out var startEvent)) startEvent = (new(), new());
            startEvent.Starts.Add(handle);
            events[range.Start] = startEvent;
            if (!events.TryGetValue(range.End, out var endEvent)) endEvent = (new(), new());
            endEvent.Ends.Add(handle);
            events[range.End] = endEvent;
        }
        var boundaries = events.ToArray();
        var regions = new List<Region>();
        var active = new SortedSet<int>();
        for (var index = 0; index < boundaries.Length - 1; index++)
        {
            var (start, currentEvent) = boundaries[index];
            var end = boundaries[index + 1].Key;
            foreach (var handle in currentEvent.Ends) active.Remove(handle);
            foreach (var handle in currentEvent.Starts) active.Add(handle);
            if (!(start < end)) continue;
            var handles = active.ToArray();
            if (handles.Length == 0) continue;

            var range = new Interval1D(start, end);
            if (regions.Count > 0 && regions[^1].Range.End == start && regions[^1].Handles.SequenceEqual(handles))
                regions[^1] = new Region(new Interval1D(regions[^1].Range.Start, end), handles);
            else
                regions.Add(new Region(range, handles));
        }
        return new Space1D<TData>(inputs.Select(item => item.Data).ToArray(), regions);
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
        foreach (var region in regions)
        {
            if (region.Range.Start >= range.End) break;
            if (region.Range.End <= range.Start) continue;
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
        if (range.IsEmpty || regions.Count == 0) return Array.Empty<(Interval1D, IReadOnlyList<TData>)>();
        var index = LowerBound(range.Start);
        if (index > 0 && regions[index - 1].Range.End > range.Start) index--;
        var result = new List<(Interval1D, IReadOnlyList<TData>)>();
        for (; index < regions.Count && regions[index].Range.Start < range.End; index++)
            result.Add((regions[index].Range, GetData(regions[index].Handles)));
        return result;
    }

    private int FindRegion(double point)
    {
        var index = LowerBound(point);
        if (index < regions.Count && regions[index].Range.Start == point) return index;
        index--;
        return index >= 0 && regions[index].Range.Contains(point) ? index : -1;
    }

    private int LowerBound(double point)
    {
        var low = 0;
        var high = regions.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (regions[middle].Range.Start < point) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    private TData[] GetData(IEnumerable<int> handles) => handles.Select(handle => values[handle]).ToArray();
}
