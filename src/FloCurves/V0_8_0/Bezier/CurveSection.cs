using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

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

    public (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints()
        => (StartPoint, ControlPoints, EndPoint);

    public double? TForPoint(TPoint point)
        => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint,
            point, PointAtPos, 0.05d, false);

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

    public double CurveLength(double maxError) => EstimateLength(maxError);
    public double EstimateLength() => EstimateLength(0.01d);

    public double EstimateLength(double maxError)
    {
        const double minimumError = 1e-12d;
        var waiting = new Stack<(CurveSection<TPoint> Section, double MaxError)>();
        waiting.Push((this, maxError));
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

    public double ChordLength() => StartPoint.DistanceTo(EndPoint);

    public double ControlPolygonLength() => StartPoint.DistanceTo(ControlPoints.Control1)
        + ControlPoints.Control1.DistanceTo(ControlPoints.Control2)
        + ControlPoints.Control2.DistanceTo(EndPoint);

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
