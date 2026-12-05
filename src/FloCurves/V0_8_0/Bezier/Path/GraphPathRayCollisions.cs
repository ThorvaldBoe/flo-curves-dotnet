using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Identifies whether a graph ray hit a single edge or an outgoing branch.</summary>
public readonly record struct GraphRayCollision(GraphEdgeRef Edge, bool IsIntersection);

internal static class GraphPathRayCollisions
{
    private const double SmallDistance = 0.001d;
    private const double CloseDistance = 0.01d;

    private readonly record struct Hit<TPoint>(GraphEdgeRef Edge, double CurveT, double LineT, TPoint Position)
        where TPoint : ICoordinate2D<TPoint>;

    internal static IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> Find<TPoint, TLabel>(
        GraphPath<TPoint, TLabel> graph, TPoint rayStart, TPoint rayEnd)
        where TPoint : ICoordinate2D<TPoint>
    {
        var rayVector = rayEnd - rayStart;
        var rayLength = rayVector.Magnitude();
        if (rayLength == 0d) return Array.Empty<(GraphRayCollision, double, double, TPoint)>();
        var a = rayVector.Y / rayLength;
        var b = -rayVector.X / rayLength;
        var c = -(a * rayStart.X + b * rayStart.Y);
        double Side(TPoint point) => a * point.X + b * point.Y + c;
        bool Collinear(GraphEdge<TPoint, TLabel> edge)
        {
            var controls = edge.ControlPoints;
            return Math.Abs(Side(edge.StartPoint)) < SmallDistance && Math.Abs(Side(controls.Control1)) < SmallDistance
                && Math.Abs(Side(controls.Control2)) < SmallDistance && Math.Abs(Side(edge.EndPoint)) < SmallDistance;
        }

        var allRefs = Enumerable.Range(0, graph.NumPoints).SelectMany(graph.EdgeRefsForPoint).ToArray();
        var collinear = allRefs.ToDictionary(edge => edge, edge => Collinear(graph.GetEdge(edge)));
        var rawByEdge = allRefs.ToDictionary(edge => edge, _ => new List<Hit<TPoint>>());
        var raw = new List<Hit<TPoint>>();
        foreach (var edgeRef in allRefs)
        {
            var edge = graph.GetEdge(edgeRef);
            if (collinear[edgeRef]) continue;
            var sideSum = Math.Sign(Side(edge.StartPoint)) + Math.Sign(Side(edge.ControlPoints.Control1))
                + Math.Sign(Side(edge.ControlPoints.Control2)) + Math.Sign(Side(edge.EndPoint));
            if (sideSum < -3.99d || sideSum > 3.99d) continue;
            foreach (var (curveT, lineT, position) in BezierAlgorithms.CurveIntersectsRay(edge.ToCurve(), (rayStart, rayEnd)))
            {
                var hit = new Hit<TPoint>(edgeRef, curveT, lineT, position);
                rawByEdge[edgeRef].Add(hit);
                raw.Add(hit);
            }
        }

        var candidates = new List<Hit<TPoint>>();
        foreach (var pointIndex in Enumerable.Range(0, graph.NumPoints))
        {
            var pointHasCollinearEdge = graph.EdgeRefsForPoint(pointIndex).Any(edge => collinear[edge])
                || graph.ReverseEdgesForPoint(pointIndex).Any(edge => collinear[edge.EdgeRef.Reversed()]);
            if (!pointHasCollinearEdge) continue;
            foreach (var incomingReverse in graph.ReverseEdgesForPoint(pointIndex))
            {
                var incomingRef = incomingReverse.EdgeRef.Reversed();
                var incoming = graph.GetEdge(incomingRef);
                if (collinear[incomingRef]) continue;
                var leavingRef = graph.FollowingEdgeRef(incomingRef);
                var leaving = graph.GetEdge(leavingRef);
                var visited = new HashSet<GraphEdgeRef>();
                while (collinear.TryGetValue(leavingRef, out var isCollinear) && isCollinear && visited.Add(leavingRef))
                {
                    leavingRef = graph.FollowingEdgeRef(leavingRef);
                    leaving = graph.GetEdge(leavingRef);
                    if (leaving.StartPointIndex == pointIndex) break;
                }

                if (!Collinear(leaving))
                {
                    var incomingSide = Side(incoming.ControlPoints.Control2);
                    var leavingSide = Side(leaving.ControlPoints.Control1);
                    if (Math.Sign(incomingSide) != Math.Sign(leavingSide))
                    {
                        var point = leaving.StartPoint;
                        candidates.Add(new(leavingRef, 0d, LineParameter(rayStart, rayEnd, point), point));
                    }
                }
            }
        }

        foreach (var hit in raw)
        {
            var edge = graph.GetEdge(hit.Edge);
            var startPoint = edge.StartPoint;
            var endPoint = edge.EndPoint;
            var atStart = hit.CurveT <= 0.1d && hit.Position.DistanceTo(startPoint) <= SmallDistance;
            var atEnd = !atStart && hit.CurveT >= 0.9d && hit.Position.DistanceTo(endPoint) <= SmallDistance;
            if (hit.CurveT > 0.9d && hit.Position.DistanceTo(endPoint) <= CloseDistance
                && graph.EdgesForPoint(edge.EndPointIndex).Any(next => Collinear(next))) continue;
            if (hit.CurveT < 0.1d && hit.Position.DistanceTo(startPoint) <= CloseDistance
                && graph.ReverseEdgesForPoint(edge.StartPointIndex).Any(previous => Collinear(previous))) continue;

            if (!atStart && !atEnd)
            {
                candidates.Add(hit);
                continue;
            }

            var followingRef = atStart ? hit.Edge : graph.FollowingEdgeRef(hit.Edge);
            var precedingRef = atStart
                ? graph.ReverseEdgesForPoint(edge.StartPointIndex)
                    .Select(previous => previous.EdgeRef.Reversed())
                    .FirstOrDefault(previous => graph.FollowingEdgeRef(previous) == hit.Edge)
                : hit.Edge;
            var followingEdge = graph.GetEdge(followingRef);
            var precedingEdge = graph.GetEdge(precedingRef);
            var sideIn = SignWithTolerance(Side(precedingEdge.ControlPoints.Control2));
            var sideOut = SignWithTolerance(Side(followingEdge.ControlPoints.Control1));
            var glancing = sideIn == sideOut;

            if (glancing)
            {
                var otherRef = atStart ? precedingRef : followingRef;
                var otherAtVertex = rawByEdge.TryGetValue(otherRef, out var otherHits) && otherHits.Any(other =>
                    atStart
                        ? other.CurveT >= 0.9d && other.Position.DistanceTo(precedingEdge.EndPoint) <= SmallDistance
                        : other.CurveT <= 0.1d && other.Position.DistanceTo(followingEdge.StartPoint) <= SmallDistance);
                if (otherAtVertex) continue;
                candidates.Add(hit);
                continue;
            }

            candidates.Add(new(followingRef, 0d, hit.LineT, hit.Position));
        }

        var filtered = new List<Hit<TPoint>>();
        var visitedStarts = new HashSet<GraphEdgeRef>();
        var unitRay = rayVector.ToUnitVector();
        foreach (var candidate in candidates)
        {
            if (candidate.CurveT == 0d && !visitedStarts.Add(candidate.Edge)) continue;
            var tangent = graph.GetEdge(candidate.Edge).ToCurve().TangentAtPos(candidate.CurveT).ToUnitVector();
            var dot = CoordinateOperations.Dot(unitRay, tangent);
            var delta = Math.Abs(dot) - 1d;
            if (delta > -1e-8d && delta < 1e-8d) continue;
            filtered.Add(candidate);
        }

        var tagged = filtered.Select(hit => new Hit<TPoint>(hit.Edge, hit.CurveT, hit.LineT, hit.Position)).ToList();
        tagged.Sort((first, second) => Compare(graph, unitRay, first, second));
        return tagged.Select(hit => (new GraphRayCollision(hit.Edge,
                hit.CurveT <= 0d && graph.EdgeRefsForPoint(hit.Edge.StartIndex).Count > 1),
            hit.CurveT, hit.LineT, hit.Position)).ToArray();
    }

    private static int Compare<TPoint, TLabel>(GraphPath<TPoint, TLabel> graph, TPoint rayDirection, Hit<TPoint> first, Hit<TPoint> second)
        where TPoint : ICoordinate2D<TPoint>
    {
        var dx = first.Position.X - second.Position.X;
        var dy = first.Position.Y - second.Position.Y;
        if (Math.Abs(dx) > SmallDistance || Math.Abs(dy) > SmallDistance)
            return first.LineT.CompareTo(second.LineT);
        if (!EdgesOverlap(graph, first.Edge, second.Edge)) return first.LineT.CompareTo(second.LineT);

        var edgeOrder = first.Edge.StartIndex.CompareTo(second.Edge.StartIndex);
        if (edgeOrder == 0) edgeOrder = first.Edge.EdgeIndex.CompareTo(second.Edge.EdgeIndex);
        if (edgeOrder == 0) return 0;
        var earlier = edgeOrder < 0 ? first : second;
        var tangent = graph.GetEdge(earlier.Edge).ToCurve().TangentAtPos(earlier.CurveT);
        var normal = TPoint.FromComponents([-tangent.Y, tangent.X]);
        var direction = CoordinateOperations.Dot(rayDirection, normal);
        return direction < 0d ? -edgeOrder : edgeOrder;
    }

    internal static bool EdgesOverlap<TPoint, TLabel>(GraphPath<TPoint, TLabel> graph, GraphEdgeRef firstRef, GraphEdgeRef secondRef)
        where TPoint : ICoordinate2D<TPoint>
    {
        var first = graph.GetEdge(firstRef);
        var second = graph.GetEdge(secondRef);
        if (first.StartPointIndex == second.StartPointIndex && first.EndPointIndex == second.EndPointIndex)
            return ControlsOverlap(first.ControlPoints, second.ControlPoints);
        if (first.StartPointIndex == second.EndPointIndex && first.EndPointIndex == second.StartPointIndex)
            return ControlsOverlap(first.ControlPoints, (second.ControlPoints.Control2, second.ControlPoints.Control1));
        return false;
    }

    private static bool ControlsOverlap<TPoint>((TPoint Control1, TPoint Control2) first, (TPoint Control1, TPoint Control2) second)
        where TPoint : ICoordinate2D<TPoint>
        => first.Control1.DistanceTo(second.Control1) <= SmallDistance && first.Control2.DistanceTo(second.Control2) <= SmallDistance;

    private static int SignWithTolerance(double value) => Math.Abs(value) < SmallDistance ? 0 : Math.Sign(value);

    private static double LineParameter<TPoint>(TPoint start, TPoint end, TPoint point)
        where TPoint : ICoordinate2D<TPoint>
    {
        var a = end.Y - start.Y;
        var b = start.X - end.X;
        return Math.Abs(b) > Math.Abs(a)
            ? (point.X - start.X) / (end.X - start.X)
            : (point.Y - start.Y) / (end.Y - start.Y);
    }
}
