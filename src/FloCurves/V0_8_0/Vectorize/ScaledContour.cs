using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A sampled contour whose coordinates and bounds are transformed by a scale and fractional offset.</summary>
public class ScaledContour<TContour> : ISampledContour where TContour : ISampledContour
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
    private protected TContour SourceContour => contour;
    private protected double ScaleFactor => scaleFactor;
    private protected double OffsetX => offsetX;
    private protected double OffsetY => offsetY;

    /// <summary>Copies this wrapper using the caller-provided clone operation for its generic source contour.</summary>
    public ScaledContour<TContour> Clone(Func<TContour, TContour> cloneContour)
    {
        ArgumentNullException.ThrowIfNull(cloneContour);
        return new ScaledContour<TContour>(cloneContour(contour), scaleFactor, (offsetX, offsetY));
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var sourceY = (y - offsetY) / scaleFactor;
        return contour.InterceptsOnLine(sourceY)
            .Select(span => new Interval1D(span.Start * scaleFactor + offsetX, span.End * scaleFactor + offsetX))
            .ToArray();
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    protected static IReadOnlyList<Interval1D> RoundAndMerge(IEnumerable<Interval1D> spans)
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

/// <summary>A scaled contour with column queries when its source contour supports them.</summary>
public sealed class ScaledColumnContour<TContour> : ScaledContour<TContour>, IColumnSampledContour
    where TContour : IColumnSampledContour
{
    public ScaledColumnContour(TContour contour, double scaleFactor, (double X, double Y) offset)
        : base(contour, scaleFactor, offset) { }

    /// <summary>Copies this column-capable wrapper using the caller-provided source clone operation.</summary>
    public new ScaledColumnContour<TContour> Clone(Func<TContour, TContour> cloneContour)
    {
        ArgumentNullException.ThrowIfNull(cloneContour);
        return new ScaledColumnContour<TContour>(cloneContour(SourceContour), ScaleFactor, (OffsetX, OffsetY));
    }

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
    {
        var sourceX = (x - OffsetX) / ScaleFactor;
        return SourceContour.InterceptsOnColumn(sourceX)
            .Select(span => new Interval1D(span.Start * ScaleFactor + OffsetY, span.End * ScaleFactor + OffsetY))
            .ToArray();
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundAndMerge(InterceptsOnColumn(x));
}
