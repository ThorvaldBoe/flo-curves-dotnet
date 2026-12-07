using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>A 0.3.1 section that retains the source curve implementation.</summary>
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
            point, PointAtPos, 0.05d, true);

    public CurveSection<TCurve, TPoint> Clone() => (CurveSection<TCurve, TPoint>)MemberwiseClone();
    public Curve<TPoint> Reverse() => ToCurve().Reverse();
    public (Curve<TPoint> Left, Curve<TPoint> Right) Subdivide(double t) => ToCurve().Subdivide(t);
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

    public double EstimateLength(double maxT)
    {
        var previous = PointAtPos(0d);
        var length = 0d;
        for (var subdivision = 1; subdivision < 16; subdivision++)
        {
            var next = PointAtPos(subdivision / 16d * maxT);
            length += previous.DistanceTo(next);
            previous = next;
        }
        return length;
    }

    internal Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
}

public static class GenericCurveSectionExtensions
{
    public static CurveSection<TCurve, TPoint> Section<TCurve, TPoint>(this TCurve curve, double tMin, double tMax)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => new(curve, tMin, tMax);
}
