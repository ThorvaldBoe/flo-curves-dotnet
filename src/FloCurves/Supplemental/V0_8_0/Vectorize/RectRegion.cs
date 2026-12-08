using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Supplemental.V0_8_0.Vectorize;

/// <summary>A horizontal region slice with a vertical interval and ordered, disjoint horizontal spans.</summary>
public sealed class RegionSlice
{
    private readonly Interval1D[] xRanges;

    internal RegionSlice(Interval1D yRange, IEnumerable<Interval1D> xRanges)
    {
        YRange = yRange;
        this.xRanges = xRanges.ToArray();
    }

    public Interval1D YRange { get; }
    public IReadOnlyList<Interval1D> XRanges => xRanges;
}

/// <summary>A union of axis-aligned rectangles represented as ordered horizontal slices.</summary>
public sealed class RectRegion : ISampledContour
{
    private readonly List<RegionSlice> slices;
    private Interval1D xRegion;
    private Interval1D yRegion;

    private RectRegion(List<RegionSlice> slices, Interval1D xRegion, Interval1D yRegion)
    {
        this.slices = slices;
        this.xRegion = xRegion;
        this.yRegion = yRegion;
    }

    public static RectRegion FromBounds<TCoord>(IEnumerable<Bounds<TCoord>> bounds)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(bounds);
        var rectangles = bounds.Select(bound =>
            (X: new Interval1D(bound.Min.X, bound.Max.X), Y: new Interval1D(bound.Min.Y, bound.Max.Y))).ToArray();
        return BuildFromRectangles(rectangles, coalesceAdjacentSlices: false);
    }

    private static RectRegion BuildFromRectangles((Interval1D X, Interval1D Y)[] rectangles, bool coalesceAdjacentSlices)
    {
        if (rectangles.Length == 0) return new RectRegion([], new(0d, 0d), new(0d, 0d));

        var xRegion = new Interval1D(rectangles.Min(rect => rect.X.Start), rectangles.Max(rect => rect.X.End));
        var yRegion = new Interval1D(rectangles.Min(rect => rect.Y.Start), rectangles.Max(rect => rect.Y.End));
        var yPositions = rectangles.SelectMany(rect => new[] { rect.Y.Start, rect.Y.End })
            .Distinct().OrderBy(y => y).ToArray();
        var slices = new List<RegionSlice>();

        for (var index = 0; index + 1 < yPositions.Length; index++)
        {
            var yStart = yPositions[index];
            var yEnd = yPositions[index + 1];
            if (yEnd <= yStart) continue;
            var xRanges = rectangles.Where(rect => rect.Y.Start <= yStart && rect.Y.End > yStart)
                .Select(rect => rect.X).OrderBy(range => range.Start).ToArray();
            if (xRanges.Length == 0) continue;

            var merged = new List<Interval1D>();
            foreach (var range in xRanges)
            {
                if (merged.Count > 0 && range.Start <= merged[^1].End)
                    merged[^1] = merged[^1] with { End = Math.Max(merged[^1].End, range.End) };
                else merged.Add(range);
            }

            if (coalesceAdjacentSlices && slices.Count > 0 && slices[^1].YRange.End == yStart && SameRanges(slices[^1].XRanges, merged))
                slices[^1] = new RegionSlice(new Interval1D(slices[^1].YRange.Start, yEnd), merged);
            else
                slices.Add(new RegionSlice(new Interval1D(yStart, yEnd), merged));
        }

        return new RectRegion(slices, xRegion, yRegion);
    }

    public IReadOnlyList<RegionSlice> Slices => slices;

    public Bounds<TCoord> Bounds<TCoord>() where TCoord : struct, IVectorCoordinate2D<TCoord>
        => new(TCoord.FromComponents([xRegion.Start, yRegion.Start]), TCoord.FromComponents([xRegion.End, yRegion.End]));

    public IEnumerable<Bounds<TCoord>> ToBoundingBoxes<TCoord>() where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        foreach (var slice in slices)
        foreach (var range in slice.XRanges)
            yield return new Bounds<TCoord>(
                TCoord.FromComponents([range.Start, slice.YRange.Start]),
                TCoord.FromComponents([range.End, slice.YRange.End]));
    }

    public RectRegion TransformAxisAligned<TCoord>(Func<TCoord, TCoord> transformPoint)
        where TCoord : struct, IVectorCoordinate2D<TCoord>
    {
        ArgumentNullException.ThrowIfNull(transformPoint);
        var transformed = ToBoundingBoxes<TCoord>().Select(box => FloCurves.Geometry.Bounds<TCoord>.FromPoints(new[]
        {
            transformPoint(box.Min),
            transformPoint(TCoord.FromComponents([box.Min.X, box.Max.Y])),
            transformPoint(TCoord.FromComponents([box.Max.X, box.Min.Y])),
            transformPoint(box.Max)
        }));
        return FromBounds(transformed);
    }

    public void MergeWith(RectRegion newRegion)
    {
        ArgumentNullException.ThrowIfNull(newRegion);
        if (newRegion.slices.Count == 0) return;
        if (slices.Count == 0)
        {
            slices.Clear();
            slices.AddRange(newRegion.slices.Select(slice => new RegionSlice(slice.YRange, slice.XRanges)));
            CopyRegionBounds(newRegion);
            return;
        }

        var merged = BuildFromRectangles(ToBoundingBoxes<Coord2>().Concat(newRegion.ToBoundingBoxes<Coord2>())
            .Select(box => (new Interval1D(box.Min.X, box.Max.X), new Interval1D(box.Min.Y, box.Max.Y))).ToArray(), coalesceAdjacentSlices: true);
        slices.Clear();
        slices.AddRange(merged.slices);
        CopyRegionBounds(merged);
    }

    public ContourSize Size => new(ToSize(xRegion.End), ToSize(yRegion.End));

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var low = 0;
        var high = slices.Count;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (slices[middle].YRange.End <= y) low = middle + 1;
            else high = middle;
        }

        if (low < slices.Count && slices[low].YRange.Start <= y) return slices[low].XRanges;
        return Array.Empty<Interval1D>();
    }

    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y)
        => RangeContour.RoundAndMerge(InterceptsOnLine(y));

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => InterceptScanEdgeIterator.Scan(this);

    private void CopyRegionBounds(RectRegion other)
    {
        xRegion = other.xRegion;
        yRegion = other.yRegion;
    }

    private static bool SameRanges(IReadOnlyList<Interval1D> first, IReadOnlyList<Interval1D> second)
        => first.SequenceEqual(second);

    private static int ToSize(double value)
        => double.IsNaN(value) || value <= 0d ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Ceiling(value);
}
