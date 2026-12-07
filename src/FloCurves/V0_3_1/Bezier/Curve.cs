using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public sealed class Curve<TPoint> : IBezierCurveFactory<Curve<TPoint>, TPoint>, IEquatable<Curve<TPoint>> where TPoint : struct, ICoordinate<TPoint>
{
    public TPoint StartPoint { get; set; }
    public TPoint EndPoint { get; set; }
    public (TPoint Control1, TPoint Control2) ControlPoints { get; set; }

    public bool Equals(Curve<TPoint>? other)
        => other is not null
            && StartPoint == other.StartPoint
            && ControlPoints.Control1 == other.ControlPoints.Control1
            && ControlPoints.Control2 == other.ControlPoints.Control2
            && EndPoint == other.EndPoint;

    public override bool Equals(object? obj) => obj is Curve<TPoint> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public static bool operator ==(Curve<TPoint>? left, Curve<TPoint>? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(Curve<TPoint>? left, Curve<TPoint>? right)
        => !(left == right);

    private Curve(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

    public static Curve<TPoint> FromPoints(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => new(startPoint, controlPoints, endPoint);

    public Curve<TPoint> Clone() => FromPoints(StartPoint, ControlPoints, EndPoint);

    public static Curve<TPoint> FromCurve<TSource>(TSource curve) where TSource : IBezierCurve<TSource, TPoint>
        => FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);

    public TPoint PointAtPos(double t) => CubicBezierCore.Basis(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public double? TForPoint(TPoint point) => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, point, PointAtPos, 0.05d, true);

    public TPoint TangentAtPos(double t) => CubicBezierGeometry.TangentAt(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public IReadOnlyList<double> FindExtremities() => CubicBezierGeometry.FindExtremities(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public (TPoint Min, TPoint Max) BoundingBox() => CubicBezierGeometry.BoundingBox4(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public (TPoint Min, TPoint Max) FastBoundingBox()
    {
        var min = TPoint.FromSmallestComponents(StartPoint, EndPoint);
        min = TPoint.FromSmallestComponents(min, ControlPoints.Control1);
        min = TPoint.FromSmallestComponents(min, ControlPoints.Control2);
        var max = TPoint.FromBiggestComponents(StartPoint, EndPoint);
        max = TPoint.FromBiggestComponents(max, ControlPoints.Control1);
        max = TPoint.FromBiggestComponents(max, ControlPoints.Control2);
        return (min, max);
    }

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = FastBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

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
