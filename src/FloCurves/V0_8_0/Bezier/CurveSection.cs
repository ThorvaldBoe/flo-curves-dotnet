using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

public sealed class CurveSection<TPoint> where TPoint : ICoordinate<TPoint>
{
    private readonly Curve<TPoint> curve;
    private readonly double tMin;
    private readonly double tScale;
    private (TPoint Control1, TPoint Control2)? controlPoints;

    public CurveSection(Curve<TPoint> curve, double tMin, double tMax)
        => (this.curve, this.tMin, tScale) = (curve, tMin, tMax - tMin);

    public double TForT(double t) => t * tScale + tMin;
    public bool IsTiny => Math.Abs(tScale) < 0.001d;
    public TPoint StartPoint => curve.PointAtPos(TForT(0d));
    public TPoint EndPoint => curve.PointAtPos(TForT(1d));
    public TPoint PointAtPos(double t) => curve.PointAtPos(TForT(t));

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

    public (double Min, double Max) OriginalCurveTValues() => (tMin, tMin + tScale);

    public double SectionTForOriginalT(double t) => (t - tMin) / tScale;

    public Curve<TPoint> ToCurve() => Curve<TPoint>.FromPoints(StartPoint, ControlPoints, EndPoint);
}

public static class CurveSectionExtensions
{
    public static CurveSection<TPoint> Section<TPoint>(this Curve<TPoint> curve, double tMin, double tMax)
        where TPoint : ICoordinate<TPoint> => new(curve, tMin, tMax);
}
