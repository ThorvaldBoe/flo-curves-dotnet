using FloCurves.V0_8_0.Geometry;
using FloCurves.Internal;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Supplemental.V0_8_0.Vectorize;

/// <summary>A sampled contour storing ordered horizontal filled spans at integer scanlines.</summary>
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
        for (var y = 0; y < checked((int)contour.Size.Height); y++)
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

    /// <summary>Returns stored spans for an absolute scanline, or null if the line is outside the stored range.</summary>
    public IReadOnlyList<Interval1D>? GetIntercepts(long yPosition)
    {
        var relative = yPosition - minY;
        return relative < 0 || relative >= rows.Count ? null : rows[(int)relative];
    }

    public void AddContour(ISampledContour contour, (double X, double Y) offset)
    {
        ArgumentNullException.ThrowIfNull(contour);
        var sourceMinY = FloorToRustInt64(offset.Y);
        var sourceMaxY = CeilingToRustInt64(offset.Y + contour.Size.Height);
        ExtendYRange(sourceMinY, sourceMaxY);

        for (var sourceY = 0; sourceY < checked((int)contour.Size.Height); sourceY++)
        {
            var incoming = contour.InterceptsOnLine(sourceY);
            if (incoming.Count == 0) continue;
            var rowIndex = checked((int)(sourceY + sourceMinY - minY));
            var old = rows[rowIndex];
            var merged = new List<Interval1D>(old.Length + incoming.Count);
            var oldIndex = 0;
            var newIndex = 0;
            while (oldIndex < old.Length || newIndex < incoming.Count)
            {
                Interval1D next;
                if (newIndex >= incoming.Count || (oldIndex < old.Length && old[oldIndex].Start < incoming[newIndex].Start + offset.X))
                    next = old[oldIndex++];
                else
                {
                    var span = incoming[newIndex++];
                    next = new Interval1D(span.Start + offset.X, span.End + offset.X);
                }

                if (merged.Count > 0 && next.Start <= merged[^1].End)
                    merged[^1] = merged[^1] with { End = RustFloatMath.Max(merged[^1].End, next.End) };
                else
                    merged.Add(next);
            }

            foreach (var span in incoming) maxX = RustFloatMath.Max(maxX, span.End + offset.X);
            rows[rowIndex] = merged.ToArray();
        }
    }

    public ContourSize Size
    {
        get
        {
            var maxY = RustFloatMath.Max(0d, minY + rows.Count);
            return new ContourSize(ToNonnegativeInt(Math.Ceiling(RustFloatMath.Max(0d, maxX))), ToNonnegativeInt(Math.Ceiling(maxY)));
        }
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => GetIntercepts(RustRound(y)) ?? Array.Empty<Interval1D>();
    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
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
    private static int ToNonnegativeInt(double value) => value <= 0d ? 0 : value >= int.MaxValue ? int.MaxValue : (int)value;

    internal static IReadOnlyList<IndexRange1D> RoundAndMerge(IEnumerable<Interval1D> spans)
    {
        var result = new List<IndexRange1D>();
        foreach (var span in spans)
        {
            var rounded = new IndexRange1D(
                ContourIndexConversions.CeilingToUnsigned(span.Start),
                ContourIndexConversions.CeilingToUnsigned(span.End));
            if (rounded.IsEmpty) continue;
            if (result.Count > 0 && result[^1].End >= rounded.Start)
                result[^1] = result[^1] with { End = rounded.End };
            else result.Add(rounded);
        }
        return result;
    }
}

/// <summary>A sampled contour storing horizontal and vertical spans.</summary>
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
    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => horizontal.RoundedInterceptsOnLine(y);
    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x) => vertical.InterceptsOnLine(x);
    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnColumn(double x) => vertical.RoundedInterceptsOnLine(x);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private sealed class RotatedColumnContour(IColumnSampledContour contour) : ISampledContour
    {
        public ContourSize Size => new(contour.Size.Height, contour.Size.Width);
        public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => contour.InterceptsOnColumn(y);
        public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => contour.RoundedInterceptsOnColumn(y);
        public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
            => contour.EdgeCellIterator().Select(edge =>
            {
                var value = edge.Cell.Value;
                var transposed = (byte)((value & 1) | ((value & 2) << 1) | ((value & 4) >> 1) | (value & 8));
                return (new ContourPosition(edge.Position.Y, edge.Position.X), new ContourCell(transposed));
            });
    }
}
