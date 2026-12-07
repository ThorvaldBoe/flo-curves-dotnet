using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>A scan-converted 0.3.1 contour generated from Bézier paths.</summary>
public sealed class PathContour<TPoint> : IColumnSampledContour where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly FloCurves.V0_8_0.Rasterize.PathContour<TPoint> implementation;

    private PathContour(FloCurves.V0_8_0.Rasterize.PathContour<TPoint> implementation)
        => this.implementation = implementation;

    internal static PathContour<TPoint> FromImplementation(FloCurves.V0_8_0.Rasterize.PathContour<TPoint> implementation)
        => new(implementation);

    public ContourSize Size => RasterizeAdapters.FromV080(implementation.Size);

    public static PathContour<TPoint> FromPath(IEnumerable<IBezierPath<TPoint>> paths, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).Cast<FloCurves.V0_8_0.Bezier.Path.IBezierPath<TPoint>>();
        return new PathContour<TPoint>(FloCurves.V0_8_0.Rasterize.PathContour<TPoint>.FromPath(
            v080Paths, RasterizeAdapters.ToV080(size)));
    }

    /// <summary>Centers paths into a contour and returns the offset needed to recover source coordinates.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath(
        IReadOnlyList<BezierPath<TPoint>> paths, int border)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).ToArray();
        var (contour, offset) = FloCurves.V0_8_0.Rasterize.PathContour<TPoint>.CenterPath(v080Paths, border);
        return (new PathContour<TPoint>(contour), offset);
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.InterceptsOnLine(y));

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
        => RasterizeAdapters.FromV080(implementation.InterceptsOnColumn(x));

    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x)
        => RasterizeAdapters.FromV080(implementation.RoundedInterceptsOnColumn(x));

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(edge =>
            (RasterizeAdapters.FromV080(edge.Position), new ContourCell(edge.Cell.Value)));
}
