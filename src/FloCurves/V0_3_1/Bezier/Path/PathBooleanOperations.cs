using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Boolean operations following the path graph and ray rules from flo_curves 0.3.1.</summary>
public static class PathBooleanOperations
{
    /// <summary>Returns the even-odd union of two sets of closed paths.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathAdd<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = Collide(first, second, accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => (count & 1) != 0));
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Returns the even-odd intersection of two sets of closed paths.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathIntersect<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = Collide(first, second, accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 && (crossings[1] & 1) != 0);
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Subtracts the even-odd fill of the second path set from the first.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathSubtract<TPoint>(IEnumerable<IBezierPath<TPoint>> path1,
        IEnumerable<IBezierPath<TPoint>> path2, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var first = Materialize(path1, nameof(path1));
        var second = Materialize(path2, nameof(path2));
        if (first.Length == 0) return Copy(second);
        if (second.Length == 0) return Copy(first);
        var graph = Collide(first, second, accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 && (crossings[1] & 1) == 0);
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Adds multiple path sets in one graph and ray-classification pass.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathAddChain<TPoint>(
        IEnumerable<IEnumerable<IBezierPath<TPoint>>> pathSets, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(pathSets);
        var graph = new GraphPath<TPoint, PathLabel>();
        uint label = 0;
        foreach (var pathSet in pathSets)
        {
            var paths = Materialize(pathSet, nameof(pathSets));
            var next = GraphPath<TPoint, PathLabel>.FromMergedPaths(paths.Select(path =>
                ((IBezierPath<TPoint>)path, Label(path, label))));
            graph = graph.Collide(next, accuracy);
            label++;
        }
        graph.Round(accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => (count & 1) != 0));
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Removes interior edges using the non-zero winding rule.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathRemoveInteriorPoints<TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var source = Materialize(paths, nameof(paths));
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(source.Select(path =>
            ((IBezierPath<TPoint>)path, Label(path, 0))));
        graph.SelfCollide(accuracy);
        graph.Round(accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => count != 0));
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    /// <summary>Removes obscured edges using the even-odd winding rule.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> PathRemoveOverlappedPoints<TPoint>(
        IEnumerable<IBezierPath<TPoint>> paths, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var source = Materialize(paths, nameof(paths));
        if (source.Length == 0) return Array.Empty<BezierPath<TPoint>>();
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(source.Select(path =>
            ((IBezierPath<TPoint>)path, Label(path, 0))));
        graph.SelfCollide(accuracy);
        graph.Round(accuracy);
        graph.SetEdgeKindsByRayCasting(crossings => crossings.Any(count => (count & 1) != 0));
        graph.HealExteriorGaps();
        return graph.ExteriorPaths();
    }

    private static GraphPath<TPoint, PathLabel> Collide<TPoint>(IReadOnlyList<BezierPath<TPoint>> first,
        IReadOnlyList<BezierPath<TPoint>> second, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var graph = GraphPath<TPoint, PathLabel>.FromMergedPaths(first.Select(path =>
            ((IBezierPath<TPoint>)path, Label(path, 0))));
        var secondGraph = GraphPath<TPoint, PathLabel>.FromMergedPaths(second.Select(path =>
            ((IBezierPath<TPoint>)path, Label(path, 1))));
        graph = graph.Collide(secondGraph, accuracy);
        graph.Round(accuracy);
        return graph;
    }

    private static PathLabel Label<TPoint>(BezierPath<TPoint> path, uint number) where TPoint : ICoordinate2D<TPoint>
        => new(number, path.IsClockwise() ? PathDirection.Clockwise : PathDirection.Anticlockwise);

    private static BezierPath<TPoint>[] Materialize<TPoint>(IEnumerable<IBezierPath<TPoint>> paths, string parameterName)
        where TPoint : ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(paths, parameterName);
        return paths.Select(BezierPath<TPoint>.FromPath).ToArray();
    }

    private static IReadOnlyList<BezierPath<TPoint>> Copy<TPoint>(IEnumerable<BezierPath<TPoint>> paths)
        where TPoint : ICoordinate<TPoint>
        => paths.Select(BezierPath<TPoint>.FromPath).ToArray();
}
