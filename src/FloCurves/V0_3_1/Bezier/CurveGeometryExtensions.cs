using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public static class CurveGeometryExtensions
{
    /// <summary>Returns the 2D normal components for a tangent, matching the pinned Normalize implementation.</summary>
    public static TPoint ToNormal<TPoint>(this TPoint point, TPoint tangent)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TPoint.FromComponents(stackalloc double[2] { -tangent.Y, tangent.X });

    /// <summary>Evaluates a generic curve's tangent at the specified parameter.</summary>
    public static TPoint TangentAtPos<TCurve, TPoint>(this TCurve curve, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => Tangent<TPoint>.From<TCurve>(curve).At(t);

    public static TPoint NormalAtPos<TCurve, TPoint>(this TCurve curve, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var point = curve.PointAtPos(t);
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        return ToNormal(point, tangent);
    }

    public static TPoint NormalAtPos<TPoint>(this Curve<TPoint> curve, double t) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var point = curve.PointAtPos(t);
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        return ToNormal(point, tangent);
    }
}
