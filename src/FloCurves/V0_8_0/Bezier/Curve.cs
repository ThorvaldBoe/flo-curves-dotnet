using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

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
        var waiting = new Stack<(TPoint Start, TPoint Control1, TPoint Control2, TPoint End, double MaxError)>();
        waiting.Push((StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, maxError));
        var totalLength = 0d;

        while (waiting.TryPop(out var section))
        {
            var polygonLength = section.Start.DistanceTo(section.Control1)
                + section.Control1.DistanceTo(section.Control2)
                + section.Control2.DistanceTo(section.End);
            var chordLength = section.Start.DistanceTo(section.End);
            var difference = polygonLength - chordLength;
            var error = difference * difference;

            if (error < section.MaxError || section.MaxError <= minimumError)
            {
                totalLength += (2d * chordLength + 2d * polygonLength) / 4d;
            }
            else
            {
                var split = CubicBezierCore.Subdivide4(0.5d, section.Start, section.Control1, section.Control2, section.End);
                var left = split.Left;
                var right = split.Right;
                var subError = section.MaxError / 2d;
                waiting.Push((left.Start, left.Control1, left.Control2, left.End, subError));
                waiting.Push((right.Start, right.Control1, right.Control2, right.End, subError));
            }
        }

        return totalLength;
    }
}
