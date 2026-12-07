using V080F32Field = FloCurves.V0_8_0.Vectorize.F32SampledDistanceField;
using V080F64Field = FloCurves.V0_8_0.Vectorize.F64SampledDistanceField;
using V080U8Field = FloCurves.V0_8_0.Vectorize.U8SampledDistanceField;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A sampled signed field whose negative values identify points inside a shape.</summary>
public interface ISampledSignedDistanceField
{
    ContourSize FieldSize { get; }
    double DistanceAtPoint(ContourPosition position);
}

/// <summary>A signed distance field with a contour representation of its own.</summary>
public interface ISampledSignedDistanceField<out TContour> : ISampledSignedDistanceField
    where TContour : ISampledContour
{
    TContour AsContour { get; }
}

/// <summary>A row-major signed distance field stored as 32-bit floats.</summary>
public sealed class F32SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F32SampledDistanceField>
{
    private readonly V080F32Field implementation;

    public F32SampledDistanceField(ContourSize size, IEnumerable<float> samples)
        => implementation = new V080F32Field(VectorizeAdapters.ToV080(size), samples);

    public ContourSize Size
    {
        get => VectorizeAdapters.FromV080(implementation.Size);
        set => implementation.Size = VectorizeAdapters.ToV080(value);
    }
    public ContourSize FieldSize => Size;
    public F32SampledDistanceField AsContour => this;
    public List<float> Samples { get => implementation.Samples; set => implementation.Samples = value; }
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(ToV080(position));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
    private static FloCurves.V0_8_0.Vectorize.ContourPosition ToV080(ContourPosition position)
        => new(position.X, position.Y);
}

/// <summary>A row-major signed distance field stored as 64-bit floats.</summary>
public sealed class F64SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F64SampledDistanceField>
{
    private readonly V080F64Field implementation;

    public F64SampledDistanceField(ContourSize size, IEnumerable<double> samples)
        => implementation = new V080F64Field(VectorizeAdapters.ToV080(size), samples);

    public ContourSize Size
    {
        get => VectorizeAdapters.FromV080(implementation.Size);
        set => implementation.Size = VectorizeAdapters.ToV080(value);
    }
    public ContourSize FieldSize => Size;
    public F64SampledDistanceField AsContour => this;
    public List<double> Samples { get => implementation.Samples; set => implementation.Samples = value; }
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(new FloCurves.V0_8_0.Vectorize.ContourPosition(position.X, position.Y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

/// <summary>A row-major signed distance field stored as bytes, with distance equal to sample minus 127.</summary>
public sealed class U8SampledDistanceField : ISampledContour, ISampledSignedDistanceField<U8SampledDistanceField>
{
    private readonly V080U8Field implementation;

    public U8SampledDistanceField(ContourSize size, IEnumerable<byte> samples)
        => implementation = new V080U8Field(VectorizeAdapters.ToV080(size), samples);

    public ContourSize Size
    {
        get => VectorizeAdapters.FromV080(implementation.Size);
        set => implementation.Size = VectorizeAdapters.ToV080(value);
    }
    public ContourSize FieldSize => Size;
    public U8SampledDistanceField AsContour => this;
    public List<byte> Samples { get => implementation.Samples; set => implementation.Samples = value; }
    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(new FloCurves.V0_8_0.Vectorize.ContourPosition(position.X, position.Y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

/// <summary>Views a signed distance field as a contour, using negative distances as inside.</summary>
public sealed class ContourFromDistanceField<TDistanceField>(TDistanceField distanceField) : ISampledContour
    where TDistanceField : ISampledSignedDistanceField
{
    public TDistanceField DistanceField { get; } = distanceField ?? throw new ArgumentNullException(nameof(distanceField));
    public ContourSize Size => DistanceField.FieldSize;

    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
    {
        var row = double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
        var spans = new List<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D>();
        int? start = null;
        for (var x = 0; x < Size.Width; x++)
        {
            var inside = DistanceField.DistanceAtPoint(new ContourPosition(x, row)) < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside)
            {
                spans.Add(new(start.Value, x));
                start = null;
            }
        }
        if (start is not null) spans.Add(new(start.Value, Size.Width));
        return spans;
    }

    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => VectorizeAdapters.ScanEdges(this);
}
