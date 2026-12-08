using V080Contour = FloCurves.V0_8_0.Vectorize.ISampledContour;
using V080ColumnContour = FloCurves.V0_8_0.Vectorize.IColumnSampledContour;
using V080Cell = FloCurves.V0_8_0.Vectorize.ContourCell;
using V080Position = FloCurves.V0_8_0.Vectorize.ContourPosition;
using V080Size = FloCurves.V0_8_0.Vectorize.ContourSize;
using V080Interval = FloCurves.V0_8_0.Geometry.Interval1D;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>The dimensions of a sampled contour in sample coordinates.</summary>
public record struct ContourSize(nuint Width, nuint Height)
{
    /// <summary>Creates a contour size from .NET integer dimensions, rejecting negative values.</summary>
    public ContourSize(int width, int height) : this(ToUnsigned(width, nameof(width)), ToUnsigned(height, nameof(height))) { }

    private static nuint ToUnsigned(int value, string parameterName)
        => value < 0 ? throw new ArgumentOutOfRangeException(parameterName) : (nuint)value;
}

/// <summary>An integer sample coordinate, with y increasing down the contour.</summary>
public record struct ContourPosition(nuint X, nuint Y)
{
    /// <summary>Creates a sample coordinate from .NET integer coordinates, rejecting negative values.</summary>
    public ContourPosition(int x, int y) : this(ToUnsigned(x, nameof(x)), ToUnsigned(y, nameof(y))) { }

    private static nuint ToUnsigned(int value, string parameterName)
        => value < 0 ? throw new ArgumentOutOfRangeException(parameterName) : (nuint)value;
}

/// <summary>The four inside/outside sample bits of a contour cell (TL=1, TR=2, BL=4, BR=8).</summary>
public readonly record struct ContourCell(byte Value)
{
    public static ContourCell FromCorners(bool topLeft, bool topRight, bool bottomLeft, bool bottomRight)
        => new((byte)((topLeft ? 1 : 0) | (topRight ? 2 : 0) | (bottomLeft ? 4 : 0) | (bottomRight ? 8 : 0)));

    public bool IsOnEdge => Value != 0 && Value != 15;
    public bool IsEmpty => Value == 0;
    public bool IsFull => Value == 15;
    public ContourCell Merge(ContourCell other) => new((byte)(Value | other.Value));
    public ContourCell ShiftLeft() => new((byte)((Value >> 1) & ~2));
}

/// <summary>A sampled shape that reports ordered, non-overlapping filled spans on each row.</summary>
public interface ISampledContour
{
    ContourSize Size { get; }
    IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y);

    IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.MergeRounded(InterceptsOnLine(y));

    IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => VectorizeAdapters.ScanEdges(this);
}

/// <summary>A sampled contour that can report filled spans on both rows and columns.</summary>
public interface IColumnSampledContour : ISampledContour
{
    IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnColumn(double x);

    IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnColumn(double x)
        => VectorizeAdapters.MergeRounded(InterceptsOnColumn(x));
}

internal static class VectorizeAdapters
{
    internal static V080Contour ToV080(ISampledContour contour) => new V080ContourAdapter(contour);
    internal static V080ColumnContour ToV080(IColumnSampledContour contour) => new V080ColumnContourAdapter(contour);

    internal static IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> FromV080(IEnumerable<V080Interval> intervals)
        => intervals.Select(interval => new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(interval.Start, interval.End)).ToArray();

    internal static IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> FromV080(
        IEnumerable<FloCurves.V0_8_0.Geometry.IndexRange1D> intervals)
        => intervals.Select(interval => new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(
            (double)interval.Start, (double)interval.End)).ToArray();

    internal static V080Size ToV080(ContourSize size) => new(size.Width, size.Height);
    internal static ContourSize FromV080(V080Size size) => new(size.Width, size.Height);
    internal static V080Position ToV080(ContourPosition position) => new(position.X, position.Y);
    internal static ContourPosition FromV080(V080Position position) => new(position.X, position.Y);

    internal static IEnumerable<(ContourPosition Position, ContourCell Cell)> ScanEdges(ISampledContour contour)
        => InterceptScanEdgeIterator.Scan(contour);

    internal static IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> MergeRounded(
        IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> intervals)
    {
        var rounded = intervals.Select(interval => new FloCurves.Supplemental.V0_3_1.Geometry.Interval1D(
                ToUnsignedSampleCoordinate(interval.Start), ToUnsignedSampleCoordinate(interval.End)))
            .Where(interval => !interval.IsEmpty)
            .OrderBy(interval => interval.Start)
            .ToArray();
        if (rounded.Length < 2) return rounded;

        var merged = new List<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> { rounded[0] };
        foreach (var interval in rounded.Skip(1))
        {
            var last = merged[^1];
            if (interval.Start <= last.End)
                merged[^1] = new(last.Start, Math.Max(last.End, interval.End));
            else merged.Add(interval);
        }
        return merged;
    }

    private static double ToUnsignedSampleCoordinate(double value)
        => double.IsNaN(value) || value <= 0d ? 0d
            : value >= (double)nuint.MaxValue ? (double)nuint.MaxValue
            : Math.Ceiling(value);

    private sealed class V080ContourAdapter(ISampledContour contour) : V080Contour
    {
        public V080Size Size => ToV080(contour.Size);
        public IReadOnlyList<V080Interval> InterceptsOnLine(double y)
            => contour.InterceptsOnLine(y).Select(interval => new V080Interval(interval.Start, interval.End)).ToArray();
        public IReadOnlyList<V080Interval> RoundedInterceptsOnLine(double y)
            => contour.RoundedInterceptsOnLine(y).Select(interval => new V080Interval(interval.Start, interval.End)).ToArray();
        public IEnumerable<(V080Position Position, V080Cell Cell)> EdgeCellIterator()
            => contour.EdgeCellIterator().Select(item => (ToV080(item.Position), new V080Cell(item.Cell.Value)));
    }

    private sealed class V080ColumnContourAdapter(IColumnSampledContour contour) : V080ColumnContour
    {
        private readonly V080ContourAdapter rowAdapter = new(contour);
        public V080Size Size => rowAdapter.Size;
        public IReadOnlyList<V080Interval> InterceptsOnLine(double y) => rowAdapter.InterceptsOnLine(y);
        public IReadOnlyList<V080Interval> RoundedInterceptsOnLine(double y) => rowAdapter.RoundedInterceptsOnLine(y);
        public IEnumerable<(V080Position Position, V080Cell Cell)> EdgeCellIterator() => rowAdapter.EdgeCellIterator();
        public IReadOnlyList<V080Interval> InterceptsOnColumn(double x)
            => contour.InterceptsOnColumn(x).Select(interval => new V080Interval(interval.Start, interval.End)).ToArray();
        public IReadOnlyList<V080Interval> RoundedInterceptsOnColumn(double x)
            => contour.RoundedInterceptsOnColumn(x).Select(interval => new V080Interval(interval.Start, interval.End)).ToArray();
    }
}
