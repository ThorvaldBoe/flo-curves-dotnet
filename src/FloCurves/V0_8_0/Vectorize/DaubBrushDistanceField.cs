using FloCurves.V0_8_0.Geometry;
using FloCurves.Internal;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A distance field formed by placing sampled daub fields on a raster and taking their union.</summary>
public sealed class DaubBrushDistanceField<TDaub> : IColumnSampledContour, ISampledSignedDistanceField<DaubBrushDistanceField<TDaub>>
    where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly (TDaub Daub, ContourPosition Position)[] daubs;
    private readonly int[][] daubsForLine;
    private readonly Lazy<int[][]> daubsForColumn;

    private DaubBrushDistanceField(ContourSize size, (TDaub Daub, ContourPosition Position)[] daubs)
    {
        Size = size;
        this.daubs = daubs;
        daubsForLine = CreateDaubsForPositions(daubs.Select(daub =>
            new DaubPosition(
                ContourIndexConversions.ToInt32(daub.Position.Y),
                checked(ContourIndexConversions.ToInt32(daub.Position.Y) + ContourIndexConversions.ToInt32(daub.Daub.FieldSize.Height)),
                ContourIndexConversions.ToInt32(daub.Position.X),
                checked(ContourIndexConversions.ToInt32(daub.Position.X) + ContourIndexConversions.ToInt32(daub.Daub.FieldSize.Width)))).ToArray(),
            ContourIndexConversions.ToInt32(size.Height));
        daubsForColumn = new Lazy<int[][]>(CalculateDaubsForColumn, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    private readonly record struct DaubPosition(int Start, int End, int CoveredStart, int CoveredEnd);

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public DaubBrushDistanceField<TDaub> AsContour => this;

    /// <summary>Copies the daub list using the caller-provided clone operation for each source distance field.</summary>
    public DaubBrushDistanceField<TDaub> Clone(Func<TDaub, TDaub> cloneDaub)
    {
        ArgumentNullException.ThrowIfNull(cloneDaub);
        var clonedDaubs = daubs.Select(item => (cloneDaub(item.Daub), item.Position)).ToArray();
        return new DaubBrushDistanceField<TDaub>(Size, clonedDaubs);
    }

    /// <summary>Combines daubs at their integer raster positions; uncovered samples have maximum distance.</summary>
    public static DaubBrushDistanceField<TDaub> FromDaubs(IEnumerable<(TDaub Daub, ContourPosition Position)> daubs)
    {
        ArgumentNullException.ThrowIfNull(daubs);
        var placedDaubs = daubs.ToArray();
        nuint width = 0;
        nuint height = 0;
        foreach (var (daub, position) in placedDaubs)
        {
            ArgumentNullException.ThrowIfNull(daub);
            var daubWidth = checked(position.X + daub.FieldSize.Width);
            var daubHeight = checked(position.Y + daub.FieldSize.Height);
            width = width >= daubWidth ? width : daubWidth;
            height = height >= daubHeight ? height : daubHeight;
        }

        // Rust's stable y sort preserves caller order for daubs on the same row.
        placedDaubs = placedDaubs.OrderBy(item => item.Position.Y).ToArray();
        _ = ContourIndexConversions.ToInt32(width, nameof(daubs));
        _ = ContourIndexConversions.ToInt32(height, nameof(daubs));
        return new DaubBrushDistanceField<TDaub>(new ContourSize(width, height), placedDaubs);
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        if (!(y >= 0d && y < ContourIndexConversions.ToDouble(Size.Height))) return Array.Empty<Interval1D>();
        var row = daubsForLine[ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(y))];
        var spans = new List<Interval1D>();
        foreach (var daubIndex in row)
        {
            var (daub, position) = daubs[daubIndex];
            foreach (var span in daub.AsContour.InterceptsOnLine(y - ContourIndexConversions.ToDouble(position.Y)))
            {
                if (span.Start >= span.End) continue;
                AddMergedSpan(spans, new Interval1D(ContourIndexConversions.ToDouble(position.X) + span.Start, ContourIndexConversions.ToDouble(position.X) + span.End));
            }
        }
        return spans;
    }

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
    {
        if (!(x >= 0d && x < ContourIndexConversions.ToDouble(Size.Width))) return Array.Empty<Interval1D>();
        var column = daubsForColumn.Value[ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(x))];
        var spans = new List<Interval1D>();
        foreach (var daubIndex in column)
        {
            var (daub, position) = daubs[daubIndex];
            foreach (var span in daub.AsContour.InterceptsOnColumn(x - ContourIndexConversions.ToDouble(position.X)))
            {
                if (span.Start >= span.End) continue;
                AddMergedSpan(spans, new Interval1D(ContourIndexConversions.ToDouble(position.Y) + span.Start, ContourIndexConversions.ToDouble(position.Y) + span.End));
            }
        }
        return spans;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundAndMerge(InterceptsOnColumn(x));

    public double DistanceAtPoint(ContourPosition position)
    {
        if (position.Y >= Size.Height) return double.MaxValue;
        var row = ContourIndexConversions.ToInt32(position.Y, nameof(position));
        var distance = double.MaxValue;
        foreach (var daubIndex in daubsForLine[row])
        {
            var (daub, origin) = daubs[daubIndex];
            if ((nuint)origin.X > position.X) break;
            if ((nuint)origin.X + daub.FieldSize.Width <= position.X) continue;
            distance = RustFloatMath.Min(distance, daub.DistanceAtPoint(new ContourPosition(position.X - (nuint)origin.X, position.Y - (nuint)origin.Y)));
        }
        return distance;
    }

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private int[][] CalculateDaubsForColumn()
    {
        var ordered = Enumerable.Range(0, daubs.Length).OrderBy(index => daubs[index].Position.X).ToArray();
        var positions = ordered.Select(index =>
        {
            var (daub, position) = daubs[index];
            return new DaubPosition(
                ContourIndexConversions.ToInt32(position.X),
                checked(ContourIndexConversions.ToInt32(position.X) + ContourIndexConversions.ToInt32(daub.FieldSize.Width)),
                ContourIndexConversions.ToInt32(position.Y),
                checked(ContourIndexConversions.ToInt32(position.Y) + ContourIndexConversions.ToInt32(daub.FieldSize.Height)));
        }).ToArray();
        var columns = CreateDaubsForPositions(positions, ContourIndexConversions.ToInt32(Size.Width, nameof(Size)));
        for (var x = 0; x < columns.Length; x++)
            for (var index = 0; index < columns[x].Length; index++)
                columns[x][index] = ordered[columns[x][index]];
        return columns;
    }

    private static int[][] CreateDaubsForPositions(DaubPosition[] positions, int size)
    {
        var result = new int[size][];
        var current = new List<int>();
        var nextDaub = 0;
        for (var position = 0; position < size; position++)
        {
            current.RemoveAll(index => positions[index].End <= position);
            var newlyActive = new List<int>();
            while (nextDaub < positions.Length && positions[nextDaub].Start == position)
                newlyActive.Add(nextDaub++);
            // Rust's slice::sort_by is stable, preserving source order when daubs
            // share the same covered-pixel start.
            newlyActive = newlyActive.OrderBy(index => positions[index].CoveredStart).ToList();

            if (current.Count == 0) current = newlyActive;
            else if (newlyActive.Count > 0)
            {
                var merged = new List<int>(current.Count + newlyActive.Count);
                var currentIndex = 0;
                var newIndex = 0;
                while (currentIndex < current.Count || newIndex < newlyActive.Count)
                {
                    if (currentIndex >= current.Count) merged.Add(newlyActive[newIndex++]);
                    else if (newIndex >= newlyActive.Count) merged.Add(current[currentIndex++]);
                    else if (positions[current[currentIndex]].CoveredStart < positions[newlyActive[newIndex]].CoveredStart)
                        merged.Add(current[currentIndex++]);
                    else merged.Add(newlyActive[newIndex++]);
                }
                current = merged;
            }
            result[position] = current.ToArray();
        }
        return result;
    }

    private static void AddMergedSpan(List<Interval1D> spans, Interval1D span)
    {
        if (spans.Count == 0 || Math.Floor(spans[^1].End) < Math.Ceiling(span.Start))
        {
            spans.Add(span);
            return;
        }

        for (var index = spans.Count - 1; index >= 0; index--)
        {
            var existing = spans[index];
            if (Math.Floor(existing.End) < Math.Ceiling(span.Start))
            {
                spans.Insert(index + 1, span);
                return;
            }
            if (Math.Floor(existing.Start) <= Math.Ceiling(span.End) && Math.Ceiling(existing.End) >= Math.Floor(span.Start))
            {
                var merged = new Interval1D(RustFloatMath.Min(existing.Start, span.Start), RustFloatMath.Max(existing.End, span.End));
                spans[index] = merged;
                if (span.Start < existing.Start)
                {
                    for (var previous = index - 1; previous >= 0; previous--)
                    {
                        if (spans[previous].Start <= merged.End && spans[previous].End >= merged.Start)
                        {
                            merged = new Interval1D(RustFloatMath.Min(merged.Start, spans[previous].Start), RustFloatMath.Max(merged.End, spans[previous].End));
                            spans[index] = merged;
                            spans.RemoveAt(previous);
                            index--;
                        }
                        else break;
                    }
                }
                return;
            }
        }
        spans.Insert(0, span);
    }

    private static IReadOnlyList<Interval1D> RoundAndMerge(IEnumerable<Interval1D> spans)
    {
        var result = new List<Interval1D>();
        foreach (var span in spans)
        {
            var rounded = new Interval1D(Math.Ceiling(span.Start), Math.Ceiling(span.End));
            if (rounded.IsEmpty) continue;
            if (result.Count > 0 && result[^1].End >= rounded.Start)
                result[^1] = result[^1] with { End = rounded.End };
            else result.Add(rounded);
        }
        return result;
    }
}
