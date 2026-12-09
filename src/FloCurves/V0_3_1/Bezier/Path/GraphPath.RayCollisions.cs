using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Line;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Identifies a 0.3.1 GraphPath ray hit and whether it lies at a branching point.</summary>
public readonly record struct GraphRayCollision(GraphEdgeRef Edge, bool IsIntersection);

public sealed partial class GraphPath<TPoint, TLabel>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private const double RaySmallDistance = 0.001d;
    private const double RayCloseDistance = 0.01d;

    private readonly record struct RayHit(GraphEdgeRef Edge, double CurveT, double LineT, TPoint Position);

    /// <summary>Finds and orders this graph's intersections with a ray-like line segment.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions(
        TPoint rayStart, TPoint rayEnd)
        => RayCollisions(new Line<TPoint>(rayStart, rayEnd));

    /// <summary>Finds and orders this graph's intersections with the supplied 0.3.1 line.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions(
        Line<TPoint> ray)
    {
        ArgumentNullException.ThrowIfNull(ray);
        return RayCollisionsCore(ray, ray.PosForPoint);
    }

    private IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisionsCore(
        Line<TPoint> ray, Func<TPoint, double> lineParameter)
    {
        ArgumentNullException.ThrowIfNull(ray);
        var (crossingHits, collinearHits) = FindRawRayHits(ray, lineParameter);
        crossingHits = RemoveHitsAtCollinearBoundaries(crossingHits, ray);
        var hits = MoveCollinearHitsToRunEnd(collinearHits.Concat(crossingHits), ray);
        hits = FilterHitsAtVertices(hits, ray);
        hits = RemoveTangentHits(hits, ray);

        var orderedHits = hits.OrderBy(hit => hit,
            Comparer<RayHit>.Create(CompareHits));

        return orderedHits.Select(hit =>
            {
                var isIntersection = hit.CurveT <= 0d && points[hit.Edge.StartIndex].ForwardEdges.Count > 1;
                return (new GraphRayCollision(hit.Edge, isIntersection), hit.CurveT, hit.LineT, hit.Position);
            })
            .ToArray();
    }

    /// <summary>Finds this graph's intersections with a tuple line, matching the Rust line representation.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions(
        (TPoint Start, TPoint End) ray)
        => RayCollisions(ray.Start, ray.End);
    /// <summary>Finds graph intersections for any compatible 0.3.1 line implementation.</summary>
    public IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, TPoint Position)> RayCollisions<TLine>(
        TLine ray)
        where TLine : ILine<TLine, TPoint>
    {
        ArgumentNullException.ThrowIfNull(ray);
        return RayCollisionsCore(new Line<TPoint>(ray.Points.Start, ray.Points.End), ray.PosForPoint);
    }

    private static int CompareHits(RayHit first, RayHit second)
    {
        var lineOrder = FloCurves.Internal.RustFloatMath.PartialCompareOrEqual(first.LineT, second.LineT);
        if (lineOrder != 0) return lineOrder;

        var startOrder = first.Edge.StartIndex.CompareTo(second.Edge.StartIndex);
        return startOrder != 0 ? startOrder : first.Edge.EdgeIndex.CompareTo(second.Edge.EdgeIndex);
    }
    private (List<RayHit> CrossingHits, List<RayHit> CollinearHits) FindRawRayHits(
        Line<TPoint> ray, Func<TPoint, double> lineParameter)
    {
        var coefficients = ray.Coefficients();
        var raw = new List<RayHit>();
        var collinearEdges = new List<GraphEdgeRef>();

        foreach (var edgeRef in AllEdgeRefs())
        {
            var edge = GetEdge(edgeRef);
            var controls = edge.ControlPoints;
            var startDistance = Side(edge.StartPoint, coefficients);
            var endDistance = Side(edge.EndPoint, coefficients);
            var cp1Distance = Side(controls.Control1, coefficients);
            var cp2Distance = Side(controls.Control2, coefficients);
            if (Math.Abs(startDistance) < RaySmallDistance && Math.Abs(endDistance) < RaySmallDistance
                && Math.Abs(cp1Distance) < RaySmallDistance && Math.Abs(cp2Distance) < RaySmallDistance)
            {
                collinearEdges.Add(edgeRef);
                continue;
            }

            var sideSum = FloCurves.Internal.RustFloatMath.Signum(startDistance) + FloCurves.Internal.RustFloatMath.Signum(endDistance)
                + FloCurves.Internal.RustFloatMath.Signum(cp1Distance) + FloCurves.Internal.RustFloatMath.Signum(cp2Distance);
            if (sideSum < -3.99d || sideSum > 3.99d) continue;
            foreach (var (curveT, lineT, position) in BezierAlgorithms.CurveIntersectsRay(edge.ToCurve(), ray.Points))
                raw.Add(new RayHit(edgeRef, curveT, lineT, position));
        }

        var sectionsByPoint = new int?[points.Count];
        var sections = new List<List<int>>();
        foreach (var edgeRef in collinearEdges)
        {
            var start = edgeRef.StartIndex;
            var end = points[start].ForwardEdges[edgeRef.EdgeIndex].EndIndex;
            var startSection = sectionsByPoint[start];
            var endSection = sectionsByPoint[end];
            if (startSection is { } sourceSection)
            {
                if (endSection is null)
                {
                    sections[sourceSection].Add(end);
                    sectionsByPoint[end] = sourceSection;
                }
            }
            else if (endSection is { } targetSection)
            {
                sections[targetSection].Add(start);
                sectionsByPoint[start] = targetSection;
            }
            else
            {
                var section = sections.Count;
                sections.Add([start, end]);
                sectionsByPoint[start] = section;
                sectionsByPoint[end] = section;
            }
        }

        var collinearHits = new List<RayHit>();
        foreach (var section in sections)
        foreach (var edgeRef in CrossingEdgesForCollinearSection(section, coefficients))
        {
            var point = points[edgeRef.StartIndex].Position;
            collinearHits.Add(new RayHit(edgeRef, 0d, lineParameter(point), point));
        }
        return (raw, collinearHits);
    }

    private IEnumerable<GraphEdgeRef> CrossingEdgesForCollinearSection(IEnumerable<int> section, (double A, double B, double C) coefficients)
    {
        foreach (var pointIndex in section)
        foreach (var reverseEdge in ReverseEdgesForPointCore(pointIndex))
        {
            var incomingRef = reverseEdge.EdgeRef.Reversed();
            var incoming = GetEdge(incomingRef);
            if (IsCollinear(incoming, coefficients)) continue;

            var leavingRef = FollowingEdgeRef(incomingRef);
            var leaving = GetEdge(leavingRef);
            var visited = new HashSet<GraphEdgeRef>();
            while (IsCollinear(leaving, coefficients) && visited.Add(leavingRef))
            {
                leavingRef = FollowingEdgeRef(leavingRef);
                leaving = GetEdge(leavingRef);
                if (leaving.StartPointIndexInt32 == pointIndex) break;
            }
            if (IsCollinear(leaving, coefficients)) continue;

            var incomingSide = Side(incoming.ControlPoints.Control2, coefficients);
            var leavingSide = Side(leaving.ControlPoints.Control1, coefficients);
            if (FloCurves.Internal.RustFloatMath.Signum(incomingSide) != FloCurves.Internal.RustFloatMath.Signum(leavingSide)) yield return leavingRef;
        }
    }

    private List<RayHit> RemoveHitsAtCollinearBoundaries(IEnumerable<RayHit> hits, Line<TPoint> ray)
    {
        var coefficients = ray.Coefficients();
        var filtered = new List<RayHit>();
        foreach (var hit in hits)
        {
            var edge = GetEdge(hit.Edge);
            if (hit.CurveT > 0.9d && hit.Position.IsNearTo(points[edge.EndPointIndexInt32].Position, RayCloseDistance)
                && EdgesForPointCore(edge.EndPointIndexInt32).Any(next => IsCollinear(next, coefficients))) continue;
            if (hit.CurveT < 0.1d && hit.Position.IsNearTo(points[edge.StartPointIndexInt32].Position, RayCloseDistance)
                && ReverseEdgesForPointCore(edge.StartPointIndexInt32).Any(previous => IsCollinear(previous, coefficients))) continue;
            filtered.Add(hit);
        }
        return filtered;
    }

    private List<RayHit> MoveCollinearHitsToRunEnd(IEnumerable<RayHit> hits, Line<TPoint> ray)
    {
        var coefficients = ray.Coefficients();
        var result = new List<RayHit>();
        foreach (var hit in hits)
        {
            if (!IsCollinear(GetEdge(hit.Edge), coefficients))
            {
                result.Add(hit);
                continue;
            }
            var edgeRef = hit.Edge;
            var visited = new HashSet<GraphEdgeRef>();
            do
            {
                if (!visited.Add(edgeRef)) break;
                edgeRef = FollowingEdgeRef(edgeRef);
            } while (IsCollinear(GetEdge(edgeRef), coefficients));
            var edge = GetEdge(edgeRef);
            result.Add(new RayHit(edgeRef, 0d, hit.LineT, edge.StartPoint));
        }
        return result;
    }

    private List<RayHit> FilterHitsAtVertices(IEnumerable<RayHit> hits, Line<TPoint> ray)
    {
        var coefficients = ray.Coefficients();
        var visitedStarts = new Dictionary<int, HashSet<int>>();
        var result = new List<RayHit>();
        foreach (var hit in hits)
        {
            var edge = GetEdge(hit.Edge);
            var atStart = hit.CurveT <= 0.1d && points[edge.StartPointIndexInt32].Position.IsNearTo(hit.Position, RaySmallDistance);
            var atEnd = !atStart && hit.CurveT >= 0.9d && points[edge.EndPointIndexInt32].Position.IsNearTo(hit.Position, RaySmallDistance);
            if (!atStart && !atEnd)
            {
                result.Add(hit);
                continue;
            }

            GraphEdgeRef previousRef;
            GraphEdgeRef followingRef;
            if (atStart)
            {
                followingRef = hit.Edge;
                var previous = ReverseEdgesForPointCore(edge.StartPointIndexInt32)
                    .Select(reverse => reverse.EdgeRef.Reversed())
                    .FirstOrDefault(candidate => FollowingEdgeRef(candidate) == hit.Edge);
                previousRef = previous;
            }
            else
            {
                previousRef = hit.Edge;
                followingRef = FollowingEdgeRef(hit.Edge);
            }

            var previousEdge = GetEdge(previousRef);
            var followingEdge = GetEdge(followingRef);
            var sideIn = Side(previousEdge.ControlPoints.Control2, coefficients);
            var sideOut = Side(followingEdge.ControlPoints.Control1, coefficients);
            var glancing = SignWithTolerance(sideIn) == SignWithTolerance(sideOut);
            if (glancing)
            {
                var otherRef = atStart ? previousRef : followingRef;
                var otherEdge = GetEdge(otherRef);
                var otherHits = BezierAlgorithms.CurveIntersectsRay(otherEdge.ToCurve(), ray.Points);
                var otherAtVertex = otherHits.Any(other => atStart
                    ? other.CurveT >= 0.9d && other.Point.IsNearTo(previousEdge.EndPoint, RaySmallDistance)
                    : other.CurveT <= 0.1d && other.Point.IsNearTo(followingEdge.StartPoint, RaySmallDistance));
                if (otherAtVertex) continue;
                result.Add(hit);
                continue;
            }

            if (!visitedStarts.TryGetValue(followingRef.StartIndex, out var used))
                visitedStarts.Add(followingRef.StartIndex, used = new HashSet<int>());
            if (used.Add(followingRef.EdgeIndex))
                result.Add(new RayHit(followingRef, 0d, hit.LineT, hit.Position));
        }
        return result;
    }

    private List<RayHit> RemoveTangentHits(IEnumerable<RayHit> hits, Line<TPoint> ray)
    {
        var rayVector = (ray.EndPoint - ray.StartPoint).ToUnitVector();
        return hits.Where(hit =>
        {
            var tangent = GetEdge(hit.Edge).ToCurve().TangentAtPos(hit.CurveT).ToUnitVector();
            var delta = Math.Abs(CoordinateOperations.Dot(rayVector, tangent)) - 1d;
            return !(delta > -0.00000001d && delta < 0.00000001d);
        }).ToList();
    }

    private static bool IsCollinear(GraphEdge<TPoint, TLabel> edge, (double A, double B, double C) coefficients)
    {
        var controls = edge.ControlPoints;
        return Math.Abs(Side(edge.StartPoint, coefficients)) < RaySmallDistance
            && Math.Abs(Side(edge.EndPoint, coefficients)) < RaySmallDistance
            && Math.Abs(Side(controls.Control1, coefficients)) < RaySmallDistance
            && Math.Abs(Side(controls.Control2, coefficients)) < RaySmallDistance;
    }

    private static double SignWithTolerance(double value)
        => Math.Abs(value) < RaySmallDistance ? 0d : FloCurves.Internal.RustFloatMath.Signum(value);

    private static double Side(TPoint point, (double A, double B, double C) coefficients)
        => coefficients.A * point.X + coefficients.B * point.Y + coefficients.C;
}
