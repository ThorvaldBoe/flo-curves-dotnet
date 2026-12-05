using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Classification assigned to an edge in a graph path.</summary>
public enum GraphPathEdgeKind
{
    Uncategorised,
    Visited,
    Exterior,
    Interior
}

/// <summary>A stable reference to a directed edge in a <see cref="GraphPath{TPoint,TLabel}"/>.</summary>
public readonly record struct GraphEdgeRef(int StartIndex, int EdgeIndex, bool IsReversed = false)
{
    public GraphEdgeRef Reversed() => this with { IsReversed = !IsReversed };
}

/// <summary>
/// A directed graph of cubic Bézier edges. This initial surface mirrors the 0.8.0
/// constructor and traversal APIs; collision, merge, and edge-classification algorithms
/// are added as separate parity work.
/// </summary>
public sealed class GraphPath<TPoint, TLabel> where TPoint : ICoordinate2D<TPoint>
{
    private const double CloseDistance = 0.01d;
    private readonly List<Node> points = new();
    private int nextPathIndex;

    private sealed class Node(TPoint position)
    {
        public TPoint Position { get; } = position;
        public List<EdgeData> ForwardEdges { get; } = new();
        public List<int> ConnectedFrom { get; } = new();
    }

    internal sealed class EdgeData(TPoint control1, TPoint control2, int endIndex, TLabel label, int followingEdgeIndex)
    {
        public TPoint Control1 { get; } = control1;
        public TPoint Control2 { get; } = control2;
        public int EndIndex { get; set; } = endIndex;
        public TLabel Label { get; } = label;
        public int FollowingEdgeIndex { get; } = followingEdgeIndex;
        public GraphPathEdgeKind Kind { get; set; } = GraphPathEdgeKind.Uncategorised;
    }

    public GraphPath() { }

    /// <summary>Creates a graph path from a 0.8.0 Bézier path, normalizing its winding to clockwise.</summary>
    public static GraphPath<TPoint, TLabel> FromPath<TPath>(TPath path, TLabel label)
        where TPath : IBezierPath<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var source = BezierPath<TPoint>.FromPath(path);
        if (!IsClockwise(source)) source = source.Reversed();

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
                    startPoint + closeVector * 0.33d, startPoint + closeVector * 0.66d, 0, label, 0));
            }
        }
        else
        {
            graph.points.Clear();
        }

        graph.RecalculateReverseConnections();
        return graph;
    }

    /// <summary>Merges paths by appending their graph points and edges without detecting intersections.</summary>
    public GraphPath<TPoint, TLabel> Merge(GraphPath<TPoint, TLabel> mergePath)
    {
        ArgumentNullException.ThrowIfNull(mergePath);
        var result = Clone();
        var offset = result.points.Count;
        foreach (var sourcePoint in mergePath.points)
        {
            var point = new Node(sourcePoint.Position);
            point.ConnectedFrom.AddRange(sourcePoint.ConnectedFrom.Select(index => index + offset));
            foreach (var edge in sourcePoint.ForwardEdges)
                point.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex + offset,
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind });
            result.points.Add(point);
        }
        result.nextPathIndex += mergePath.nextPathIndex;
        return result;
    }

    /// <summary>Merges a sequence of paths without testing for intersections.</summary>
    public static GraphPath<TPoint, TLabel> FromMergedPaths(IEnumerable<(IBezierPath<TPoint> Path, TLabel Label)> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var result = new GraphPath<TPoint, TLabel>();
        foreach (var (path, label) in paths)
            result = result.Merge(FromPath(path, label));
        return result;
    }

    public int NumPoints => points.Count;

    public TPoint PointPosition(int pointIndex) => points[pointIndex].Position;

    public IReadOnlyList<GraphEdgeRef> AllEdgeRefs()
    {
        var result = new List<GraphEdgeRef>();
        for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
            for (var edgeIndex = 0; edgeIndex < points[pointIndex].ForwardEdges.Count; edgeIndex++)
                result.Add(new(pointIndex, edgeIndex));
        return result;
    }

    public IEnumerable<GraphEdge<TPoint, TLabel>> AllEdges() => AllEdgeRefs().Select(GetEdge);

    public IReadOnlyList<GraphEdgeRef> EdgeRefsForPoint(int pointIndex)
        => Enumerable.Range(0, points[pointIndex].ForwardEdges.Count).Select(edgeIndex => new GraphEdgeRef(pointIndex, edgeIndex)).ToArray();

    public IEnumerable<GraphEdge<TPoint, TLabel>> EdgesForPoint(int pointIndex)
        => EdgeRefsForPoint(pointIndex).Select(GetEdge);

    public IEnumerable<GraphEdge<TPoint, TLabel>> ReverseEdgesForPoint(int pointIndex)
    {
        foreach (var connectedFrom in points[pointIndex].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[connectedFrom].ForwardEdges.Count; edgeIndex++)
                if (points[connectedFrom].ForwardEdges[edgeIndex].EndIndex == pointIndex)
                    yield return GetEdge(new GraphEdgeRef(connectedFrom, edgeIndex, true));
    }

    public GraphEdge<TPoint, TLabel> GetEdge(GraphEdgeRef edge)
    {
        Validate(edge);
        return new GraphEdge<TPoint, TLabel>(this, edge);
    }

    public GraphEdgeRef FollowingEdgeRef(GraphEdgeRef edge)
    {
        Validate(edge);
        if (!edge.IsReversed)
        {
            var data = points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
            return new GraphEdgeRef(data.EndIndex, data.FollowingEdgeIndex);
        }

        foreach (var connectedFrom in points[edge.StartIndex].ConnectedFrom)
            for (var edgeIndex = 0; edgeIndex < points[connectedFrom].ForwardEdges.Count; edgeIndex++)
                if (points[connectedFrom].ForwardEdges[edgeIndex].EndIndex == edge.StartIndex)
                    return new GraphEdgeRef(connectedFrom, edgeIndex, true);
        throw new InvalidOperationException("Reverse edge could not be found.");
    }

    internal EdgeData GetEdgeData(GraphEdgeRef edge)
    {
        Validate(edge);
        return points[edge.StartIndex].ForwardEdges[edge.EdgeIndex];
    }

    internal TPoint GetPoint(int index) => points[index].Position;

    private GraphPath<TPoint, TLabel> Clone()
    {
        var clone = new GraphPath<TPoint, TLabel> { nextPathIndex = nextPathIndex };
        foreach (var sourcePoint in points)
        {
            var point = new Node(sourcePoint.Position);
            point.ConnectedFrom.AddRange(sourcePoint.ConnectedFrom);
            foreach (var edge in sourcePoint.ForwardEdges)
                point.ForwardEdges.Add(new EdgeData(edge.Control1, edge.Control2, edge.EndIndex,
                    edge.Label, edge.FollowingEdgeIndex) { Kind = edge.Kind });
            clone.points.Add(point);
        }
        return clone;
    }

    private void Validate(GraphEdgeRef edge)
    {
        if ((uint)edge.StartIndex >= (uint)points.Count || (uint)edge.EdgeIndex >= (uint)points[edge.StartIndex].ForwardEdges.Count)
            throw new ArgumentOutOfRangeException(nameof(edge));
    }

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

    private static bool IsClockwise(IBezierPath<TPoint> path)
    {
        var points = path.Segments.Select(segment => segment.EndPoint).ToArray();
        if (points.Length == 0) return true;
        var total = 0d;
        var previous = points[^1];
        foreach (var current in points)
        {
            total += (current.X - previous.X) * (current.Y + previous.Y);
            previous = current;
        }
        return total >= 0d;
    }
}

/// <summary>A view of a graph edge, including its direction and source label.</summary>
public sealed class GraphEdge<TPoint, TLabel> where TPoint : ICoordinate2D<TPoint>
{
    private readonly GraphPath<TPoint, TLabel> graph;
    public GraphEdgeRef EdgeRef { get; }
    internal GraphEdge(GraphPath<TPoint, TLabel> graph, GraphEdgeRef edgeRef) => (this.graph, EdgeRef) = (graph, edgeRef);
    private GraphPath<TPoint, TLabel>.EdgeData EdgeData => graph.GetEdgeData(EdgeRef);
    public bool IsReversed => EdgeRef.IsReversed;
    public GraphPathEdgeKind Kind => EdgeData.Kind;
    public TLabel Label => EdgeData.Label;
    public int StartPointIndex => EdgeRef.IsReversed ? EdgeData.EndIndex : EdgeRef.StartIndex;
    public int EndPointIndex => EdgeRef.IsReversed ? EdgeRef.StartIndex : EdgeData.EndIndex;
    public TPoint StartPoint => graph.GetPoint(StartPointIndex);
    public TPoint EndPoint => graph.GetPoint(EndPointIndex);
    public (TPoint Control1, TPoint Control2) ControlPoints => EdgeRef.IsReversed
        ? (EdgeData.Control2, EdgeData.Control1) : (EdgeData.Control1, EdgeData.Control2);
    public TPoint PointAtPos(double t)
    {
        var controls = ControlPoints;
        return FloCurves.V0_8_0.Bezier.BezierAlgorithms.Basis(t, StartPoint, controls.Control1, controls.Control2, EndPoint);
    }
}
