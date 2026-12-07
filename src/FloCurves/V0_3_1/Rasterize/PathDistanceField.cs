using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;
using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>A path contour paired with the 0.3.1 signed-distance field behavior.</summary>
public sealed class PathDistanceField<TPoint> : ISampledSignedDistanceField<PathContour<TPoint>>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly FloCurves.V0_8_0.Rasterize.PathDistanceField<TPoint> implementation;

    private PathDistanceField(FloCurves.V0_8_0.Rasterize.PathDistanceField<TPoint> implementation)
    {
        this.implementation = implementation;
        AsContour = PathContour<TPoint>.FromImplementation(implementation.AsContour);
    }

    public PathContour<TPoint> AsContour { get; }
    public ContourSize FieldSize => RasterizeAdapters.FromV080(implementation.FieldSize);

    public static PathDistanceField<TPoint> FromPath(IEnumerable<IBezierPath<TPoint>> paths, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).Cast<FloCurves.V0_8_0.Bezier.Path.IBezierPath<TPoint>>();
        return new PathDistanceField<TPoint>(FloCurves.V0_8_0.Rasterize.PathDistanceField<TPoint>.FromPath(
            v080Paths, RasterizeAdapters.ToV080(size)));
    }

    /// <summary>Centers paths into a distance field and returns the offset to recover source coordinates.</summary>
    public static (PathDistanceField<TPoint> Field, TPoint Offset) CenterPath(
        IReadOnlyList<BezierPath<TPoint>> paths, int border)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var v080Paths = paths.Select(RasterizeAdapters.ToV080Path).ToArray();
        var (field, offset) = FloCurves.V0_8_0.Rasterize.PathDistanceField<TPoint>.CenterPath(v080Paths, border);
        return (new PathDistanceField<TPoint>(field), offset);
    }

    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(RasterizeAdapters.ToV080(position));
}
