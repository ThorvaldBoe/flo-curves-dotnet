using FloCurves.V0_3_1.Bezier;
using FloCurves.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Bezier;

/// <summary>Tuple-returning convenience methods not present in the flo_curves 0.3.1 API.</summary>
public static class AllPointsExtensions
{
    public static (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints<TPoint>(
        this Curve<TPoint> curve) where TPoint : struct, ICoordinate<TPoint>
        => (curve.StartPoint, curve.ControlPoints, curve.EndPoint);

    public static (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints<TPoint>(
        this CurveSection<TPoint> curve) where TPoint : struct, ICoordinate<TPoint>
        => (curve.StartPoint, curve.ControlPoints, curve.EndPoint);
}
