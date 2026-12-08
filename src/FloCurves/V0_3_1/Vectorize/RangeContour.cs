using FloCurves.Internal;
using FloCurves.V0_3_1.Geometry;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>Stores a sampled contour as ordered horizontal spans at integer scanlines.</summary>
public sealed class RangeContour : ISampledContour
{
    private long minY;
    private double maxX;
    private readonly List<Interval1D[]> rows = [];

    public RangeContour() { }

    private RangeContour(long minY, double maxX, IEnumerable<Interval1D[]> rows)
    {
        this.minY = minY;
        this.maxX = maxX;
        this.rows.AddRange(rows);
    }

    public static RangeContour FromContour(ISampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        long minY = 0;
        var maxX = 0d;
        var rows = new List<Interval1D[]>();
        var height = checked((int)contour.Size.Height);
        for (var y = 0; y < height; y++)
        {
            var line = contour.InterceptsOnLine(y).ToArray();
            if (line.Length == 0)
            {
                if (rows.Count == 0) minY++;
                else rows.Add([]);
                continue;
            }

            maxX = RustFloatMath.Max(maxX, line[^1].End);
            rows.Add(line);
        }

        return new RangeContour(minY, maxX, rows);
    }

    /// <summary>Returns stored spans for an absolute scanline, or null outside the stored range.</summary>
    public IReadOnlyList<Interval1D>? GetIntercepts(long yPosition)
    {
        var relative = yPosition - minY;
        return relative < 0 || relative >= rows.Count ? null : rows[(int)relative];
    }

    /// <summary>Adds a contour after offsetting its scanlines and spans.</summary>
    public void AddContour(ISampledContour contour, (double X, double Y) offset)
    {
        ArgumentNullException.ThrowIfNull(contour);
        var sourceMinY = FloorToRustInt64(offset.Y);
        var height = checked((int)contour.Size.Height);
        var sourceMaxY = CeilingToRustInt64(offset.Y + (double)contour.Size.Height);
        ExtendYRange(sourceMinY, sourceMaxY);

        for (var sourceY = 0; sourceY < height; sourceY++)
        {
            var incoming = contour.InterceptsOnLine(sourceY);
            if (incoming.Count == 0) continue;

            var rowIndex = checked((int)(sourceY + sourceMinY - minY));
            var old = rows[rowIndex];
            var merged = new List<Interval1D>(old.Length + incoming.Count);
            var oldIndex = 0;
            var newIndex = 0;

            // Mirror the Rust 0.3.1 sweep: touching spans overlap and are coalesced.
            while (oldIndex < old.Length && newIndex < incoming.Count)
            {
                var nextIncoming = Shift(incoming[newIndex], offset.X);
                if (old[oldIndex].End < nextIncoming.Start)
                {
                    merged.Add(old[oldIndex++]);
                    continue;
                }

                if (old[oldIndex].Start > nextIncoming.End)
                {
                    merged.Add(nextIncoming);
                    maxX = RustFloatMath.Max(maxX, nextIncoming.End);
                    newIndex++;
                    continue;
                }

                var combined = new Interval1D(
                    RustFloatMath.Min(nextIncoming.Start, old[oldIndex].Start),
                    RustFloatMath.Max(nextIncoming.End, old[oldIndex].End));
                oldIndex++;
                newIndex++;

                // Consume every old span that overlaps the expanding incoming span.
                while (oldIndex < old.Length && old[oldIndex].Start <= combined.End)
                {
                    combined = combined with { End = RustFloatMath.Max(combined.End, old[oldIndex].End) };
                    oldIndex++;
                }
                while (newIndex < incoming.Count)
                {
                    var following = Shift(incoming[newIndex], offset.X);
                    if (following.Start > combined.End) break;
                    combined = combined with { End = RustFloatMath.Max(combined.End, following.End) };
                    newIndex++;
                }

                merged.Add(combined);
                maxX = RustFloatMath.Max(maxX, combined.End);
            }

            while (oldIndex < old.Length) merged.Add(old[oldIndex++]);
            while (newIndex < incoming.Count)
            {
                var span = Shift(incoming[newIndex++], offset.X);
                merged.Add(span);
                maxX = RustFloatMath.Max(maxX, span.End);
            }

            rows[rowIndex] = merged.ToArray();
        }
    }

    public ContourSize Size
    {
        get
        {
            var maxY = RustFloatMath.Max(0d, minY + rows.Count);
            return new ContourSize(
                ToNonnegativeSize(Math.Ceiling(RustFloatMath.Max(0d, maxX))),
                ToNonnegativeSize(Math.Ceiling(maxY)));
        }
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => GetIntercepts(RustRound(y)) ?? Array.Empty<Interval1D>();
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private void ExtendYRange(long newMinY, long newMaxY)
    {
        if (rows.Count == 0) minY = newMinY;
        if (newMinY < minY)
        {
            var extra = checked((int)(minY - newMinY));
            rows.InsertRange(0, Enumerable.Range(0, extra).Select(_ => Array.Empty<Interval1D>()));
            minY = newMinY;
        }

        var currentMaxY = minY + rows.Count;
        if (newMaxY > currentMaxY)
        {
            var extra = checked((int)(newMaxY - currentMaxY));
            rows.AddRange(Enumerable.Range(0, extra).Select(_ => Array.Empty<Interval1D>()));
        }
    }

    private static Interval1D Shift(Interval1D span, double offsetX)
        => new(span.Start + offsetX, span.End + offsetX);

    private static long RustRound(double value)
    {
        if (double.IsNaN(value)) return 0L;
        var rounded = value >= 0d ? Math.Floor(value + 0.5d) : Math.Ceiling(value - 0.5d);
        return SaturatingRustInt64(rounded);
    }

    private static long FloorToRustInt64(double value)
        => double.IsNaN(value) ? 0L : SaturatingRustInt64(Math.Floor(value));

    private static long CeilingToRustInt64(double value)
        => double.IsNaN(value) ? 0L : SaturatingRustInt64(Math.Ceiling(value));

    private static long SaturatingRustInt64(double value)
        => value >= long.MaxValue ? long.MaxValue
            : value <= long.MinValue ? long.MinValue
            : (long)value;

    private static nuint ToNonnegativeSize(double value)
        => double.IsNaN(value) || value <= 0d ? 0
            : value >= (double)nuint.MaxValue ? nuint.MaxValue
            : checked((nuint)value);

    internal static IReadOnlyList<Interval1D> RoundAndMerge(IEnumerable<Interval1D> spans)
    {
        var result = new List<Interval1D>();
        foreach (var span in spans)
        {
            var rounded = new Interval1D(ToUnsignedSampleCoordinate(span.Start), ToUnsignedSampleCoordinate(span.End));
            if (rounded.IsEmpty) continue;
            if (result.Count > 0 && result[^1].End >= rounded.Start)
                result[^1] = result[^1] with { End = rounded.End };
            else
                result.Add(rounded);
        }
        return result;
    }

    private static double ToUnsignedSampleCoordinate(double value)
        => double.IsNaN(value) || value <= 0d ? 0d
            : value >= (double)nuint.MaxValue ? (double)nuint.MaxValue
            : (double)checked((nuint)Math.Ceiling(value));
}

/// <summary>Stores a sampled contour as horizontal and vertical spans.</summary>
public sealed class ColumnRangeContour : IColumnSampledContour
{
    private readonly RangeContour horizontal;
    private readonly RangeContour vertical;

    public ColumnRangeContour()
    {
        horizontal = new RangeContour();
        vertical = new RangeContour();
    }

    private ColumnRangeContour(RangeContour horizontal, RangeContour vertical)
    {
        this.horizontal = horizontal;
        this.vertical = vertical;
    }

    public static ColumnRangeContour FromContour(IColumnSampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        return new ColumnRangeContour(horizontal: RangeContour.FromContour(contour), vertical: RangeContour.FromContour(new RotatedColumnContour(contour)));
    }

    public IReadOnlyList<Interval1D>? GetIntercepts(long yPosition) => horizontal.GetIntercepts(yPosition);

    public void AddContour(IColumnSampledContour contour, (double X, double Y) offset)
    {
        ArgumentNullException.ThrowIfNull(contour);
        horizontal.AddContour(contour, offset);
        vertical.AddContour(new RotatedColumnContour(contour), (offset.Y, offset.X));
    }

    public ContourSize Size => horizontal.Size;
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => horizontal.InterceptsOnLine(y);
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => horizontal.RoundedInterceptsOnLine(y);
    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x) => vertical.InterceptsOnLine(x);
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => vertical.RoundedInterceptsOnLine(x);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private sealed class RotatedColumnContour(IColumnSampledContour contour) : ISampledContour
    {
        public ContourSize Size => new(contour.Size.Height, contour.Size.Width);
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => contour.InterceptsOnColumn(y);
        public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => contour.RoundedInterceptsOnColumn(y);
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
            => contour.EdgeCellIterator().Select(edge =>
            {
                var value = edge.Cell.Value;
                var transposed = (byte)((value & 1) | ((value & 2) << 1) | ((value & 4) >> 1) | (value & 8));
                return (new ContourPosition(edge.Position.Y, edge.Position.X), new ContourCell(transposed));
            });
    }
}
