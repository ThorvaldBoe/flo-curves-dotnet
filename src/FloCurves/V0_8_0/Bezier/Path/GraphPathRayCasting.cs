using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Label identifying an input perimeter when classifying a merged graph.</summary>
public struct PathLabel
{
    public uint Number { get; set; }

    public PathLabel(uint number) => Number = number;
}

/// <summary>Ray-based edge classification operations for 0.8.0 graph paths.</summary>
public static class GraphPathRayCasting
{
    /// <summary>Marks edges exterior when they lie outside either input path set (even-odd union).</summary>
    public static void SetExteriorByAdding<TPoint>(this GraphPath<TPoint, PathLabel> graph)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 || (crossings[1] & 1) != 0);

    /// <summary>Marks non-zero-winding edges exterior for a self-intersecting path graph.</summary>
    public static void SetExteriorByRemovingInteriorPoints<TPoint>(this GraphPath<TPoint, PathLabel> graph)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => graph.SetEdgeKindsByRayCasting(crossings => crossings[0] != 0 || crossings[1] != 0);

    /// <summary>Marks edges exterior when they lie inside both input path sets (even-odd intersection).</summary>
    public static void SetExteriorByIntersecting<TPoint>(this GraphPath<TPoint, PathLabel> graph)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 && (crossings[1] & 1) != 0);

    /// <summary>Marks edges exterior when they lie inside the first and outside the second path set.</summary>
    public static void SetExteriorBySubtracting<TPoint>(this GraphPath<TPoint, PathLabel> graph)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => graph.SetEdgeKindsByRayCasting(crossings => (crossings[0] & 1) != 0 && (crossings[1] & 1) == 0);

    /// <summary>
    /// Counts the signed edge crossings along a normal ray up to a point on an edge.
    /// Returns <see langword="null"/> when the target point is at an intersection or the ray misses it.
    /// Coincident-edge ordering follows <see cref="GraphPath{TPoint,TLabel}.RayCollisions"/> and may be ambiguous.
    /// </summary>
    public static long? EdgeCollisionCount<TPoint>(this GraphPath<TPoint, PathLabel> graph, GraphEdgeRef targetEdge, double t)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var edge = graph.GetEdge(targetEdge);
        var target = edge.PointAtPos(t);
        var normal = edge.ToCurve().NormalAtPos(t);
        var rayStart = target - normal;
        var rayDirection = target - rayStart;
        long count = 0;

        foreach (var (collision, curveT, _, _) in graph.RayCollisions(rayStart, target))
        {
            var hitEdge = graph.GetEdge(collision.Edge);
            var hitNormal = hitEdge.ToCurve().NormalAtPos(curveT);
            var side = GraphPathRayCollisions.RustSignum(CoordinateOperations.Dot(rayDirection, hitNormal));
            count += side;

            if (collision.Edge == targetEdge && Math.Abs(curveT - t) < 0.001d)
                return collision.IsIntersection ? null : count;
        }

        return null;
    }

    /// <summary>
    /// Marks graph edges as interior or exterior by casting a ray at each uncategorised edge.
    /// The predicate receives the signed crossing count for each path label encountered.
    /// </summary>
    public static void SetEdgeKindsByRayCasting<TPoint>(this GraphPath<TPoint, PathLabel> graph,
        Func<IReadOnlyList<int>, bool> isInside)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(isInside);

        for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
        {
            foreach (var targetEdge in graph.EdgeRefsForPoint((nuint)pointIndex))
            {
                var edge = graph.GetEdge(targetEdge);
                if (graph.EdgeKind(targetEdge) != GraphPathEdgeKind.Uncategorised) continue;
                var target = edge.PointAtPos(0.5d);
                var tangent = edge.ToCurve().TangentAtPos(0.5d);
                var normal = TPoint.FromComponents([-tangent.Y, tangent.X]);
                graph.SetEdgeKind(targetEdge, GraphPathEdgeKind.Visited);

                var rayStart = target - normal;
                var rayDirection = target - rayStart;
                var collisions = graph.RayCollisions(rayStart, target);
                var groups = GroupOverlappingCollisions(graph, collisions);
                var pathCrossings = new List<int> { 0, 0 };

                foreach (var sourceGroup in groups)
                {
                    var group = sourceGroup;
                    if (group.Count > 1)
                    {
                        var firstShape = new[] { pathCrossings[0], 0 };
                        var ascending = isInside(firstShape);
                        group = ascending
                            ? group.OrderBy(hit => hit.Collision.Edge.EdgeIndex).ToList()
                            : group.OrderByDescending(hit => hit.Collision.Edge.EdgeIndex).ToList();
                    }

                    var wasInside = isInside(pathCrossings);
                    foreach (var hit in group)
                    {
                        var hitEdge = graph.GetEdge(hit.Collision.Edge);
                        var hitTangent = hitEdge.ToCurve().TangentAtPos(hit.CurveT);
                        var hitNormal = TPoint.FromComponents([-hitTangent.Y, hitTangent.X]);
                        var side = GraphPathRayCollisions.RustSignum(CoordinateOperations.Dot(rayDirection, hitNormal));
                        var pathNumber = checked((int)hitEdge.Label.Number);
                        while (pathCrossings.Count <= pathNumber) pathCrossings.Add(0);
                        pathCrossings[pathNumber] += side;
                    }

                    var nowInside = isInside(pathCrossings);
                    var edgesToSet = group
                        .Where(hit => !hit.Collision.IsIntersection && hit.CurveT >= 0.01d && hit.CurveT <= 0.99d)
                        .Select(hit => hit.Collision.Edge).ToArray();
                    if (wasInside != nowInside)
                    {
                        if (edgesToSet.Length > 0)
                            graph.SetEdgeKindConnected(edgesToSet[0], GraphPathEdgeKind.Exterior);
                        for (var index = 1; index < edgesToSet.Length; index++)
                            graph.SetEdgeKindConnected(edgesToSet[index], GraphPathEdgeKind.Interior);
                    }
                    else
                    {
                        foreach (var edgeRef in edgesToSet)
                        {
                            // In Rust consumer builds test_assert! is compiled out, then this update is unconditional.
                            graph.SetEdgeKindConnected(edgeRef, GraphPathEdgeKind.Interior);
                        }
                    }
                }
            }
        }
    }

    private static List<List<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)>>
        GroupOverlappingCollisions<TPoint, TLabel>(GraphPath<TPoint, TLabel> graph,
            IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> hits)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var groups = new List<List<(GraphRayCollision, double, double, TPoint)>>();
        foreach (var hit in hits)
        {
            if (groups.Count == 0)
            {
                groups.Add(new() { hit });
                continue;
            }

            var previous = groups[^1][^1];
            var samePosition = Math.Abs(previous.Item4.X - hit.Position.X) < 0.001d
                && Math.Abs(previous.Item4.Y - hit.Position.Y) < 0.001d;
            if (samePosition && GraphPathRayCollisions.EdgesOverlap(graph, previous.Item1.Edge, hit.Collision.Edge))
                groups[^1].Add(hit);
            else
                groups.Add(new() { hit });
        }
        return groups;
    }
}
