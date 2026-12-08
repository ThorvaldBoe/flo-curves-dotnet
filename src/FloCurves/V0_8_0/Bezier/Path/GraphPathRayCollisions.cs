using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Identifies whether a graph ray hit a single edge or an outgoing branch.</summary>
public readonly record struct GraphRayCollision(GraphEdgeRef Edge, bool IsIntersection);

internal static class GraphPathRayCollisions
{
    private const double SmallDistance = 0.001d;
    // The repeated path fixture rounds at CloseDistance. Copies of the same straight cut
    // can then share endpoints but have controls on adjacent grid positions.
    // Group those rounded edges so ray classification does not create a false sliver.
    private const double CloseDistance = 0.01d;

    private readonly record struct Hit<TPoint>(GraphEdgeRef Edge, double CurveT, double LineT, TPoint Position)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;

    internal static IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> Find<TPoint, TLabel>(
        GraphPath<TPoint, TLabel> graph, TPoint rayStart, TPoint rayEnd, Func<TPoint, double>? lineParameter = null)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var rayVector = rayEnd - rayStart;
        var rayLength = rayVector.Magnitude();
        if (rayLength == 0d) return Array.Empty<(GraphRayCollision, double, double, TPoint)>();
        var rayCoefficients = LineOperations.Coefficients(rayStart, rayEnd);
        lineParameter ??= point => LineParameter(rayStart, rayEnd, point);
        double Side(TPoint point) => rayCoefficients.A * point.X + rayCoefficients.B * point.Y + rayCoefficients.C;
        bool Collinear(GraphEdge<TPoint, TLabel> edge)
        {
            var controls = edge.ControlPoints;
            return Math.Abs(Side(edge.StartPoint)) < SmallDistance && Math.Abs(Side(controls.Control1)) < SmallDistance
                && Math.Abs(Side(controls.Control2)) < SmallDistance && Math.Abs(Side(edge.EndPoint)) < SmallDistance;
        }

        var pointCount = checked((int)graph.NumPoints);
        var allRefs = Enumerable.Range(0, pointCount).SelectMany(pointIndex => graph.EdgeRefsForPoint((nuint)pointIndex)).ToArray();
        var collinear = allRefs.ToDictionary(edge => edge, edge => Collinear(graph.GetEdge(edge)));
        var rawByEdge = allRefs.ToDictionary(edge => edge, _ => new List<Hit<TPoint>>());
        var raw = new List<Hit<TPoint>>();
        foreach (var edgeRef in allRefs)
        {
            var edge = graph.GetEdge(edgeRef);
            if (collinear[edgeRef]) continue;
            var sideSum = RustFloatMath.Signum(Side(edge.StartPoint)) + RustFloatMath.Signum(Side(edge.ControlPoints.Control1))
                + RustFloatMath.Signum(Side(edge.ControlPoints.Control2)) + RustFloatMath.Signum(Side(edge.EndPoint));
            if (!(sideSum >= -3.99d && sideSum <= 3.99d)) continue;
            foreach (var (curveT, lineT, position) in BezierAlgorithms.CurveIntersectsRay(edge.ToCurve(), (rayStart, rayEnd)))
            {
                var hit = new Hit<TPoint>(edgeRef, curveT, lineT, position);
                rawByEdge[edgeRef].Add(hit);
                raw.Add(hit);
            }
        }

        var candidates = new List<Hit<TPoint>>();
        foreach (var pointIndex in Enumerable.Range(0, pointCount))
        {
            var pointIndexNative = (nuint)pointIndex;
            var pointHasCollinearEdge = graph.EdgeRefsForPoint(pointIndexNative).Any(edge => collinear[edge])
                || graph.ReverseEdgesForPoint(pointIndexNative).Any(edge => collinear[edge.EdgeRef.Reversed()]);
            if (!pointHasCollinearEdge) continue;
            foreach (var incomingReverse in graph.ReverseEdgesForPoint(pointIndexNative))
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
                    if (leaving.StartPointIndexInt == pointIndex) break;
                }

                if (!Collinear(leaving))
                {
                    var incomingSide = Side(incoming.ControlPoints.Control2);
                    var leavingSide = Side(leaving.ControlPoints.Control1);
                    if (RustFloatMath.Signum(incomingSide) != RustFloatMath.Signum(leavingSide))
                    {
                        var point = leaving.StartPoint;
                        candidates.Add(new(leavingRef, 0d, lineParameter(point), point));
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
                && graph.EdgesForPoint((nuint)edge.EndPointIndexInt).Any(next => Collinear(next))) continue;
            if (hit.CurveT < 0.1d && hit.Position.DistanceTo(startPoint) <= CloseDistance
                && graph.ReverseEdgesForPoint((nuint)edge.StartPointIndexInt).Any(previous => Collinear(previous))) continue;

            if (!atStart && !atEnd)
            {
                candidates.Add(hit);
                continue;
            }

            var followingRef = atStart ? hit.Edge : graph.FollowingEdgeRef(hit.Edge);
            var precedingRef = atStart
                ? graph.ReverseEdgesForPoint((nuint)edge.StartPointIndexInt)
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
        // Match Rust's stable small-slice sort for collision lists.
        for (var index = 1; index < tagged.Count; index++)
        {
            var item = tagged[index];
            var insertion = index;
            while (insertion > 0 && Compare(graph, unitRay, item, tagged[insertion - 1]) < 0)
            {
                tagged[insertion] = tagged[insertion - 1];
                insertion--;
            }
            tagged[insertion] = item;
        }
        return tagged.Select(hit => (new GraphRayCollision(hit.Edge,
                hit.CurveT <= 0d && graph.EdgeRefsForPoint((nuint)hit.Edge.StartIndex).Count > 1),
            hit.CurveT, hit.LineT, hit.Position)).ToArray();
    }

    private static int Compare<TPoint, TLabel>(GraphPath<TPoint, TLabel> graph, TPoint rayDirection, Hit<TPoint> first, Hit<TPoint> second)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var dx = first.Position.X - second.Position.X;
        var dy = first.Position.Y - second.Position.Y;
        if (Math.Abs(dx) > SmallDistance || Math.Abs(dy) > SmallDistance)
            return FloCurves.Internal.RustFloatMath.PartialCompareOrEqual(first.LineT, second.LineT);
        if (!EdgesOverlap(graph, first.Edge, second.Edge))
            return FloCurves.Internal.RustFloatMath.PartialCompareOrEqual(first.LineT, second.LineT);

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
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = graph.GetEdge(firstRef);
        var second = graph.GetEdge(secondRef);
        if (first.StartPointIndex == second.StartPointIndex && first.EndPointIndex == second.EndPointIndex)
            return CurvesOverlap(first.StartPoint, first.ControlPoints, first.EndPoint,
                second.StartPoint, second.ControlPoints, second.EndPoint);
        if (first.StartPointIndex == second.EndPointIndex && first.EndPointIndex == second.StartPointIndex)
            return CurvesOverlap(first.StartPoint, first.ControlPoints, first.EndPoint,
                second.EndPoint, (second.ControlPoints.Control2, second.ControlPoints.Control1), second.StartPoint);
        return false;
    }

    internal static bool CurvesOverlap<TPoint>(TPoint firstStart, (TPoint Control1, TPoint Control2) firstControls, TPoint firstEnd,
        TPoint secondStart, (TPoint Control1, TPoint Control2) secondControls, TPoint secondEnd)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (firstControls.Control1.DistanceTo(secondControls.Control1) <= SmallDistance
            && firstControls.Control2.DistanceTo(secondControls.Control2) <= SmallDistance)
            return true;

        // Rust also treats edges as overlapping when both are linear sections on the same line,
        // even if their cubic control points differ.
        var coefficients = LineOperations.Coefficients(firstStart, secondEnd);
        double Distance(TPoint point) => coefficients.A * point.X + coefficients.B * point.Y + coefficients.C;

        var firstControl1Distance = Distance(firstControls.Control1);
        var firstControl2Distance = Distance(firstControls.Control2);
        var secondControl2Distance = Distance(secondControls.Control2);
        // Preserve the pinned Rust predicate, including its signed comparisons and duplicated cp2_b term.
        return firstControl1Distance <= SmallDistance
            && secondControl2Distance <= SmallDistance
            && firstControl2Distance <= SmallDistance
            && secondControl2Distance < SmallDistance;
    }

    internal static int RustSignum(double value) => RustFloatMath.SignumAsInt(value);
    private static double SignWithTolerance(double value)
        => Math.Abs(value) < SmallDistance ? 0d : RustFloatMath.Signum(value);

    private static double LineParameter<TPoint>(TPoint start, TPoint end, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var pointDeltaX = point.X - start.X;
        var pointDeltaY = point.Y - start.Y;
        if (Math.Abs(deltaX) > 1e-6d && Math.Abs(pointDeltaX) > 1e-6d)
            return pointDeltaX / deltaX;
        if (Math.Abs(deltaY) > 1e-6d && Math.Abs(pointDeltaY) > 1e-6d)
            return pointDeltaY / deltaY;
        return 0d;
    }
}
