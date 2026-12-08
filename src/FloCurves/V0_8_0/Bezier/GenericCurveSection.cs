using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>A 0.8.0 section that retains the source curve implementation.</summary>
public sealed class CurveSection<TCurve, TPoint> : IBezierCurve<CurveSection<TCurve, TPoint>, TPoint>
    where TCurve : IBezierCurve<TCurve, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    private readonly TCurve curve;
    private readonly double tMin;
    private readonly double tScale;
    private (TPoint Control1, TPoint Control2)? controlPoints;

    public CurveSection(TCurve curve, double tMin, double tMax)
        => (this.curve, this.tMin, tScale) = (curve, tMin, tMax - tMin);

    public double TForT(double t) => t * tScale + tMin;
    public bool IsTiny => Math.Abs(TForT(1d) - tMin) < 0.001d;
    public TPoint StartPoint => curve.PointAtPos(TForT(0d));
    public TPoint EndPoint => curve.PointAtPos(TForT(1d));
    public TPoint PointAtPos(double t) => curve.PointAtPos(TForT(t));

    public double? TForPoint(TPoint point)
        => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint,
            point, PointAtPos, 0.05d, false);

    public CurveSection<TCurve, TPoint> Clone() => (CurveSection<TCurve, TPoint>)MemberwiseClone();
    public Curve<TPoint> Reverse() => ToCurve().Reverse();
    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t) => ToCurve().Subdivide(t);
    public TResultCurve Reverse<TResultCurve>() where TResultCurve : IBezierCurveFactory<TResultCurve, TPoint>
        => TResultCurve.FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);
    public (TResultCurve Left, TResultCurve Right) Subdivide<TResultCurve>(double t)
        where TResultCurve : IBezierCurveFactory<TResultCurve, TPoint>
    {
        var pieces = BezierAlgorithms.Subdivide4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return (TResultCurve.FromPoints(pieces.Left.Start, (pieces.Left.Control1, pieces.Left.Control2), pieces.Left.End),
            TResultCurve.FromPoints(pieces.Right.Start, (pieces.Right.Control1, pieces.Right.Control2), pieces.Right.End));
    }
    public (double Min, double Max) OriginalCurveTValues() => (tMin, tMin + tScale);
    public double SectionTForOriginalT(double t) => (t - tMin) / tScale;

    public CurveSection<TCurve, TPoint> Subsection(double min, double max)
        => new(curve, TForT(min), TForT(max));

    public (TPoint Control1, TPoint Control2) ControlPoints
    {
        get
        {
            if (controlPoints is { } cached) return cached;
            var (w1, w2, w3, w4) = (curve.StartPoint, curve.ControlPoints.Control1,
                curve.ControlPoints.Control2, curve.EndPoint);
            var right = CubicBezierCore.Subdivide4(tMin, w1, w2, w3, w4).Right;
            var tMax = tScale / (1d - tMin);
            var section = CubicBezierCore.Subdivide4(tMax, right.Start, right.Control1, right.Control2, right.End).Left;
            controlPoints = (section.Control1, section.Control2);
            return controlPoints.Value;
        }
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
        => BezierAlgorithms.SearchBounds4(maxError, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, match);

    public IReadOnlyList<double> FindExtremities() => ToCurve().FindExtremities();

    public double CurveLength(double maxError) => EstimateLength(maxError);
    public double EstimateLength() => EstimateLength(0.01d);

    public double EstimateLength(double maxError)
    {
        const double minimumError = 1e-12d;
        var waiting = new Stack<(CurveSection<TCurve, TPoint> Section, double MaxError)>();
        waiting.Push((this, maxError));
        var totalLength = 0d;
        while (waiting.TryPop(out var item))
        {
            var polygonLength = item.Section.ControlPolygonLength();
            var chordLength = item.Section.ChordLength();
            var difference = polygonLength - chordLength;
            if (difference * difference < item.MaxError || item.MaxError <= minimumError)
                totalLength += (2d * chordLength + 2d * polygonLength) / 4d;
            else
            {
                var subError = item.MaxError / 2d;
                waiting.Push((item.Section.Subsection(0d, 0.5d), subError));
                waiting.Push((item.Section.Subsection(0.5d, 1d), subError));
            }
        }
        return totalLength;
    }

    public double ChordLength() => StartPoint.DistanceTo(EndPoint);
    public double ControlPolygonLength() => StartPoint.DistanceTo(ControlPoints.Control1)
        + ControlPoints.Control1.DistanceTo(ControlPoints.Control2) + ControlPoints.Control2.DistanceTo(EndPoint);

    internal Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
}

public static class GenericCurveSectionExtensions
{
    public static CurveSection<TCurve, TPoint> Section<TCurve, TPoint>(this TCurve curve, double tMin, double tMax)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => new(curve, tMin, tMax);
}
