using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A path contour paired with an approximate signed distance field.</summary>
public sealed class PathDistanceField<TPoint> : ISampledSignedDistanceField<PathContour<TPoint>>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly MarchingParabolaDistanceField distanceField;

    private PathDistanceField(PathContour<TPoint> contour, MarchingParabolaDistanceField distanceField)
        => (AsContour, this.distanceField) = (contour, distanceField);

    public PathContour<TPoint> AsContour { get; }
    public ContourSize FieldSize => AsContour.Size;

    /// <summary>Creates a new distance-field wrapper sharing the immutable contour and field data.</summary>
    public PathDistanceField<TPoint> Clone() => new(AsContour, distanceField);

    public static PathDistanceField<TPoint> FromPath(IEnumerable<IBezierPath<TPoint>> paths, ContourSize size)
        => FromContour(PathContour<TPoint>.FromPath(paths, size));

    /// <summary>Centers paths into a distance field; add the returned offset to field coordinates to recover source coordinates.</summary>
    public static (PathDistanceField<TPoint> Field, TPoint Offset) CenterPath(IReadOnlyList<BezierPath<TPoint>> paths, nuint border)
        => CenterPath<BezierPath<TPoint>>(paths, border);

    /// <summary>Centers the paths using .NET signed border units, rejecting negative values.</summary>
    public static (PathDistanceField<TPoint> Field, TPoint Offset) CenterPath(IReadOnlyList<BezierPath<TPoint>> paths, int border)
    {
        if (border < 0) throw new ArgumentOutOfRangeException(nameof(border));
        return CenterPath(paths, (nuint)border);
    }

    /// <summary>Centers any self-typed path factory into a distance field and returns the source-coordinate offset.</summary>
    public static (PathDistanceField<TPoint> Field, TPoint Offset) CenterPath<TPath>(IReadOnlyList<TPath> paths, nuint border)
        where TPath : IBezierPathFactory<TPath, TPoint>
    {
        var (contour, offset) = PathContour<TPoint>.CenterPath<TPath>(paths, border);
        return (FromContour(contour), offset);
    }

    /// <summary>Centers any self-typed path factory using .NET signed border units, rejecting negative values.</summary>
    public static (PathDistanceField<TPoint> Field, TPoint Offset) CenterPath<TPath>(IReadOnlyList<TPath> paths, int border)
        where TPath : IBezierPathFactory<TPath, TPoint>
    {
        if (border < 0) throw new ArgumentOutOfRangeException(nameof(border));
        return CenterPath<TPath>(paths, (nuint)border);
    }

    public double DistanceAtPoint(ContourPosition position) => distanceField.DistanceAtPoint(position);

    private static PathDistanceField<TPoint> FromContour(PathContour<TPoint> contour)
    {
        var size = contour.Size;
        var field = MarchingParabolaDistanceField.FromIntercepts(size.Width, size.Height,
            x => contour.InterceptsOnColumn(x),
            y => contour.InterceptsOnLine(y));
        return new PathDistanceField<TPoint>(contour, field);
    }
}
