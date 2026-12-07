using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Operations that reshape a cubic curve while preserving its endpoints.</summary>
public static partial class CurveDeformation
{
    /// <summary>Moves the point at parameter <paramref name="t"/> by an offset vector and recomputes both controls.</summary>
    public static Curve<TPoint> MovePoint<TPoint>(Curve<TPoint> curve, double t, TPoint offset)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var controls = CurveDeformationGeometry.MovePoint(curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, t, offset);
        return Curve<TPoint>.FromPoints(curve.StartPoint, controls, curve.EndPoint);
    }
}
