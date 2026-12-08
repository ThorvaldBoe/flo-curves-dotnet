using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Bezier;

public struct Curve<TPoint> : IBezierCurveFactory<Curve<TPoint>, TPoint>, IHasBoundingBox<TPoint>, IEquatable<Curve<TPoint>>
    where TPoint : struct, ICoordinate<TPoint>
{
    public TPoint StartPoint { get; set; }
    public TPoint EndPoint { get; set; }
    public (TPoint Control1, TPoint Control2) ControlPoints { get; set; }

    public bool Equals(Curve<TPoint> other)
        => StartPoint == other.StartPoint
            && ControlPoints.Control1 == other.ControlPoints.Control1
            && ControlPoints.Control2 == other.ControlPoints.Control2
            && EndPoint == other.EndPoint;

    public override bool Equals(object? obj) => obj is Curve<TPoint> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public static bool operator ==(Curve<TPoint> left, Curve<TPoint> right)
        => left.Equals(right);

    public static bool operator !=(Curve<TPoint> left, Curve<TPoint> right)
        => !(left == right);

    private Curve(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => (StartPoint, ControlPoints, EndPoint) = (startPoint, controlPoints, endPoint);

    public static Curve<TPoint> FromPoints(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint)
        => new(startPoint, controlPoints, endPoint);

    public Curve<TPoint> Clone() => FromPoints(StartPoint, ControlPoints, EndPoint);

    public static Curve<TPoint> FromCurve<TSource>(TSource curve) where TSource : IBezierCurve<TSource, TPoint>
        => FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);

    public (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints()
        => (StartPoint, ControlPoints, EndPoint);

    public Curve<TPoint> WithOffset(TPoint offset)
    {
        var points = AllPoints();
        return FromPoints(points.Start + offset,
            (points.Controls.Control1 + offset, points.Controls.Control2 + offset), points.End + offset);
    }

    public TPoint PointAtPos(double t) => CubicBezierCore.Basis(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public double? TForPoint(TPoint point) => TForPointAlongAxis(point, 0.05d);

    public double? TForPointAlongAxis(TPoint point, double accuracy)
        => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, point, PointAtPos, accuracy, false);

    public TPoint TangentAtPos(double t)
    {
        const double machineEpsilon = 2.2204460492503131e-16;
        if (t == 0d) t = machineEpsilon;
        else if (t == 1d) t = 1d - machineEpsilon;
        return CubicBezierGeometry.TangentAt(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
    }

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

    public Bounds<TPoint> GetBoundingBox() => GetBoundingBox<Bounds<TPoint>>();

    public TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public Curve<TPoint> Reverse() => FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);

    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t)
    {
        var pieces = CubicBezierCore.Subdivide4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return (FromPoints(pieces.Left.Start, (pieces.Left.Control1, pieces.Left.Control2), pieces.Left.End),
            FromPoints(pieces.Right.Start, (pieces.Right.Control1, pieces.Right.Control2), pieces.Right.End));
    }

    public double ChordLength() => StartPoint.DistanceTo(EndPoint);

    public double ControlPolygonLength() => StartPoint.DistanceTo(ControlPoints.Control1)
        + ControlPoints.Control1.DistanceTo(ControlPoints.Control2)
        + ControlPoints.Control2.DistanceTo(EndPoint);

    public double CurveLength(double maxError) => EstimateLength(maxError);

    public double EstimateLength() => EstimateLength(0.01d);

    public double EstimateLength(double maxError)
    {
        const double minimumError = 1e-12d;
        var waiting = new Stack<(CurveSection<TPoint> Section, double MaxError)>();
        waiting.Push((new CurveSection<TPoint>(this, 0d, 1d), maxError));
        var totalLength = 0d;

        while (waiting.TryPop(out var section))
        {
            var polygonLength = section.Section.ControlPolygonLength();
            var chordLength = section.Section.ChordLength();
            var difference = polygonLength - chordLength;
            var error = difference * difference;

            if (error < section.MaxError || section.MaxError <= minimumError)
            {
                totalLength += (2d * chordLength + 2d * polygonLength) / 4d;
            }
            else
            {
                var subError = section.MaxError / 2d;
                waiting.Push((section.Section.Subsection(0d, 0.5d), subError));
                waiting.Push((section.Section.Subsection(0.5d, 1d), subError));
            }
        }

        return totalLength;
    }
}
