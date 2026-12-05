using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public sealed class Curve<TPoint> where TPoint : ICoordinate<TPoint>
{
    public TPoint StartPoint { get; }
    public TPoint EndPoint { get; }
    public (TPoint Control1, TPoint Control2) ControlPoints { get; }

    private Curve(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

    public static Curve<TPoint> FromPoints(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => new(startPoint, controlPoints, endPoint);

    public TPoint PointAtPos(double t) => CubicBezierCore.Basis(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public double? TForPoint(TPoint point) => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, point, PointAtPos, 0.05d, true);

    public TPoint TangentAtPos(double t) => CubicBezierGeometry.TangentAt(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public IReadOnlyList<double> FindExtremities() => CubicBezierGeometry.FindExtremities(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public (TPoint Min, TPoint Max) BoundingBox() => CubicBezierGeometry.BoundingBox4(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public Curve<TPoint> Reverse() => FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);

    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t)
    {
        var pieces = CubicBezierCore.Subdivide4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return (FromPoints(pieces.Left.Start, (pieces.Left.Control1, pieces.Left.Control2), pieces.Left.End),
            FromPoints(pieces.Right.Start, (pieces.Right.Control1, pieces.Right.Control2), pieces.Right.End));
    }

    public double EstimateLength(double maxT)
    {
        var lastPosition = PointAtPos(0d);
        var length = 0d;
        for (var subdivision = 1; subdivision < 16; subdivision++)
        {
            var t = subdivision / 16d * maxT;
            var nextPosition = PointAtPos(t);
            length += lastPosition.DistanceTo(nextPosition);
            lastPosition = nextPosition;
        }
        return length;
    }
}
