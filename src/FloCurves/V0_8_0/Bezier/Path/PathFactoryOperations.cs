using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Caller-selected path-factory adapters for 0.8.0 path arithmetic.</summary>
public static partial class PathBooleanOperations
{
    public static IReadOnlyList<TPath> PathAddChain<TPath, TPoint>(
        IEnumerable<IEnumerable<IBezierPath<TPoint>>> pathSets, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Convert<TPath, TPoint>(PathAddChain(pathSets, accuracy));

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

    public static PathCutResult<TPath, TPoint> PathCut<TPath, TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = PathCut(path1, path2, accuracy);
        return new(Convert<TPath, TPoint>(result.InteriorPath), Convert<TPath, TPoint>(result.ExteriorPath));
    }

    public static PathFullIntersectionResult<TPath, TPoint> PathFullIntersect<TPath, TPoint>(
        IEnumerable<IBezierPath<TPoint>> path1, IEnumerable<IBezierPath<TPoint>> path2, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = PathFullIntersect(path1, path2, accuracy);
        return new(Convert<TPath, TPoint>(result.IntersectingPath),
            Convert<TPath, TPoint>(result.ExteriorPath1), Convert<TPath, TPoint>(result.ExteriorPath2));
    }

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

public sealed class PathCutResult<TPath, TPoint> where TPath : IBezierPathFactory<TPath, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    public IReadOnlyList<TPath> InteriorPath { get; set; }
    public IReadOnlyList<TPath> ExteriorPath { get; set; }

    public PathCutResult(IReadOnlyList<TPath> interiorPath, IReadOnlyList<TPath> exteriorPath)
        => (InteriorPath, ExteriorPath) = (interiorPath, exteriorPath);
}

public sealed class PathFullIntersectionResult<TPath, TPoint> where TPath : IBezierPathFactory<TPath, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    public IReadOnlyList<TPath> IntersectingPath { get; set; }
    public IReadOnlyList<TPath> ExteriorPath1 { get; set; }
    public IReadOnlyList<TPath> ExteriorPath2 { get; set; }

    public PathFullIntersectionResult(IReadOnlyList<TPath> intersectingPath,
        IReadOnlyList<TPath> exteriorPath1, IReadOnlyList<TPath> exteriorPath2)
        => (IntersectingPath, ExteriorPath1, ExteriorPath2) = (intersectingPath, exteriorPath1, exteriorPath2);

    public PathFullIntersectionResult<TPath, TPoint> Clone()
        => new(IntersectingPath.Select(path => path.Clone()).ToArray(),
            ExteriorPath1.Select(path => path.Clone()).ToArray(),
            ExteriorPath2.Select(path => path.Clone()).ToArray());
}
