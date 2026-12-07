using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

public sealed class Tangent<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    private readonly (TPoint First, TPoint Second, TPoint Third) derivative;

    private Tangent((TPoint First, TPoint Second, TPoint Third) derivative) => this.derivative = derivative;

    public static Tangent<TPoint> From(Curve<TPoint> curve)
        => new(CubicBezierGeometry.Derivative4(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    public static Tangent<TPoint> From<TCurve>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        => new(CubicBezierGeometry.Derivative4(curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint));

    public TPoint At(double t) => CubicBezierCore.DeCasteljau3(t, derivative.First, derivative.Second, derivative.Third);
}
