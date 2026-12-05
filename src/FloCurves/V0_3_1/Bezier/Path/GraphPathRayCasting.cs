using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>0.3.1 ray based interior and exterior classification for graph edges.</summary>
public static class GraphPathRayCasting
{
    /// <summary>Classifies edges using signed crossings grouped by source path set.</summary>
    public static void SetEdgeKindsByRayCasting<TPoint>(this GraphPath<TPoint, PathLabel> graph,
        Func<IReadOnlyList<int>, bool> isInside)
        where TPoint : ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(isInside);

        for (var pointIndex = 0; pointIndex < graph.NumPoints; pointIndex++)
        foreach (var targetRef in graph.EdgeRefsForPoint(pointIndex))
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
                var side = Math.Sign(CoordinateOperations.Dot(rayDirection, hitNormal));
                if (hitEdge.Label.Direction == PathDirection.Anticlockwise) side = -side;

                var pathNumber = checked((int)hitEdge.Label.Number);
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
