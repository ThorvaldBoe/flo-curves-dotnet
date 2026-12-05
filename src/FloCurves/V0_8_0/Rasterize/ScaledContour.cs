using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A sampled contour whose coordinates and bounds are transformed by a scale and fractional offset.</summary>
public sealed class ScaledContour<TContour> : IColumnSampledContour where TContour : ISampledContour
{
    private readonly TContour contour;
    private readonly double scaleFactor;
    private readonly double offsetX;
    private readonly double offsetY;

    public ScaledContour(TContour contour, double scaleFactor, (double X, double Y) offset)
    {
        this.contour = contour;
        this.scaleFactor = scaleFactor;
        (offsetX, offsetY) = offset;
        Size = new ContourSize(
            ToSize(contour.Size.Width * scaleFactor + offset.X),
            ToSize(contour.Size.Height * scaleFactor + offset.Y));
    }

    public ContourSize Size { get; }
    public TContour SourceContour => contour;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var sourceY = (y - offsetY) / scaleFactor;
        return contour.InterceptsOnLine(sourceY)
            .Select(span => new Interval1D(span.Start * scaleFactor + offsetX, span.End * scaleFactor + offsetX))
            .ToArray();
    }

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
    {
        if (contour is not IColumnSampledContour columnContour)
            throw new NotSupportedException("The wrapped contour does not provide column intercepts.");
        var sourceX = (x - offsetX) / scaleFactor;
        return columnContour.InterceptsOnColumn(sourceX)
            .Select(span => new Interval1D(span.Start * scaleFactor + offsetY, span.End * scaleFactor + offsetY))
            .ToArray();
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundAndMerge(InterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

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

    private static int ToSize(double value)
        => double.IsNaN(value) || value <= 0d ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Ceiling(value);
}
