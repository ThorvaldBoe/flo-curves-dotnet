using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier;

public static class CurveGeometryExtensions
{
    private const double MachineEpsilon = 2.2204460492503131e-16;

    /// <summary>Returns the maximum perpendicular distance of either control point from the endpoint baseline.</summary>
    public static double Flatness<TPoint>(this Curve<TPoint> curve) where TPoint : ICoordinate2D<TPoint>
    {
        var baseline = LineOperations.Coefficients(curve.StartPoint, curve.EndPoint);
        return Math.Max(
            Math.Abs(baseline.DistanceTo(curve.ControlPoints.Control1)),
            Math.Abs(baseline.DistanceTo(curve.ControlPoints.Control2)));
    }

    public static TPoint NormalAtPos<TPoint>(this Curve<TPoint> curve, double t) where TPoint : ICoordinate2D<TPoint>
    {
        if (t == 0d) t = MachineEpsilon;
        else if (t == 1d) t = 1d - MachineEpsilon;
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        Span<double> components = stackalloc double[2] { -tangent.Y, tangent.X };
        return TPoint.FromComponents(components);
    }
}
