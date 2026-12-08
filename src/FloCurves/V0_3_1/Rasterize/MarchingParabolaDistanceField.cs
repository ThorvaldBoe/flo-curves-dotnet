using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;
using FloCurves.V0_3_1.Geometry;
using FloCurves.Supplemental.V0_3_1.Vectorize;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>A signed squared-distance raster built with the 0.3.1 marching-parabolas transform.</summary>
public sealed class MarchingParabolaDistanceField : ISampledContour
{
    private readonly FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField implementation;

    private MarchingParabolaDistanceField(FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField implementation)
        => this.implementation = implementation;

    public ContourSize Size => RasterizeAdapters.FromV080(implementation.Size);
    internal IReadOnlyList<double> SquaredDistances => implementation.SquaredDistances;

    public static MarchingParabolaDistanceField FromIntercepts(nuint width, nuint height,
        Func<double, IEnumerable<Interval1D>> interceptsForX,
        Func<double, IEnumerable<Interval1D>> interceptsForY)
    {
        ArgumentNullException.ThrowIfNull(interceptsForX);
        ArgumentNullException.ThrowIfNull(interceptsForY);
        var field = FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField.FromIntercepts(
            checked((nuint)width), checked((nuint)height),
            x => RasterizeAdapters.ToV080(interceptsForX(x)),
            y => RasterizeAdapters.ToV080(interceptsForY(y)));
        return new MarchingParabolaDistanceField(field);
    }

    /// <summary>Builds a field using .NET signed dimensions, rejecting negative values.</summary>
    public static MarchingParabolaDistanceField FromIntercepts(int width, int height,
        Func<double, IEnumerable<Interval1D>> interceptsForX,
        Func<double, IEnumerable<Interval1D>> interceptsForY)
    {
        if (width < 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height < 0) throw new ArgumentOutOfRangeException(nameof(height));
        return FromIntercepts((nuint)width, (nuint)height, interceptsForX, interceptsForY);
    }

    public static MarchingParabolaDistanceField FromPathRegion<TPoint>(double xOrigin, double yOrigin,
        nuint width, nuint height, IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).Cast<FloCurves.V0_8_0.Bezier.Path.IBezierPath<TPoint>>();
        return new MarchingParabolaDistanceField(
            FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField.FromPathRegion(
                xOrigin, yOrigin, checked((nuint)width), checked((nuint)height), v080Paths));
    }

    /// <summary>Builds a field using .NET signed dimensions, rejecting negative values.</summary>
    public static MarchingParabolaDistanceField FromPathRegion<TPoint>(double xOrigin, double yOrigin,
        int width, int height, IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (width < 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height < 0) throw new ArgumentOutOfRangeException(nameof(height));
        return FromPathRegion(xOrigin, yOrigin, (nuint)width, (nuint)height, paths);
    }

    public static (MarchingParabolaDistanceField Field, Coord2 Origin) FromPath<TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).Cast<FloCurves.V0_8_0.Bezier.Path.IBezierPath<TPoint>>();
        var (field, origin) = FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField.FromPath(v080Paths);
        return (new MarchingParabolaDistanceField(field), origin);
    }

    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(RasterizeAdapters.ToV080(position));

    public bool PointIsInside(ContourPosition position)
        => implementation.PointIsInside(RasterizeAdapters.ToV080(position));

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.InterceptsOnLine(y));

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
        => RasterizeAdapters.FromV080(implementation.InterceptsOnColumn(x));

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => RasterizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(edge =>
            (RasterizeAdapters.FromV080(edge.Position), new ContourCell(edge.Cell.Value)));
}
