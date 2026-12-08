using FloCurves.Geometry;
using FloCurves.V0_3_1.Geometry;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A horizontal slice of a rectangle union, with ordered, non-overlapping x spans.</summary>
public sealed class RegionSlice
{
    internal RegionSlice(Interval1D yRange, IEnumerable<Interval1D> xRanges)
        => (YRange, MutableXRanges) = (yRange, xRanges.ToList());

    public Interval1D YRange { get; internal set; }
    internal List<Interval1D> MutableXRanges { get; }
    public IReadOnlyList<Interval1D> XRanges => MutableXRanges;

    internal RegionSlice CloneWithYRange(Interval1D yRange) => new(yRange, MutableXRanges);

    internal void Merge(RegionSlice other)
    {
        var merged = new List<Interval1D>(MutableXRanges.Count + other.MutableXRanges.Count);
        var oursIndex = 0;
        var incomingIndex = 0;
        while (oursIndex < MutableXRanges.Count || incomingIndex < other.MutableXRanges.Count)
        {
            Interval1D next;
            if (incomingIndex >= other.MutableXRanges.Count
                || (oursIndex < MutableXRanges.Count
                    && MutableXRanges[oursIndex].Start < other.MutableXRanges[incomingIndex].Start))
                next = MutableXRanges[oursIndex++];
            else
                next = other.MutableXRanges[incomingIndex++];

            if (merged.Count > 0 && next.Start <= merged[^1].End)
                merged[^1] = merged[^1] with
                {
                    End = FloCurves.Internal.RustFloatMath.Max(merged[^1].End, next.End)
                };
            else
                merged.Add(next);
        }

        MutableXRanges.Clear();
        MutableXRanges.AddRange(merged);
    }

    internal bool CanCombineWith(RegionSlice other)
    {
        if (other.YRange.Start != YRange.End || MutableXRanges.Count != other.MutableXRanges.Count)
            return false;

        for (var index = 0; index < MutableXRanges.Count; index++)
        {
            var first = MutableXRanges[index];
            var second = other.MutableXRanges[index];
            // Rust Range<f64> equality uses IEEE ==, where NaN is unequal to itself.
            if (!(first.Start == second.Start && first.End == second.End)) return false;
        }

        return true;
    }
}

/// <summary>A union of axis-aligned rectangles represented as ordered horizontal slices.</summary>
public sealed class RectRegion : ISampledContour
{
    private readonly List<RegionSlice> slices;
    private Interval1D xRegion;
    private Interval1D yRegion;

    private RectRegion(List<RegionSlice> slices, Interval1D xRegion, Interval1D yRegion)
        => (this.slices, this.xRegion, this.yRegion) = (slices, xRegion, yRegion);

    public static RectRegion FromBounds<TCoord>(IEnumerable<FloCurves.Geometry.Bounds<TCoord>> bounds)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(bounds);
        var ordered = bounds.OrderBy(bound => bound.Min.Y,
            Comparer<double>.Create(FloCurves.Internal.RustFloatMath.TotalCompare)).ToArray();
        if (ordered.Length == 0)
            return new RectRegion([], new(0d, 0d), new(0d, 0d));

        var slices = new List<RegionSlice>();
        var first = ordered[0];
        var lastY = first.Min.Y;
        var xRegion = new Interval1D(first.Min.X, first.Max.X);
        var yRegion = new Interval1D(first.Min.Y, first.Max.Y);
        var activeBounds = new List<FloCurves.Geometry.Bounds<TCoord>>();
        var previous = first;
        var hasPrevious = false;

        foreach (var next in ordered)
        {
            if (hasPrevious && previous.Min.Y != next.Min.Y)
            {
                ProcessSlices(slices, activeBounds, lastY, next.Min.Y);
                lastY = next.Min.Y;
            }

            activeBounds.Add(next);
            xRegion = new Interval1D(FloCurves.Internal.RustFloatMath.Min(xRegion.Start, next.Min.X),
                FloCurves.Internal.RustFloatMath.Max(xRegion.End, next.Max.X));
            yRegion = new Interval1D(yRegion.Start,
                FloCurves.Internal.RustFloatMath.Max(yRegion.End, next.Max.Y));
            previous = next;
            hasPrevious = true;
        }

        ProcessSlices(slices, activeBounds, lastY, double.MaxValue);
        return new RectRegion(slices, xRegion, yRegion);
    }

    private static void ProcessSlices<TCoord>(List<RegionSlice> slices, List<FloCurves.Geometry.Bounds<TCoord>> activeBounds,
        double minY, double maxY) where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        activeBounds.RemoveAll(bounds => !(bounds.Max.Y > minY));
        if (activeBounds.Count == 0) return;

        var xOrdered = activeBounds.OrderBy(bounds => bounds.Min.X,
            Comparer<double>.Create(FloCurves.Internal.RustFloatMath.TotalCompare)).ToArray();
        activeBounds.Clear();
        activeBounds.AddRange(xOrdered);
        var endYs = activeBounds.Select(bounds => bounds.Max.Y).Where(y => y < maxY)
            .OrderBy(y => y, Comparer<double>.Create(FloCurves.Internal.RustFloatMath.TotalCompare))
            .Append(maxY);
        var lastY = minY;
        foreach (var endY in endYs)
        {
            var ranges = activeBounds.Where(bounds => bounds.Max.Y > lastY)
                .Select(bounds => new Interval1D(bounds.Min.X, bounds.Max.X)).ToArray();
            if (ranges.Length == 0) break;

            var merged = new List<Interval1D>();
            foreach (var range in ranges)
            {
                if (merged.Count > 0 && range.Start <= merged[^1].End)
                    merged[^1] = merged[^1] with
                    {
                        End = FloCurves.Internal.RustFloatMath.Max(merged[^1].End, range.End)
                    };
                else
                    merged.Add(range);
            }

            slices.Add(new RegionSlice(new Interval1D(lastY, endY), merged));
            lastY = endY;
        }
    }

    public void MergeWith(RectRegion newRegion)
    {
        ArgumentNullException.ThrowIfNull(newRegion);
        if (newRegion.slices.Count == 0) return;
        if (slices.Count == 0)
        {
            slices.AddRange(newRegion.slices.Select(slice => slice.CloneWithYRange(slice.YRange)));
            xRegion = newRegion.xRegion;
            yRegion = newRegion.yRegion;
            return;
        }

        xRegion = new Interval1D(FloCurves.Internal.RustFloatMath.Min(xRegion.Start, newRegion.xRegion.Start),
            FloCurves.Internal.RustFloatMath.Max(xRegion.End, newRegion.xRegion.End));
        yRegion = new Interval1D(FloCurves.Internal.RustFloatMath.Min(yRegion.Start, newRegion.yRegion.Start),
            FloCurves.Internal.RustFloatMath.Max(yRegion.End, newRegion.yRegion.End));

        var mergedSlices = new List<RegionSlice>(Math.Max(slices.Count, newRegion.slices.Count));
        var ourIndex = 0;
        var incomingIndex = 0;
        var yPosition = double.MinValue;
        while (ourIndex < slices.Count || incomingIndex < newRegion.slices.Count)
        {
            if (ourIndex < slices.Count && incomingIndex < newRegion.slices.Count)
            {
                var ours = slices[ourIndex];
                var incoming = newRegion.slices[incomingIndex];
                if (ours.YRange.Start < incoming.YRange.End && incoming.YRange.Start < ours.YRange.End)
                {
                    var overlapStart = FloCurves.Internal.RustFloatMath.Max(ours.YRange.Start, incoming.YRange.Start);
                    var overlapEnd = FloCurves.Internal.RustFloatMath.Min(ours.YRange.End, incoming.YRange.End);
                    if (ours.YRange.Start < incoming.YRange.Start)
                    {
                        var start = FloCurves.Internal.RustFloatMath.Max(yPosition, ours.YRange.Start);
                        if (incoming.YRange.Start > start)
                            mergedSlices.Add(ours.CloneWithYRange(new Interval1D(start, incoming.YRange.Start)));
                    }
                    else if (incoming.YRange.Start < ours.YRange.Start)
                    {
                        var start = FloCurves.Internal.RustFloatMath.Max(yPosition, incoming.YRange.Start);
                        if (ours.YRange.Start > start)
                            mergedSlices.Add(incoming.CloneWithYRange(new Interval1D(start, ours.YRange.Start)));
                    }

                    var overlap = ours.CloneWithYRange(new Interval1D(overlapStart, overlapEnd));
                    overlap.Merge(incoming);
                    mergedSlices.Add(overlap);
                    yPosition = overlapEnd;
                    if (ours.YRange.End < incoming.YRange.End) ourIndex++;
                    else if (incoming.YRange.End < ours.YRange.End) incomingIndex++;
                    else { ourIndex++; incomingIndex++; }
                }
                else if (ours.YRange.Start < incoming.YRange.Start)
                {
                    var adjusted = ours.CloneWithYRange(new Interval1D(
                        FloCurves.Internal.RustFloatMath.Max(ours.YRange.Start, yPosition), ours.YRange.End));
                    if (adjusted.YRange.End > yPosition)
                    {
                        yPosition = adjusted.YRange.End;
                        mergedSlices.Add(adjusted);
                    }
                    ourIndex++;
                }
                else
                {
                    var adjusted = incoming.CloneWithYRange(new Interval1D(
                        FloCurves.Internal.RustFloatMath.Max(incoming.YRange.Start, yPosition), incoming.YRange.End));
                    if (adjusted.YRange.End > yPosition)
                    {
                        yPosition = adjusted.YRange.End;
                        mergedSlices.Add(adjusted);
                    }
                    incomingIndex++;
                }
            }
            else if (ourIndex < slices.Count)
            {
                var ours = slices[ourIndex++];
                var start = FloCurves.Internal.RustFloatMath.Max(ours.YRange.Start, yPosition);
                if (start < ours.YRange.End) mergedSlices.Add(ours.CloneWithYRange(new Interval1D(start, ours.YRange.End)));
            }
            else
            {
                var incoming = newRegion.slices[incomingIndex++];
                var start = FloCurves.Internal.RustFloatMath.Max(incoming.YRange.Start, yPosition);
                if (start < incoming.YRange.End) mergedSlices.Add(incoming.CloneWithYRange(new Interval1D(start, incoming.YRange.End)));
            }
        }

        slices.Clear();
        foreach (var next in mergedSlices)
        {
            if (slices.Count > 0 && slices[^1].CanCombineWith(next))
                slices[^1].YRange = slices[^1].YRange with { End = next.YRange.End };
            else
                slices.Add(next);
        }
    }

    public FloCurves.Geometry.Bounds<TCoord> Bounds<TCoord>() where TCoord : struct, IVectorCoordinate2D<TCoord>
        => new(TCoord.FromComponents([xRegion.Start, yRegion.Start]), TCoord.FromComponents([xRegion.End, yRegion.End]));

    public IReadOnlyList<RegionSlice> Slices => slices;

    public IEnumerable<FloCurves.Geometry.Bounds<TCoord>> ToBoundingBoxes<TCoord>() where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        foreach (var slice in slices)
        foreach (var range in slice.XRanges)
            yield return new FloCurves.Geometry.Bounds<TCoord>(TCoord.FromComponents([range.Start, slice.YRange.Start]),
                TCoord.FromComponents([range.End, slice.YRange.End]));
    }

    public RectRegion TransformAxisAligned<TCoord>(Func<TCoord, TCoord> transformPoint)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(transformPoint);
        return FromBounds(ToBoundingBoxes<TCoord>().Select(bounds =>
            FloCurves.V0_3_1.Geometry.BoundsOperations.TransformBoundingBoxAxisAligned(bounds, transformPoint)));
    }

    public ContourSize Size => new(ToSize(xRegion.End), ToSize(yRegion.End));

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var low = 0;
        var remaining = slices.Count;
        while (remaining > 0)
        {
            var half = remaining / 2;
            var middle = low + half;
            var comparison = FloCurves.Internal.RustFloatMath.TotalCompare(slices[middle].YRange.End, y);
            if (comparison < 0)
            {
                low = middle + 1;
                remaining -= half + 1;
            }
            else if (comparison > 0)
            {
                remaining = half;
            }
            else
            {
                low = middle + 1;
                break;
            }
        }
        if (low < slices.Count && slices[low].YRange.Start <= y) return slices[low].XRanges;
        return Array.Empty<Interval1D>();
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.MergeRounded(InterceptsOnLine(y));

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => InterceptScanEdgeIterator.Scan(this);

    private static int ToSize(double value)
    {
        var rounded = Math.Ceiling(FloCurves.Internal.RustFloatMath.Max(value, 0d));
        return double.IsNaN(rounded) || rounded <= 0d ? 0 : rounded >= int.MaxValue ? int.MaxValue : (int)rounded;
    }
}
