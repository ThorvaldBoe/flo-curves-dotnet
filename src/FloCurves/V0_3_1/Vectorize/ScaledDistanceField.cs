using FloCurves.V0_3_1.Geometry;
using V080ISampledContour = FloCurves.V0_8_0.Vectorize.ISampledContour;
using V080IColumnSampledContour = FloCurves.V0_8_0.Vectorize.IColumnSampledContour;
using V080ISignedField = FloCurves.V0_8_0.Vectorize.ISampledSignedDistanceField<FloCurves.V0_8_0.Vectorize.ISampledContour>;
using V080IColumnSignedField = FloCurves.V0_8_0.Vectorize.ISampledSignedDistanceField<FloCurves.V0_8_0.Vectorize.IColumnSampledContour>;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A 0.3.1 signed distance field scaled with bilinear distance interpolation.</summary>
public sealed class ScaledDistanceField<TDistanceField> : ISampledContour,
    ISampledSignedDistanceField<ScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<ISampledContour>
{
    private readonly FloCurves.V0_8_0.Vectorize.ScaledDistanceField<V080DistanceFieldAdapter<TDistanceField>> implementation;

    public ScaledDistanceField(TDistanceField distanceField, double scaleFactor, (double X, double Y) offset)
        : this(new FloCurves.V0_8_0.Vectorize.ScaledDistanceField<V080DistanceFieldAdapter<TDistanceField>>(
            new V080DistanceFieldAdapter<TDistanceField>(distanceField), scaleFactor, offset)) { }

    internal ScaledDistanceField(
        FloCurves.V0_8_0.Vectorize.ScaledDistanceField<V080DistanceFieldAdapter<TDistanceField>> implementation)
        => this.implementation = implementation;

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public ContourSize FieldSize => Size;
    public ScaledDistanceField<TDistanceField> AsContour => this;
    internal TDistanceField SourceDistanceField => implementation.SourceDistanceField.Source;
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(new FloCurves.V0_8_0.Vectorize.ContourPosition(position.X, position.Y));
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

/// <summary>A scaled 0.3.1 distance field whose contour supports column queries.</summary>
public sealed class ColumnScaledDistanceField<TDistanceField> : IColumnSampledContour,
    ISampledSignedDistanceField<ColumnScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly FloCurves.V0_8_0.Vectorize.ColumnScaledDistanceField<V080ColumnDistanceFieldAdapter<TDistanceField>> implementation;

    public ColumnScaledDistanceField(TDistanceField distanceField, double scaleFactor, (double X, double Y) offset)
        : this(new FloCurves.V0_8_0.Vectorize.ColumnScaledDistanceField<V080ColumnDistanceFieldAdapter<TDistanceField>>(
            new V080ColumnDistanceFieldAdapter<TDistanceField>(distanceField), scaleFactor, offset)) { }

    internal ColumnScaledDistanceField(
        FloCurves.V0_8_0.Vectorize.ColumnScaledDistanceField<V080ColumnDistanceFieldAdapter<TDistanceField>> implementation)
        => this.implementation = implementation;

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public ContourSize FieldSize => Size;
    public ColumnScaledDistanceField<TDistanceField> AsContour => this;
    internal TDistanceField SourceDistanceField => implementation.SourceDistanceField.Source;
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(new FloCurves.V0_8_0.Vectorize.ContourPosition(position.X, position.Y));
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnColumn(x));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

internal sealed class V080DistanceFieldAdapter<TDistanceField>(TDistanceField source) : V080ISignedField
    where TDistanceField : ISampledSignedDistanceField<ISampledContour>
{
    public TDistanceField Source { get; } = source ?? throw new ArgumentNullException(nameof(source));
    public FloCurves.V0_8_0.Vectorize.ContourSize FieldSize => VectorizeAdapters.ToV080(Source.FieldSize);
    public double DistanceAtPoint(FloCurves.V0_8_0.Vectorize.ContourPosition position)
        => Source.DistanceAtPoint(new ContourPosition(position.X, position.Y));
    public V080ISampledContour AsContour => VectorizeAdapters.ToV080(Source.AsContour);
}

internal sealed class V080ColumnDistanceFieldAdapter<TDistanceField>(TDistanceField source) : V080IColumnSignedField
    where TDistanceField : ISampledSignedDistanceField<IColumnSampledContour>
{
    public TDistanceField Source { get; } = source ?? throw new ArgumentNullException(nameof(source));
    public FloCurves.V0_8_0.Vectorize.ContourSize FieldSize => VectorizeAdapters.ToV080(Source.FieldSize);
    public double DistanceAtPoint(FloCurves.V0_8_0.Vectorize.ContourPosition position)
        => Source.DistanceAtPoint(new ContourPosition(position.X, position.Y));
    public V080IColumnSampledContour AsContour => (V080IColumnSampledContour)VectorizeAdapters.ToV080(Source.AsContour);
}
