using V080ColumnScaled = FloCurves.V0_8_0.Vectorize.ScaledColumnContour<FloCurves.V0_8_0.Vectorize.IColumnSampledContour>;
using V080Scaled = FloCurves.V0_8_0.Vectorize.ScaledContour<FloCurves.V0_8_0.Vectorize.ISampledContour>;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A sampled contour transformed by a scale and fractional offset.</summary>
public sealed class ScaledContour<TContour> : ISampledContour
    where TContour : ISampledContour
{
    private readonly TContour sourceContour;
    private readonly V080Scaled implementation;

    public ScaledContour(TContour contour, double scaleFactor, (double X, double Y) offset)
    {
        sourceContour = contour ?? throw new ArgumentNullException(nameof(contour));
        implementation = new V080Scaled(VectorizeAdapters.ToV080(contour), scaleFactor, offset);
    }

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public TContour SourceContour => sourceContour;
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

/// <summary>A scaled sampled contour whose source supports both row and column queries.</summary>
public sealed class ScaledColumnContour<TContour> : IColumnSampledContour
    where TContour : IColumnSampledContour
{
    private readonly TContour sourceContour;
    private readonly V080ColumnScaled implementation;

    public ScaledColumnContour(TContour contour, double scaleFactor, (double X, double Y) offset)
    {
        sourceContour = contour ?? throw new ArgumentNullException(nameof(contour));
        implementation = new V080ColumnScaled(VectorizeAdapters.ToV080(contour), scaleFactor, offset);
    }

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public TContour SourceContour => sourceContour;
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnColumn(x));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}
