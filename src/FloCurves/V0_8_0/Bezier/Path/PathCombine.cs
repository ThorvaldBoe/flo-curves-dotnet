using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>A recursive description of a 0.8.0 path arithmetic expression.</summary>
public abstract record PathCombine<TPoint> where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>A path set used directly in a <see cref="PathCombine{TPoint}"/> expression.</summary>
public sealed record PathCombinePaths<TPoint>(IReadOnlyList<IBezierPath<TPoint>> Paths) : PathCombine<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>Removes the non-zero-winding interior of a path set.</summary>
public sealed record PathCombineRemoveInterior<TPoint>(IReadOnlyList<IBezierPath<TPoint>> Paths) : PathCombine<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>Adds the results of several path expressions.</summary>
public sealed record PathCombineAdd<TPoint>(IReadOnlyList<PathCombine<TPoint>> Operations) : PathCombine<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>Subtracts each following path expression from the first expression.</summary>
public sealed record PathCombineSubtract<TPoint>(IReadOnlyList<PathCombine<TPoint>> Operations) : PathCombine<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>Intersects the first expression with each following expression.</summary>
public sealed record PathCombineIntersect<TPoint>(IReadOnlyList<PathCombine<TPoint>> Operations) : PathCombine<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>;

/// <summary>Evaluates recursive path arithmetic descriptions.</summary>
public static class PathCombination
{
    public static IReadOnlyList<TPath> CombinePaths<TPath, TPoint>(PathCombine<TPoint> operation, double accuracy)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => PathBooleanOperations.PathFactoryConversion<TPath, TPoint>(CombinePaths(operation, accuracy));

    public static IReadOnlyList<BezierPath<TPoint>> CombinePaths<TPoint>(PathCombine<TPoint> operation, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(operation);
        return operation switch
        {
            PathCombinePaths<TPoint> paths => Copy(paths.Paths),
            PathCombineRemoveInterior<TPoint> paths => PathBooleanOperations.PathRemoveInteriorPoints(paths.Paths, accuracy),
            PathCombineAdd<TPoint> add => PathBooleanOperations.PathAddChain(
                add.Operations.Select(item => CombinePaths(item, accuracy).Cast<IBezierPath<TPoint>>()), accuracy),
            PathCombineSubtract<TPoint> subtract => CombineSequential(subtract.Operations, accuracy, subtract: true),
            PathCombineIntersect<TPoint> intersect => CombineSequential(intersect.Operations, accuracy, subtract: false),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }

    private static IReadOnlyList<BezierPath<TPoint>> CombineSequential<TPoint>(
        IReadOnlyList<PathCombine<TPoint>> operations, double accuracy, bool subtract)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (operations.Count == 0) return Array.Empty<BezierPath<TPoint>>();
        var result = CombinePaths(operations[0], accuracy);
        for (var index = 1; index < operations.Count; index++)
        {
            var next = CombinePaths(operations[index], accuracy);
            result = subtract
                ? PathBooleanOperations.PathSubtract<TPoint>(result, next, accuracy)
                : PathBooleanOperations.PathIntersect<TPoint>(result, next, accuracy);
        }
        return result;
    }

    private static IReadOnlyList<BezierPath<TPoint>> Copy<TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, ICoordinate<TPoint>
        => paths.Select(BezierPath<TPoint>.FromPath).ToArray();
}
