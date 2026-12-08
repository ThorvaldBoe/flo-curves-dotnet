using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A bilinearly filtered, scaled signed-distance field with a fractional raster offset.</summary>
public class ScaledDistanceField<TDistanceField> : ISampledContour,
    ISampledSignedDistanceField<ScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<ISampledContour>
{
    private readonly TDistanceField distanceField;
    private readonly double scaleFactor;
    private readonly double offsetX;
    private readonly double offsetY;
    private readonly ScaledContour<ISampledContour> contour;

    public ScaledDistanceField(TDistanceField distanceField, double scaleFactor, (double X, double Y) offset)
    {
        this.distanceField = distanceField;
        this.scaleFactor = scaleFactor;
        (offsetX, offsetY) = offset;
        Size = new ContourSize(
            ToSize(distanceField.FieldSize.Width * scaleFactor + offset.X),
            ToSize(distanceField.FieldSize.Height * scaleFactor + offset.Y));
        contour = new ScaledContour<ISampledContour>(distanceField.AsContour, scaleFactor, offset);
    }

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public ScaledDistanceField<TDistanceField> AsContour => this;
    internal TDistanceField SourceDistanceField => distanceField;

    public double DistanceAtPoint(ContourPosition position)
    {
        var x = (position.X - offsetX) / scaleFactor;
        var y = (position.Y - offsetY) / scaleFactor;
        var lowX = Math.Floor(x);
        var lowY = Math.Floor(y);
        var highX = lowX + 1d;
        var highY = lowY + 1d;

        var distanceLowLow = distanceField.DistanceAtPoint(new ContourPosition(ToIndex(lowX), ToIndex(lowY)));
        var distanceLowHigh = distanceField.DistanceAtPoint(new ContourPosition(ToIndex(lowX), ToIndex(highY)));
        var distanceHighLow = distanceField.DistanceAtPoint(new ContourPosition(ToIndex(highX), ToIndex(lowY)));
        var distanceHighHigh = distanceField.DistanceAtPoint(new ContourPosition(ToIndex(highX), ToIndex(highY)));

        var distanceXLow = ((highX - x) / (highX - lowX)) * distanceLowLow
            + ((x - lowX) / (highX - lowX)) * distanceHighLow;
        var distanceXHigh = ((highX - x) / (highX - lowX)) * distanceLowHigh
            + ((x - lowX) / (highX - lowX)) * distanceHighHigh;
        var distance = ((highY - y) / (highY - lowY)) * distanceXLow
            + ((y - lowY) / (highY - lowY)) * distanceXHigh;

        return distance * scaleFactor;
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => contour.InterceptsOnLine(y);
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => contour.RoundedInterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => contour.EdgeCellIterator();

    private static int ToIndex(double value)
        => double.IsNaN(value) || value <= 0d ? 0 : value >= int.MaxValue ? int.MaxValue : (int)value;

    private static int ToSize(double value)
        => double.IsNaN(value) || value <= 0d ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Ceiling(value);
}

/// <summary>A scaled distance field whose source contour supports column queries.</summary>
public sealed class ColumnScaledDistanceField<TDistanceField> : ScaledDistanceField<TDistanceField>,
    IColumnSampledContour,
    ISampledSignedDistanceField<ColumnScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly ScaledColumnContour<IColumnSampledContour> columnContour;

    public ColumnScaledDistanceField(TDistanceField distanceField, double scaleFactor, (double X, double Y) offset)
        : base(distanceField, scaleFactor, offset)
        => columnContour = new ScaledColumnContour<IColumnSampledContour>(distanceField.AsContour, scaleFactor, offset);

    public new ColumnScaledDistanceField<TDistanceField> AsContour => this;
    ColumnScaledDistanceField<TDistanceField> ISampledSignedDistanceField<ColumnScaledDistanceField<TDistanceField>>.AsContour => this;

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x) => columnContour.InterceptsOnColumn(x);
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => columnContour.RoundedInterceptsOnColumn(x);
}
