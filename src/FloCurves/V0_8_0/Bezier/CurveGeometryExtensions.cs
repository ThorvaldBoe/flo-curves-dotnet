using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier;

public static class CurveGeometryExtensions
{
    private const double MachineEpsilon = 2.2204460492503131e-16;

    /// <summary>Returns the 2D normal components for a tangent, matching the pinned Normalize implementation.</summary>
    public static TPoint ToNormal<TPoint>(this TPoint point, TPoint tangent)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TPoint.FromComponents(stackalloc double[2] { -tangent.Y, tangent.X });

    /// <summary>Evaluates a generic curve's tangent with the pinned endpoint adjustment.</summary>
    public static TPoint TangentAtPos<TCurve, TPoint>(this TCurve curve, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (t == 0d) t = MachineEpsilon;
        else if (t == 1d) t = 1d - MachineEpsilon;
        return Tangent<TPoint>.From<TCurve>(curve).At(t);
    }

    public static double ChordLength<TCurve, TPoint>(this TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => curve.StartPoint.DistanceTo(curve.EndPoint);

    public static double ControlPolygonLength<TCurve, TPoint>(this TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var control1 = curve.ControlPoints.Control1;
        var control2 = curve.ControlPoints.Control2;
        return curve.StartPoint.DistanceTo(control1)
            + control1.DistanceTo(control2)
            + control2.DistanceTo(curve.EndPoint);
    }

    /// <summary>Returns the maximum perpendicular distance of either control point from the endpoint baseline.</summary>
    public static double Flatness<TPoint>(this Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Flatness<TPoint>(curve.StartPoint, curve.ControlPoints.Control1,
            curve.ControlPoints.Control2, curve.EndPoint);

    private static double Flatness<TPoint>(TPoint start, TPoint control1, TPoint control2, TPoint end)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var baseline = LineOperations.Coefficients(start, end);
        return RustFloatMath.Max(
            Math.Abs(baseline.DistanceTo(control1)),
            Math.Abs(baseline.DistanceTo(control2)));
    }

    /// <summary>Returns whether a curve is small enough to represent a point, matching flo_curves 0.8.0.</summary>
    public static bool IsTiny<TPoint>(this Curve<TPoint> curve) where TPoint : struct, ICoordinate<TPoint>
    {
        const double maximumDistance = 1e-6d;
        return curve.StartPoint.IsNearTo(curve.EndPoint, maximumDistance)
            && curve.ControlPolygonLength() <= maximumDistance;
    }

    public static bool IsTiny<TCurve, TPoint>(this TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        const double maximumDistance = 1e-6d;
        var (start, control1, control2, end) =
            (curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        return start.IsNearTo(end, maximumDistance)
            && start.DistanceTo(control1) + control1.DistanceTo(control2) + control2.DistanceTo(end) <= maximumDistance;
    }

    public static TPoint NormalAtPos<TCurve, TPoint>(this TCurve curve, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (t == 0d) t = MachineEpsilon;
        else if (t == 1d) t = 1d - MachineEpsilon;
        var point = curve.PointAtPos(t);
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        return ToNormal(point, tangent);
    }

    public static TPoint NormalAtPos<TPoint>(this Curve<TPoint> curve, double t) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (t == 0d) t = MachineEpsilon;
        else if (t == 1d) t = 1d - MachineEpsilon;
        var point = curve.PointAtPos(t);
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        return ToNormal(point, tangent);
    }
}
