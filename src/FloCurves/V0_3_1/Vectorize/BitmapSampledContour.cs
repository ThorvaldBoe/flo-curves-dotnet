using V080BoolContour = FloCurves.V0_8_0.Vectorize.BoolSampledContour;
using V080U8Contour = FloCurves.V0_8_0.Vectorize.U8SampledContour;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A sampled contour backed by Boolean inside/outside values.</summary>
public sealed class BoolSampledContour : ISampledContour
{
    private readonly V080BoolContour implementation;

    public BoolSampledContour(ContourSize size, IEnumerable<bool> samples)
        => implementation = new V080BoolContour(VectorizeAdapters.ToV080(size), samples);

    public ContourSize Size
    {
        get => VectorizeAdapters.FromV080(implementation.Size);
        set => implementation.Size = VectorizeAdapters.ToV080(value);
    }
    public List<bool> Samples { get => implementation.Samples; set => implementation.Samples = value; }
    public bool PointIsInside(ContourPosition position)
        => position.X < 0 || position.Y < 0
            ? false
            : implementation.PointIsInside(VectorizeAdapters.ToV080(position));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (VectorizeAdapters.FromV080(item.Position), new ContourCell(item.Cell.Value)));
}

/// <summary>A sampled contour backed by byte values, where nonzero samples are inside.</summary>
public sealed class U8SampledContour : ISampledContour
{
    private readonly V080U8Contour implementation;

    public U8SampledContour(ContourSize size, IEnumerable<byte> samples)
        => implementation = new V080U8Contour(VectorizeAdapters.ToV080(size), samples);

    public ContourSize Size
    {
        get => VectorizeAdapters.FromV080(implementation.Size);
        set => implementation.Size = VectorizeAdapters.ToV080(value);
    }
    public List<byte> Samples { get => implementation.Samples; set => implementation.Samples = value; }
    public bool PointIsInside(ContourPosition position)
        => position.X < 0 || position.Y < 0
            ? false
            : implementation.PointIsInside(VectorizeAdapters.ToV080(position));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (VectorizeAdapters.FromV080(item.Position), new ContourCell(item.Cell.Value)));
}
