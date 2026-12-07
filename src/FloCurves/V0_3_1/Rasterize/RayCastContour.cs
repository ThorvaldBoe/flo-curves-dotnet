using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>A sampled contour defined by a function that returns filled row spans.</summary>
public sealed class RayCastContour : ISampledContour
{
    private readonly Func<double, IReadOnlyList<Interval1D>> interceptFunction;
    private readonly FloCurves.V0_8_0.Rasterize.RayCastContour implementation;

    public RayCastContour(Func<double, IReadOnlyList<Interval1D>> interceptFunction, ContourSize size)
        : this(interceptFunction, size, 1d) { }

    private RayCastContour(Func<double, IReadOnlyList<Interval1D>> interceptFunction, ContourSize size, double scale)
    {
        ArgumentNullException.ThrowIfNull(interceptFunction);
        this.interceptFunction = interceptFunction;
        Size = size;
        implementation = new FloCurves.V0_8_0.Rasterize.RayCastContour(
            y => RasterizeAdapters.ToV080(interceptFunction(y)), RasterizeAdapters.ToV080(size)).WithScale(scale);
    }

    public ContourSize Size { get; }
    public RayCastContour WithScale(double scale) => new(interceptFunction, Size, scale);

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.InterceptsOnLine(y));

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(edge =>
            (RasterizeAdapters.FromV080(edge.Position), new ContourCell(edge.Cell.Value)));
}
