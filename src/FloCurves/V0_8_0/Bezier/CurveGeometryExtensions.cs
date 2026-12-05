using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

public static class CurveGeometryExtensions
{
    private const double MachineEpsilon = 2.2204460492503131e-16;

    public static TPoint NormalAtPos<TPoint>(this Curve<TPoint> curve, double t) where TPoint : ICoordinate2D<TPoint>
    {
        if (t == 0d) t = MachineEpsilon;
        else if (t == 1d) t = 1d - MachineEpsilon;
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        Span<double> components = stackalloc double[2] { -tangent.Y, tangent.X };
        return TPoint.FromComponents(components);
    }
}
