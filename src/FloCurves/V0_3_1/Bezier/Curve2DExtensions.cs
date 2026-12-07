using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>2D-only operations corresponding to the 0.3.1 BezierCurve2D blanket trait implementation.</summary>
public static class Curve2DExtensions
{
    public static CurveCategory Characteristics<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierAlgorithms.CharacterizeCurve(Curve<TPoint>.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint));

    public static CurveFeatures Features<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierAlgorithms.FeaturesForCurve(Curve<TPoint>.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint), accuracy);
}
