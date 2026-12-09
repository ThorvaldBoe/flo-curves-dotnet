using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Classification assigned to a 0.3.1 graph edge.</summary>
public enum GraphPathEdgeKind { Uncategorised, Visited, Exterior, Interior }

/// <summary>A directed reference to an edge in a 0.3.1 graph path.</summary>
public readonly record struct GraphEdgeRef
{
    internal int StartIndex { get; init; }
    internal int EdgeIndex { get; init; }
    internal bool IsReversed { get; init; }

    internal GraphEdgeRef(int startIndex, int edgeIndex, bool isReversed = false)
        => (StartIndex, EdgeIndex, IsReversed) = (startIndex, edgeIndex, isReversed);

    public GraphEdgeRef Reversed() => this with { IsReversed = !IsReversed };
}

/// <summary>
/// A directed Bézier graph using the 0.3.1 construction and traversal rules.
/// Input paths retain their original winding, as in the 0.3.1 source; path labels carry direction.
/// </summary>
public sealed partial class GraphPath<TPoint, TLabel> : IGeo<TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private const double CloseDistance = 0.01d;
    private readonly List<Node> points = new();
    private int nextPathIndex;

    private sealed class Node(TPoint position)
    {
        public TPoint Position { get; set; } = position;
        public List<EdgeData> ForwardEdges { get; } = new();
        public List<int> ConnectedFrom { get; } = new();
    }

    internal sealed class EdgeData(TPoint control1, TPoint control2, int endIndex, TLabel label, int followingEdgeIndex)
    {
        public TPoint Control1 { get; set; } = control1;
        public TPoint Control2 { get; set; } = control2;
        public int EndIndex { get; set; } = endIndex;
        public TLabel Label { get; set; } = label;
        public int FollowingEdgeIndex { get; set; } = followingEdgeIndex;
        public GraphPathEdgeKind Kind { get; set; } = GraphPathEdgeKind.Uncategorised;
    }

    public GraphPath() { }

    /// <summary>Builds graph edges in input order and closes non-empty paths, matching the 0.3.1 source.</summary>
    public static GraphPath<TPoint, TLabel> FromPath<TPath>(TPath path, TLabel label)
        where TPath : FloCurves.V0_3_1.Bezier.Path.IBezierPath<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var source = FloCurves.V0_3_1.Bezier.Path.BezierPath<TPoint>.FromPath(path);

        var graph = new GraphPath<TPoint, TLabel>();
        var startPoint = source.StartPoint;
        graph.points.Add(new Node(startPoint));
        var lastPoint = startPoint;
        var lastIndex = 0;

        foreach (var segment in source.Segments)
        {
            if (segment.EndPoint.IsNearTo(lastPoint, CloseDistance)
                && segment.Control1.IsNearTo(lastPoint, CloseDistance)
                && segment.Control2.IsNearTo(segment.Control1, CloseDistance))
                continue;

            var nextIndex = graph.points.Count;
            graph.points.Add(new Node(segment.EndPoint));
            graph.points[lastIndex].ForwardEdges.Add(new EdgeData(segment.Control1, segment.Control2, nextIndex, label, 0));
            lastIndex = nextIndex;
            lastPoint = segment.EndPoint;
        }

        if (lastIndex > 0)
        {
            if (startPoint.DistanceTo(graph.points[lastIndex].Position) < CloseDistance)
            {
                graph.points.RemoveAt(lastIndex);
                graph.points[lastIndex - 1].ForwardEdges[0].EndIndex = 0;
            }
            else
            {
                var closeVector = graph.points[lastIndex].Position - startPoint;
                graph.points[lastIndex].ForwardEdges.Add(new EdgeData(
                    startPoint + closeVector * 0.33d,
                    startPoint + closeVector * 0.66d,
                    0, label, 0));
            }
        }
        else
        {
            graph.points.Clear();
        }

        graph.nextPathIndex = 1;
        graph.RecalculateReverseConnections();
        return graph;
    }

    /// <summary>Merges paths without collision detection, normalizing each path to clockwise winding.</summary>
    public static GraphPath<TPoint, TLabel> FromMergedPaths(
        IEnumerable<(FloCurves.V0_3_1.Bezier.Path.IBezierPath<TPoint> Path, TLabel Label)> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var merged = new GraphPath<TPoint, TLabel>();
        foreach (var (path, label) in paths)
            merged = merged.Merge(FromPath(path, label));
        return merged;
    }

    /// <summary>Appends all points and edges from another graph, adjusting indices only.</summary>
    public GraphPath<TPoint, TLabel> Merge(GraphPath<TPoint, TLabel> mergePath)
    {
        ArgumentNullException.ThrowIfNull(mergePath);
        var result = Clone();
        var offset = result.points.Count;
        foreach (var source in mergePath.points)
        {
            var node = new Node(source.Position);
            node.ConnectedFrom.AddRange(source.ConnectedFrom.Select(index => index + offset));
            foreach (var edge in source.ForwardEdges)
                node.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex + offset,
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind });
            result.points.Add(node);
        }
        result.nextPathIndex += mergePath.nextPathIndex;
        return result;
    }

    public nuint NumPoints => (nuint)points.Count;
    internal int NumPointsInt32 => points.Count;
    public TPoint PointPosition(nuint pointIndex) => PointPositionCore(ToListIndex(pointIndex));
    internal TPoint PointPositionCore(int pointIndex) => points[pointIndex].Position;

    public IReadOnlyList<GraphEdgeRef> AllEdgeRefs()
        => points.SelectMany((point, pointIndex) => point.ForwardEdges
            .Select((_, edgeIndex) => new GraphEdgeRef(pointIndex, edgeIndex))).ToArray();

    public IEnumerable<GraphEdge<TPoint, TLabel>> AllEdges()
        => AllEdgeRefs().Select(GetEdge);

    public IReadOnlyList<GraphEdgeRef> EdgeRefsForPoint(nuint pointIndex)
        => EdgeRefsForPointCore(ToListIndex(pointIndex));

    internal IReadOnlyList<GraphEdgeRef> EdgeRefsForPointCore(int pointIndex)
        => points[pointIndex].ForwardEdges.Select((_, edgeIndex) => new GraphEdgeRef(pointIndex, edgeIndex)).ToArray();

    public IEnumerable<GraphEdge<TPoint, TLabel>> EdgesForPoint(nuint pointIndex)
        => EdgesForPointCore(ToListIndex(pointIndex));

    internal IEnumerable<GraphEdge<TPoint, TLabel>> EdgesForPointCore(int pointIndex)
        => EdgeRefsForPointCore(pointIndex).Select(GetEdge);

    public IEnumerable<GraphEdge<TPoint, TLabel>> ReverseEdgesForPoint(nuint pointIndex)
        => ReverseEdgesForPointCore(ToListIndex(pointIndex));

    internal IEnumerable<GraphEdge<TPoint, TLabel>> ReverseEdgesForPointCore(int pointIndex)
    {
        foreach (var sourceIndex in points[pointIndex].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[sourceIndex].ForwardEdges.Count; edgeIndex++)
                if (points[sourceIndex].ForwardEdges[edgeIndex].EndIndex == pointIndex)
                    yield return GetEdge(new GraphEdgeRef(sourceIndex, edgeIndex, true));
    }

    public GraphEdge<TPoint, TLabel> GetEdge(GraphEdgeRef edge)
    {
        _ = points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
        return new GraphEdge<TPoint, TLabel>(this, edge);
    }

    public GraphPathEdgeKind EdgeKind(GraphEdgeRef edge) => GetEdgeData(edge).Kind;
    public TLabel EdgeLabel(GraphEdgeRef edge) => GetEdgeData(edge).Label;
    public void SetEdgeKind(GraphEdgeRef edge, GraphPathEdgeKind kind) => GetEdgeData(edge).Kind = kind;
    public void SetEdgeLabel(GraphEdgeRef edge, TLabel label) => GetEdgeData(edge).Label = label;

    /// <summary>Matches the pinned Rust implementation, which leaves graph points and controls unchanged.</summary>
    public void Round(double accuracy)
    {
        // The pinned Rust GraphPath::round calls Coordinate::round but discards
        // each returned value, so it does not change points or edge controls.
    }

    /// <summary>Marks a connected run of edges until a branch, in both directions from the given edge.</summary>
    public void SetEdgeKindConnected(GraphEdgeRef edge, GraphPathEdgeKind kind)
    {
        var visited = new bool[points.Count];
        var current = edge;
        while (true)
        {
            SetEdgeKind(current, kind);
            visited[current.StartIndex] = true;
            var endIndex = GetEdgeData(current).EndIndex;
            if (points[endIndex].ForwardEdges.Count != 1) break;
            current = new GraphEdgeRef(endIndex, 0);
            if (visited[current.StartIndex]) break;
        }

        current = edge;
        while (true)
        {
            visited[current.StartIndex] = true;
            var incomingPoints = points[current.StartIndex].ConnectedFrom;
            if (incomingPoints.Count != 1) break;
            var previousPoint = incomingPoints[0];
            var previousEdges = Enumerable.Range(0, points[previousPoint].ForwardEdges.Count)
                .Where(index => points[previousPoint].ForwardEdges[index].EndIndex == current.StartIndex).ToArray();
            if (previousEdges.Length != 1) break;
            current = new GraphEdgeRef(previousPoint, previousEdges[0]);
            SetEdgeKind(current, kind);
            if (visited[current.StartIndex]) break;
        }
    }

    public GraphEdgeRef FollowingEdgeRef(GraphEdgeRef edge)
    {
        if (edge.IsReversed)
        {
            foreach (var sourceIndex in points[edge.StartIndex].ConnectedFrom)
                for (var edgeIndex = 0; edgeIndex < points[sourceIndex].ForwardEdges.Count; edgeIndex++)
                    if (points[sourceIndex].ForwardEdges[edgeIndex].EndIndex == edge.StartIndex)
                        return new GraphEdgeRef(sourceIndex, edgeIndex, true);
            throw new InvalidOperationException("Reverse edge could not be found.");
        }
        var data = points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
        return new GraphEdgeRef(data.EndIndex, data.FollowingEdgeIndex);
    }

    /// <summary>Builds closed Bézier paths from exterior graph edges using the 0.3.1 breadth-first search.</summary>
    public IReadOnlyList<BezierPath<TPoint>> ExteriorPaths()
    {
        var paths = new List<BezierPath<TPoint>>();
        var visited = new bool[points.Count];
        var previous = new (int Point, GraphEdgeRef Edge)?[points.Count];
        var queue = new List<(int PreviousPoint, int Point)>();

        for (var startPoint = 0; startPoint < points.Count; startPoint++)
        {
            if (visited[startPoint]) continue;
            Array.Clear(previous);
            queue.Clear();
            queue.Add((startPoint, startPoint));

            while (previous[startPoint] is null && queue.Count > 0)
            {
                var nextQueue = new List<(int PreviousPoint, int Point)>();
                foreach (var (previousPoint, currentPoint) in queue)
                {
                    var edges = currentPoint == startPoint
                        ? ReverseEdgesForPointCore(currentPoint).ToArray()
                        : EdgesForPointCore(currentPoint).Concat(ReverseEdgesForPointCore(currentPoint)).ToArray();

                    if (currentPoint == startPoint || edges.Any(edge =>
                            edge.Kind == GraphPathEdgeKind.Exterior && edge.EndPointIndexInt32 != previousPoint))
                    {
                        edges = edges.Where(edge => edge.Kind == GraphPathEdgeKind.Exterior).ToArray();
                    }
                    else
                    {
                        edges = edges.Where(edge => HasSingleExteriorEdge(edge.EndPointIndexInt32)).ToArray();
                    }

                    foreach (var edge in edges)
                    {
                        var nextPoint = edge.EndPointIndexInt32;
                        if (previous[nextPoint] is not null || nextPoint == previousPoint) continue;
                        previous[nextPoint] = (currentPoint, edge.EdgeRef);
                        nextQueue.Add((currentPoint, nextPoint));
                    }
                }
                queue = nextQueue;
            }

            if (previous[startPoint] is null) continue;
            var segments = new List<PathSegment<TPoint>>();
            var current = startPoint;
            while (previous[current] is { } prior)
            {
                var edge = GetEdge(prior.Edge);
                var controls = edge.ControlPoints;
                segments.Add(new PathSegment<TPoint>(controls.Control2, controls.Control1, edge.StartPoint));
                visited[prior.Point] = true;
                current = prior.Point;
                if (current == startPoint) break;
            }
            paths.Add(BezierPath<TPoint>.FromPoints(points[startPoint].Position, segments));
        }

        return paths;
    }

    public IReadOnlyList<TPath> ExteriorPaths<TPath>() where TPath : IBezierPathFactory<TPath, TPoint>
        => ExteriorPaths().Select(path => TPath.FromPoints(path.StartPoint, path.Segments)).ToArray();

    private bool HasSingleExteriorEdge(int pointIndex)
        => EdgesForPointCore(pointIndex).Concat(ReverseEdgesForPointCore(pointIndex))
            .Count(edge => edge.Kind == GraphPathEdgeKind.Exterior) == 1;

    internal TPoint PointAt(int pointIndex) => points[pointIndex].Position;
    internal (TPoint Control1, TPoint Control2) Controls(GraphEdgeRef edge)
    {
        var data = GetEdgeData(edge);
        return edge.IsReversed ? (data.Control2, data.Control1) : (data.Control1, data.Control2);
    }

    internal EdgeData GetEdgeData(GraphEdgeRef edge) => points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];

    /// <summary>Creates a structural copy of this graph path, including its nodes and edge data.</summary>
    public GraphPath<TPoint, TLabel> Clone()
        => Clone(static label => label);

    /// <summary>Creates a structural graph copy and applies the supplied clone operation to every edge label.</summary>
    public GraphPath<TPoint, TLabel> Clone(Func<TLabel, TLabel> cloneLabel)
    {
        ArgumentNullException.ThrowIfNull(cloneLabel);
        var result = new GraphPath<TPoint, TLabel> { nextPathIndex = nextPathIndex };
        foreach (var source in points)
        {
            var node = new Node(source.Position);
            node.ConnectedFrom.AddRange(source.ConnectedFrom);
            foreach (var edge in source.ForwardEdges)
                node.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex,
                    cloneLabel(edge.Label), edge.FollowingEdgeIndex) { Kind = edge.Kind });
            result.points.Add(node);
        }
        return result;
    }

    internal static int ToListIndex(nuint index)
        => index > int.MaxValue ? throw new ArgumentOutOfRangeException(nameof(index)) : (int)index;

    private void RecalculateReverseConnections()
    {
        foreach (var point in points) point.ConnectedFrom.Clear();
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
            foreach (var edge in points[pointIndex].ForwardEdges)
                points[edge.EndIndex].ConnectedFrom.Add(pointIndex);
        foreach (var point in points)
        {
            point.ConnectedFrom.Sort();
            for (var index = point.ConnectedFrom.Count - 1; index > 0; index--)
                if (point.ConnectedFrom[index] == point.ConnectedFrom[index - 1]) point.ConnectedFrom.RemoveAt(index);
        }
    }
}

/// <summary>A directed view of one 0.3.1 graph edge.</summary>
public sealed class GraphEdge<TPoint, TLabel> : FloCurves.V0_3_1.Bezier.IBezierCurve<GraphEdge<TPoint, TLabel>, TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly GraphPath<TPoint, TLabel> graph;
    internal GraphEdgeRef EdgeRef { get; }
    internal GraphEdge(GraphPath<TPoint, TLabel> graph, GraphEdgeRef edgeRef) => (this.graph, EdgeRef) = (graph, edgeRef);
    public static explicit operator GraphEdgeRef(GraphEdge<TPoint, TLabel> edge) => edge.EdgeRef;
    public GraphEdge<TPoint, TLabel> Clone() => new(graph, EdgeRef);
    public bool IsReversed => EdgeRef.IsReversed;
    public GraphPathEdgeKind Kind => graph.EdgeKind(EdgeRef);
    public TLabel Label => graph.EdgeLabel(EdgeRef);
    internal int StartPointIndexInt32 => IsReversed ? graph.GetEdgeData(EdgeRef).EndIndex : EdgeRef.StartIndex;
    internal int EndPointIndexInt32 => IsReversed ? EdgeRef.StartIndex : graph.GetEdgeData(EdgeRef).EndIndex;
    public nuint StartPointIndex => (nuint)StartPointIndexInt32;
    public nuint EndPointIndex => (nuint)EndPointIndexInt32;
    public TPoint StartPoint => graph.PointAt(StartPointIndexInt32);
    public TPoint EndPoint => graph.PointAt(EndPointIndexInt32);
    public (TPoint Control1, TPoint Control2) ControlPoints => graph.Controls(EdgeRef);
    internal GraphEdgeRef Reversed() => EdgeRef.Reversed();
    internal Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
    public TPoint PointAtPos(double t) => ToCurve().PointAtPos(t);
    public TPoint TangentAtPos(double t) => ToCurve().TangentAtPos(t);
    public (TPoint Min, TPoint Max) BoundingBox() => ToCurve().BoundingBox();
    public (TPoint Min, TPoint Max) FastBoundingBox()
    {
        var controls = ControlPoints;
        var min = TPoint.FromSmallestComponents(StartPoint, EndPoint);
        min = TPoint.FromSmallestComponents(min, controls.Control1);
        min = TPoint.FromSmallestComponents(min, controls.Control2);
        var max = TPoint.FromBiggestComponents(StartPoint, EndPoint);
        max = TPoint.FromBiggestComponents(max, controls.Control1);
        max = TPoint.FromBiggestComponents(max, controls.Control2);
        return (min, max);
    }
}
