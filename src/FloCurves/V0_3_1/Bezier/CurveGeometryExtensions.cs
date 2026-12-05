using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public static class CurveGeometryExtensions
{
    public static TPoint NormalAtPos<TPoint>(this Curve<TPoint> curve, double t) where TPoint : ICoordinate2D<TPoint>
    {
        var tangent = CubicBezierGeometry.TangentAt(t, curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        Span<double> components = stackalloc double[2] { -tangent.Y, tangent.X };
        return TPoint.FromComponents(components);
    }
}
