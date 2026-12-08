using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>The dynamically dispatched counterpart of Rust's <c>DynRayCastContour</c> alias.</summary>
public sealed class DynRayCastContour : ISampledContour
{
    private readonly RayCastContour contour;

    public DynRayCastContour(Func<double, IReadOnlyList<Interval1D>> interceptFunction, ContourSize size)
        : this(new RayCastContour(interceptFunction, size)) { }

    private DynRayCastContour(RayCastContour contour) => this.contour = contour;

    public ContourSize Size => contour.Size;

    public DynRayCastContour Clone() => new(contour.Clone());

    public DynRayCastContour Clone(
        Func<Func<double, IReadOnlyList<Interval1D>>, Func<double, IReadOnlyList<Interval1D>>> cloneInterceptFunction)
        => new(contour.Clone(cloneInterceptFunction));

    public DynRayCastContour WithScale(double scale) => new(contour.WithScale(scale));

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => contour.InterceptsOnLine(y);

    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => contour.RoundedInterceptsOnLine(y);

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => contour.EdgeCellIterator();
}
