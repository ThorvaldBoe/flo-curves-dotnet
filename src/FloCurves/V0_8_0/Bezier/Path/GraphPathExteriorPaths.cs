using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Extracts closed Bézier paths from exterior edges in a 0.8.0 graph path.</summary>
public static class GraphPathExteriorPaths
{
    private const double SmallDistance = 0.001d;

    private readonly record struct Connection(int OtherPoint, GraphEdgeRef Edge);
    private readonly record struct PreviousPoint(int Point, GraphEdgeRef Edge);

    /// <summary>Finds loops made from exterior edges, ordered from left to right.</summary>
    public static IReadOnlyList<BezierPath<TPoint>> ExteriorPaths<TPoint, TLabel>(this GraphPath<TPoint, TLabel> graph)
        where TPoint : ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(graph);
        var connections = Enumerable.Range(0, graph.NumPoints).Select(_ => new List<Connection>()).ToArray();
        foreach (var edgeRef in graph.AllEdgeRefs())
        {
            if (graph.EdgeKind(edgeRef) != GraphPathEdgeKind.Exterior) continue;
            var edge = graph.GetEdge(edgeRef);
            connections[edgeRef.StartIndex].Add(new(edge.EndPointIndex, edgeRef));
            connections[edge.EndPointIndex].Add(new(edgeRef.StartIndex, edgeRef));
        }

        var orderedPoints = Enumerable.Range(0, graph.NumPoints)
            .OrderBy(index => graph.PointPosition(index).X).ToList();
        var groupStart = 0;
        while (groupStart < orderedPoints.Count)
        {
            var groupEnd = groupStart + 1;
            while (groupEnd < orderedPoints.Count
                && Math.Abs(graph.PointPosition(orderedPoints[groupEnd]).X
                    - graph.PointPosition(orderedPoints[groupEnd - 1]).X) < SmallDistance)
                groupEnd++;
            if (groupEnd - groupStart > 1)
                orderedPoints.Sort(groupStart, groupEnd - groupStart,
                    Comparer<int>.Create((a, b) => graph.PointPosition(a).Y.CompareTo(graph.PointPosition(b).Y)));
            groupStart = groupEnd;
        }

        var includedEdges = new HashSet<GraphEdgeRef>();
        var paths = new List<BezierPath<TPoint>>();
        foreach (var startPoint in orderedPoints)
        {
            var edges = connections[startPoint];
            for (var edgeIndex = 0; edgeIndex < edges.Count; edgeIndex++)
            {
                var firstEdge = edges[edgeIndex].Edge;
                if (!includedEdges.Add(firstEdge)) continue;

                var loop = FindLoop(connections, startPoint, edgeIndex, includedEdges)
                    ?? FindLoop(connections, startPoint, edgeIndex, new HashSet<GraphEdgeRef>());
                if (loop is null) continue;
                foreach (var (_, edge) in loop) includedEdges.Add(edge);
                paths.Add(GeneratePath(graph, loop));
            }
        }
        return paths;
    }

    private static List<(int Point, GraphEdgeRef Edge)>? FindLoop(
        IReadOnlyList<List<Connection>> connections, int startPoint, int firstEdgeIndex,
        HashSet<GraphEdgeRef> includedEdges)
    {
        var first = connections[startPoint][firstEdgeIndex];
        var previous = new PreviousPoint?[connections.Count];
        previous[first.OtherPoint] = new(startPoint, first.Edge);
        var queue = new Queue<(int Point, GraphEdgeRef Edge)>();
        queue.Enqueue((first.OtherPoint, first.Edge));
        var visitedEdges = new HashSet<GraphEdgeRef>();
        var foundLoop = false;

        while (queue.TryDequeue(out var current))
        {
            if (current.Point == startPoint)
            {
                foundLoop = true;
                break;
            }
            if (!visitedEdges.Add(current.Edge)) continue;

            var followingConnections = connections[current.Point];
            var avoidIncluded = followingConnections.Count > 1;
            foreach (var following in followingConnections)
            {
                if (visitedEdges.Contains(following.Edge)) continue;
                if (avoidIncluded && includedEdges.Contains(following.Edge)) continue;
                if (previous[following.OtherPoint] is null)
                    previous[following.OtherPoint] = new(current.Point, following.Edge);
                queue.Enqueue((following.OtherPoint, following.Edge));
            }
        }

        if (!foundLoop) return null;
        var result = new List<(int, GraphEdgeRef)>();
        var point = startPoint;
        do
        {
            if (previous[point] is not { } prior) return null;
            result.Add((point, prior.Edge));
            point = prior.Point;
        } while (point != startPoint);
        return result;
    }

    private static BezierPath<TPoint> GeneratePath<TPoint, TLabel>(GraphPath<TPoint, TLabel> graph,
        IReadOnlyList<(int Point, GraphEdgeRef Edge)> loop)
        where TPoint : ICoordinate2D<TPoint>
    {
        var segments = new List<PathSegment<TPoint>>(loop.Count);
        for (var index = 0; index < loop.Count; index++)
        {
            var (_, edgeRef) = loop[index];
            var nextPoint = loop[(index + 1) % loop.Count].Point;
            var edge = graph.GetEdge(edgeRef);
            if (edge.EndPointIndex == nextPoint)
                segments.Add(new(edge.ControlPoints.Control1, edge.ControlPoints.Control2, edge.EndPoint));
            else
                segments.Add(new(edge.ControlPoints.Control2, edge.ControlPoints.Control1, edge.StartPoint));
        }
        var startPoint = segments[^1].EndPoint;
        return BezierPath<TPoint>.FromPoints(startPoint, segments);
    }
}
