using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>0.3.1 ray based interior and exterior classification for graph edges.</summary>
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

    /// <summary>Classifies edges using signed crossings grouped by source path set.</summary>
    public static void SetEdgeKindsByRayCasting<TPoint>(this GraphPath<TPoint, PathLabel> graph,
        Func<IReadOnlyList<int>, bool> isInside)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(isInside);

        for (var pointIndex = 0; pointIndex < graph.NumPointsInt32; pointIndex++)
        foreach (var targetRef in graph.EdgeRefsForPointCore(pointIndex))
        {
            if (graph.EdgeKind(targetRef) != GraphPathEdgeKind.Uncategorised) continue;
            var targetEdge = graph.GetEdge(targetRef);
            var target = targetEdge.PointAtPos(0.5d);
            var normal = targetEdge.ToCurve().NormalAtPos(0.5d);
            graph.SetEdgeKind(targetRef, GraphPathEdgeKind.Visited);

            var rayStart = target - normal;
            var rayDirection = target - rayStart;
            var crossings = new List<int> { 0, 0 };
            var hits = graph.RayCollisions(rayStart, target);

            foreach (var (collision, curveT, _, _) in hits)
            {
                var edgeRef = collision.Edge;
                var hitEdge = graph.GetEdge(edgeRef);
                var hitNormal = hitEdge.ToCurve().NormalAtPos(curveT);
                var side = FloCurves.Internal.RustFloatMath.SignumAsInt(CoordinateOperations.Dot(rayDirection, hitNormal));

                var label = hitEdge.Label;
                if (label.Direction == PathDirection.Anticlockwise) side = -side;

                var pathNumber = checked((int)label.Number);
                while (crossings.Count <= pathNumber) crossings.Add(0);

                var wasInside = isInside(crossings);
                crossings[pathNumber] += side;
                var nowInside = isInside(crossings);
                var kind = graph.EdgeKind(edgeRef);

                if (!collision.IsIntersection && (kind is GraphPathEdgeKind.Uncategorised or GraphPathEdgeKind.Visited))
                {
                    if (curveT > 0.1d && curveT < 0.9d)
                        graph.SetEdgeKindConnected(edgeRef,
                            wasInside != nowInside ? GraphPathEdgeKind.Exterior : GraphPathEdgeKind.Interior);
                }
                else if (!collision.IsIntersection && curveT > 0.1d && curveT < 0.9d)
                {
                    if (wasInside != nowInside)
                    {
                        if (kind != GraphPathEdgeKind.Exterior)
                            graph.SetEdgeKindConnected(edgeRef, GraphPathEdgeKind.Exterior);
                    }
                    else if (kind != GraphPathEdgeKind.Exterior)
                    {
                        graph.SetEdgeKindConnected(edgeRef, GraphPathEdgeKind.Interior);
                    }
                }
            }
        }
    }
}
