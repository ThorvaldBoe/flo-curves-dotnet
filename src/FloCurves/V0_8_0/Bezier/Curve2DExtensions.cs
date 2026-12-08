using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>2D-only operations corresponding to the 0.8.0 BezierCurve2D blanket trait implementation.</summary>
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

    public static double NearestT<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierAlgorithms.NearestPointOnCurve((TCurve)curve, point);

    public static TPoint NearestPoint<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => curve.PointAtPos(curve.NearestT(point));

    public static double DistanceTo<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var nearestPoint = curve.NearestPoint(point);
        return nearestPoint.DistanceTo(point);
    }

    public static double Flatness<TCurve, TPoint>(this IBezierCurve<TCurve, TPoint> curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, controls, end) = curve.AllPoints();
        return CurveGeometryExtensions.Flatness(Curve<TPoint>.FromPoints(start, controls, end));
    }
}
