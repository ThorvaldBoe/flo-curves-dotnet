using FloCurves.Internal;
using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A row-sampled union distance field for daubs with any sampled-contour representation.</summary>
public sealed class SampledDaubBrushDistanceField<TDaub> : ISampledContour,
    ISampledSignedDistanceField<SampledDaubBrushDistanceField<TDaub>>
    where TDaub : ISampledSignedDistanceField<ISampledContour>
{
    private readonly (TDaub Daub, ContourPosition Position)[] daubs;
    private readonly int[][] daubsForLine;

    private SampledDaubBrushDistanceField(ContourSize size, (TDaub Daub, ContourPosition Position)[] daubs)
    {
        Size = size;
        this.daubs = daubs;
        var height = ContourIndexConversions.ToInt32(size.Height, nameof(size));
        daubsForLine = new int[height][];
        for (var y = 0; y < height; y++)
        {
            var row = (nuint)y;
            daubsForLine[y] = Enumerable.Range(0, daubs.Length)
                .Where(index => daubs[index].Position.Y <= row
                    && row < daubs[index].Position.Y + daubs[index].Daub.FieldSize.Height)
                .OrderBy(index => daubs[index].Position.X)
                .ThenByDescending(index => daubs[index].Position.Y)
                .ToArray();
        }
    }

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public SampledDaubBrushDistanceField<TDaub> AsContour => this;

    public static SampledDaubBrushDistanceField<TDaub> FromDaubs(
        IEnumerable<(TDaub Daub, ContourPosition Position)> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var daubs = source.ToArray();
        nuint width = 0;
        nuint height = 0;
        foreach (var (daub, position) in daubs)
        {
            ArgumentNullException.ThrowIfNull(daub);
            var daubWidth = checked(position.X + daub.FieldSize.Width);
            var daubHeight = checked(position.Y + daub.FieldSize.Height);
            width = width >= daubWidth ? width : daubWidth;
            height = height >= daubHeight ? height : daubHeight;
        }

        daubs = daubs.OrderBy(item => item.Position.Y).ToArray();
        _ = ContourIndexConversions.ToInt32(width, nameof(source));
        _ = ContourIndexConversions.ToInt32(height, nameof(source));
        return new SampledDaubBrushDistanceField<TDaub>(new ContourSize(width, height), daubs);
    }

    public double DistanceAtPoint(ContourPosition position)
    {
        if (position.Y >= Size.Height) return double.MaxValue;
        var row = ContourIndexConversions.ToInt32(position.Y, nameof(position));
        var distance = double.MaxValue;
        foreach (var index in daubsForLine[row])
        {
            var (daub, origin) = daubs[index];
            if ((nuint)origin.X > position.X) break;
            if ((nuint)origin.X + daub.FieldSize.Width <= position.X) continue;
            distance = RustFloatMath.Min(distance,
                daub.DistanceAtPoint(new ContourPosition(position.X - (nuint)origin.X, position.Y - (nuint)origin.Y)));
        }
        return distance;
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        if (!(y >= 0d && y < ContourIndexConversions.ToDouble(Size.Height))) return Array.Empty<Interval1D>();
        var spans = new List<Interval1D>();
        foreach (var index in daubsForLine[ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(y))])
        {
            var (daub, position) = daubs[index];
            foreach (var span in daub.AsContour.InterceptsOnLine(y - ContourIndexConversions.ToDouble(position.Y)))
            {
                if (span.Start >= span.End) continue;
                AddMergedSpan(spans, new Interval1D(ContourIndexConversions.ToDouble(position.X) + span.Start, ContourIndexConversions.ToDouble(position.X) + span.End));
            }
        }
        return spans;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
    {
        var result = new List<Interval1D>();
        foreach (var span in InterceptsOnLine(y))
        {
            var rounded = new Interval1D(Math.Ceiling(span.Start), Math.Ceiling(span.End));
            if (rounded.IsEmpty) continue;
            if (result.Count > 0 && result[^1].End >= rounded.Start)
                result[^1] = result[^1] with { End = rounded.End };
            else result.Add(rounded);
        }
        return result;
    }

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => InterceptScanEdgeIterator.Scan(this);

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
            if (Math.Floor(existing.Start) <= Math.Ceiling(span.End)
                && Math.Ceiling(existing.End) >= Math.Floor(span.Start))
            {
                var merged = new Interval1D(RustFloatMath.Min(existing.Start, span.Start),
                    RustFloatMath.Max(existing.End, span.End));
                spans[index] = merged;
                if (span.Start < existing.Start)
                {
                    for (var previous = index - 1; previous >= 0; previous--)
                    {
                        if (spans[previous].Start <= merged.End && spans[previous].End >= merged.Start)
                        {
                            merged = new Interval1D(RustFloatMath.Min(merged.Start, spans[previous].Start),
                                RustFloatMath.Max(merged.End, spans[previous].End));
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
}
