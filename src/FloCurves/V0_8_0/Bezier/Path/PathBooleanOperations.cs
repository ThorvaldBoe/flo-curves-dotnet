using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>The inside and outside contours produced by cutting one path set with another.</summary>
public sealed class PathCutResult<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    public IReadOnlyList<BezierPath<TPoint>> InteriorPath { get; set; }
    public IReadOnlyList<BezierPath<TPoint>> ExteriorPath { get; set; }

    public PathCutResult(IReadOnlyList<BezierPath<TPoint>> interiorPath,
        IReadOnlyList<BezierPath<TPoint>> exteriorPath)
        => (InteriorPath, ExteriorPath) = (interiorPath, exteriorPath);
}

/// <summary>The overlap and non-overlapping contours from two path sets.</summary>
public sealed class PathFullIntersectionResult<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    public IReadOnlyList<BezierPath<TPoint>> IntersectingPath { get; set; }
    public IReadOnlyList<BezierPath<TPoint>> ExteriorPath1 { get; set; }
    public IReadOnlyList<BezierPath<TPoint>> ExteriorPath2 { get; set; }

    public PathFullIntersectionResult(IReadOnlyList<BezierPath<TPoint>> intersectingPath,
        IReadOnlyList<BezierPath<TPoint>> exteriorPath1, IReadOnlyList<BezierPath<TPoint>> exteriorPath2)
        => (IntersectingPath, ExteriorPath1, ExteriorPath2) = (intersectingPath, exteriorPath1, exteriorPath2);

    public PathFullIntersectionResult<TPoint> Clone()
        => new(IntersectingPath.Select(path => path.Clone()).ToArray(),
            ExteriorPath1.Select(path => path.Clone()).ToArray(),
            ExteriorPath2.Select(path => path.Clone()).ToArray());
}

/// <summary>Boolean operations over closed 0.8.0 Bézier path sets.</summary>
public static partial class PathBooleanOperations
{
    /// <summary>Adds multiple path sets in one even-odd ray-casting pass.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathAddChain<TPoint>(
        IEnumerable<IEnumerable<IBezierPath<TPoint>>> pathSets, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(pathSets);
        var graph = new GraphPath<TPoint, PathLabel>();
        uint label = 0;
        foreach (var paths in pathSets)
        {
            var materialized = Materialize(paths, nameof(pathSets));
            var nextGraph = GraphPath<TPoint, PathLabel>.FromMergedPaths(
                materialized.Select(path => (path, new PathLabel(label))));
            graph = graph.Collide(nextGraph, accuracy);
            label++;
        }
        graph.Round(accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => (count & 1) != 0));
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Returns the even-odd union of two path sets.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathAdd<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = MergeAndCollide(first, second, accuracy);
        graph.SetExteriorByAdding();
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Returns the even-odd intersection of two path sets.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathIntersect<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = MergeAndCollide(first, second, accuracy);
        graph.SetExteriorByIntersecting();
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Subtracts the even-odd fill of the second path set from the first.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathSubtract<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = MergeAndCollide(first, second, accuracy);
        graph.SetExteriorBySubtracting();
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Splits the first path set into portions inside and outside the second path set.</summary>
    public static PathCutResult<TPoint> PathCut<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0)
            return new(Array.Empty<BezierPath<TPoint>>(), Array.Empty<BezierPath<TPoint>>());
        if (second.Length == 0)
            return new(Array.Empty<BezierPath<TPoint>>(), Copy(first));

        var graph = MergeAndCollide(first, second, accuracy);
        graph.SetExteriorByIntersecting();
        graph.HealExteriorGaps();
        var interior = graph.ExteriorPaths();
        graph.ResetEdgeKinds();
        graph.SetExteriorBySubtracting();
        graph.HealExteriorGaps();
        return new(interior, graph.ExteriorPaths());
    }

    /// <summary>Returns the intersection and each input's exterior remainder.</summary>
    public static PathFullIntersectionResult<TPoint> PathFullIntersect<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0)
            return new(Array.Empty<BezierPath<TPoint>>(), Array.Empty<BezierPath<TPoint>>(), Copy(second));
        if (second.Length == 0)
            return new(Array.Empty<BezierPath<TPoint>>(), Copy(first), Array.Empty<BezierPath<TPoint>>());

        var graph = MergeAndCollide(first, second, accuracy);
        graph.SetExteriorByIntersecting();
        graph.HealExteriorGaps();
        var intersecting = graph.ExteriorPaths();
        graph.ResetEdgeKinds();
        graph.SetExteriorBySubtracting();
        graph.HealExteriorGaps();
        var exterior1 = graph.ExteriorPaths();

        var reverseGraph = GraphPath<TPoint, PathLabel>.FromMergedPaths(second.Select(path => (path, new PathLabel(0))))
            .Collide(GraphPath<TPoint, PathLabel>.FromMergedPaths(first.Select(path => (path, new PathLabel(1)))), accuracy);
        reverseGraph.Round(accuracy);
        reverseGraph.SetExteriorBySubtracting();
        reverseGraph.HealExteriorGaps();
        return new(intersecting, exterior1, reverseGraph.ExteriorPaths());
    }

    /// <summary>Removes non-zero-winding interior edges from a self-intersecting path set.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathRemoveInteriorPoints<TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var source = Materialize(paths, nameof(paths));
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(source.Select(path => (path, new PathLabel(0))));
        graph.SelfCollide(accuracy);
        graph.Round(accuracy);
        graph.SetExteriorByRemovingInteriorPoints();
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Returns all even-odd exterior loops after splitting self-intersections and overlaps.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathRemoveOverlappedPoints<TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var source = Materialize(paths, nameof(paths));
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(source.Select(path => (path, new PathLabel(0))));
        graph.SelfCollide(accuracy);
        graph.Round(accuracy);
        graph.SetExteriorByAdding();
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    private static GraphPath<TPoint, PathLabel> MergeAndCollide<TPoint>(IReadOnlyList<IBezierPath<TPoint>> first,
        IReadOnlyList<IBezierPath<TPoint>> second, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(first.Select(path => (path, new PathLabel(0))));
        var secondGraph = GraphPath<TPoint, PathLabel>.FromMergedPaths(second.Select(path => (path, new PathLabel(1))));
        graph = graph.Collide(secondGraph, accuracy);
        graph.Round(accuracy);
        return graph;
    }

    private static IBezierPath<TPoint>[] Materialize<TPoint>(IEnumerable<IBezierPath<TPoint>> paths, string parameterName)
        where TPoint : struct, ICoordinate<TPoint>
    {
        ArgumentNullException.ThrowIfNull(paths, parameterName);
        return paths.ToArray();
    }

    private static IReadOnlyList<BezierPath<TPoint>> Copy<TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, ICoordinate<TPoint>
        => paths.Select(BezierPath<TPoint>.FromPath).ToArray();
}
