using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public sealed class CurveSection<TPoint> : IBezierCurve<CurveSection<TPoint>, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    private readonly Curve<TPoint> curve;
    private readonly double tMin;
    private readonly double tScale;
    private (TPoint Control1, TPoint Control2)? controlPoints;

    public CurveSection(Curve<TPoint> curve, double tMin, double tMax)
        => (this.curve, this.tMin, tScale) = (curve, tMin, tMax - tMin);

    public double TForT(double t) => t * tScale + tMin;
    public CurveSection<TPoint> Clone() => (CurveSection<TPoint>)MemberwiseClone();
    public bool IsTiny => Math.Abs(TForT(1d) - tMin) < 0.001d;
    public TPoint StartPoint => curve.PointAtPos(TForT(0d));
    public TPoint EndPoint => curve.PointAtPos(TForT(1d));
    public TPoint PointAtPos(double t) => curve.PointAtPos(TForT(t));

    public double? TForPoint(TPoint point)
        => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint,
            point, PointAtPos, 0.05d, true);

    public Curve<TPoint> Reverse() => Curve<TPoint>.FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);
    public TResultCurve Reverse<TResultCurve>() where TResultCurve : IBezierCurveFactory<TResultCurve, TPoint>
        => TResultCurve.FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);

    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t) => ToCurve().Subdivide(t);
    public (TResultCurve Left, TResultCurve Right) Subdivide<TResultCurve>(double t)
        where TResultCurve : IBezierCurveFactory<TResultCurve, TPoint>
    {
        var pieces = BezierAlgorithms.Subdivide4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return (TResultCurve.FromPoints(pieces.Left.Start, (pieces.Left.Control1, pieces.Left.Control2), pieces.Left.End),
            TResultCurve.FromPoints(pieces.Right.Start, (pieces.Right.Control1, pieces.Right.Control2), pieces.Right.End));
    }

    public (TPoint Min, TPoint Max) BoundingBox()
        => CubicBezierGeometry.BoundingBox4(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    public TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public (TPoint Min, TPoint Max) FastBoundingBox() => ToCurve().FastBoundingBox();

    public TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = FastBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    public IReadOnlyList<double> SearchWithBounds(double maxError, Func<TPoint, TPoint, bool> match)
    {
        var section = ToCurve();
        return BezierAlgorithms.SearchBounds4(maxError, section.StartPoint, section.ControlPoints.Control1,
            section.ControlPoints.Control2, section.EndPoint, match);
    }

    public IReadOnlyList<double> FindExtremities() => ToCurve().FindExtremities();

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

    public (TPoint Control1, TPoint Control2) ControlPoints
    {
        get
        {
            if (controlPoints is { } cached) return cached;
            var right = CubicBezierCore.Subdivide4(tMin, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint).Right;
            var tMax = tScale / (1d - tMin);
            var section = CubicBezierCore.Subdivide4(tMax, right.Start, right.Control1, right.Control2, right.End).Left;
            controlPoints = (section.Control1, section.Control2);
            return controlPoints.Value;
        }
    }

    public CurveSection<TPoint> Subsection(double tMin, double tMax)
        => new(curve, TForT(tMin), TForT(tMax));

    public CurveSection<TPoint> Section(double tMin, double tMax) => Subsection(tMin, tMax);

    public (double Min, double Max) OriginalCurveTValues() => (tMin, tMin + tScale);

    public double SectionTForOriginalT(double t) => (t - tMin) / tScale;

    internal Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
}

public static class CurveSectionExtensions
{
    public static CurveSection<TPoint> Section<TPoint>(this Curve<TPoint> curve, double tMin, double tMax)
        where TPoint : struct, ICoordinate<TPoint> => new(curve, tMin, tMax);
}
