using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Caller-selected path-factory adapters for the pinned 0.8.0 stroker.</summary>
public static partial class PathStroking
{
    public static IReadOnlyList<TPath> StrokePath<TPath, TPoint>(IBezierPath<TPoint> path,
        double width, StrokeOptions? options = null)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => StrokePath(path, width, options)
            .Select(strokedPath => TPath.FromPath(strokedPath)).ToArray();
}
