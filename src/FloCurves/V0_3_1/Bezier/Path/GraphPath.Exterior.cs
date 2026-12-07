using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

public sealed partial class GraphPath<TPoint, TLabel>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
    where TLabel : struct
{
    /// <summary>Attempts to bridge gaps between exterior runs through routes of up to three interior edges.</summary>
    public bool HealExteriorGaps()
    {
        var allHealed = true;
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
        for (var edgeIndex = 0; edgeIndex < points[pointIndex].ForwardEdges.Count; edgeIndex++)
        {
            if (EdgeHasGap(new GraphEdgeRef(pointIndex, edgeIndex))
                && !HealEdgeWithGap(pointIndex, edgeIndex, maxDepth: 3))
                allHealed = false;
        }
        return allHealed;
    }

    private bool EdgeHasGap(GraphEdgeRef edgeRef)
    {
        if (EdgeKind(edgeRef) != GraphPathEdgeKind.Exterior) return false;
        var edge = GetEdge(edgeRef);
        var startPoint = edge.StartPointIndex;
        var endPoint = edge.EndPointIndex;
        return !EdgesForPoint(endPoint).Concat(ReverseEdgesForPoint(endPoint))
            .Where(next => next.EndPointIndex != startPoint)
            .Any(next => next.Kind == GraphPathEdgeKind.Exterior);
    }

    private bool HealEdgeWithGap(int pointIndex, int edgeIndex, int maxDepth)
    {
        var endPoint = points[pointIndex].ForwardEdges[edgeIndex].EndIndex;
        var preceding = new GraphEdgeRef?[points.Count];
        var currentLayer = new List<(int FromPoint, int Point)> { (pointIndex, endPoint) };
        var targetPoint = -1;

        for (var depth = 0; depth < maxDepth && targetPoint < 0; depth++)
        {
            var nextLayer = new List<(int FromPoint, int Point)>();
            foreach (var (fromPoint, currentPoint) in currentLayer)
            {
                foreach (var nextEdge in EdgesForPoint(currentPoint))
                {
                    var nextPoint = nextEdge.EndPointIndex;
                    if (nextPoint == fromPoint || preceding[nextPoint] is not null) continue;
                    var edgeRef = nextEdge.EdgeRef;
                    if (nextEdge.Kind == GraphPathEdgeKind.Exterior && !EdgeHasGap(edgeRef.Reversed())) continue;

                    preceding[nextPoint] = edgeRef;
                    if (nextEdge.Kind == GraphPathEdgeKind.Exterior)
                    {
                        targetPoint = nextPoint;
                        break;
                    }
                    nextLayer.Add((nextEdge.StartPointIndex, nextPoint));
                }
                if (targetPoint >= 0) break;
            }
            currentLayer = nextLayer;
        }

        if (targetPoint < 0) return false;
        var current = targetPoint;
        while (current != endPoint)
        {
            if (preceding[current] is not { } previousEdge) return false;
            SetEdgeKind(previousEdge, GraphPathEdgeKind.Exterior);
            current = GetEdge(previousEdge).StartPointIndex;
        }
        return true;
    }
}
