using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Caller-selected path-factory adapters for 0.3.1 path arithmetic.</summary>
public static partial class PathBooleanOperations
{
    public static IReadOnlyList<TPath> PathAdd<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathAdd(path1, path2, accuracy));

    public static IReadOnlyList<TPath> PathIntersect<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathIntersect(path1, path2, accuracy));

    public static IReadOnlyList<TPath> PathSubtract<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathSubtract(path1, path2, accuracy));

    public static IReadOnlyList<TPath> PathAddChain<TPath, TPoint>(
        IEnumerable<IEnumerable<IBezierPath<TPoint>>> pathSets, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathAddChain(pathSets, accuracy));

    public static IReadOnlyList<TPath> PathRemoveInteriorPoints<TPath, TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathRemoveInteriorPoints(paths, accuracy));

    public static IReadOnlyList<TPath> PathRemoveOverlappedPoints<TPath, TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathRemoveOverlappedPoints(paths, accuracy));

    internal static IReadOnlyList<TPath> PathFactoryConversion<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => paths.Select(TPath.FromPath).ToArray();

    private static IReadOnlyList<TPath> Convert<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => PathFactoryConversion<TPath, TPoint>(paths);
}
