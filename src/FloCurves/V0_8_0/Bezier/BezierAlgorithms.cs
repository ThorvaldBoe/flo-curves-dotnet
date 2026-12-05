using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

public static class BezierAlgorithms
{
    public static TPoint Basis<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.Basis(t, w1, w2, w3, w4);
    public static TPoint DeCasteljau2<TPoint>(double t, TPoint w1, TPoint w2) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau2(t, w1, w2);
    public static TPoint DeCasteljau3<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau3(t, w1, w2, w3);
    public static TPoint DeCasteljau4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau4(t, w1, w2, w3, w4);
    public static double Basis(double t, double w1, double w2, double w3, double w4)
    {
        var oneMinusT = 1d - t;
        return w1 * oneMinusT * oneMinusT * oneMinusT
            + w2 * 3d * oneMinusT * oneMinusT * t
            + w3 * 3d * oneMinusT * t * t
            + w4 * t * t * t;
    }
    public static double DeCasteljau2(double t, double w1, double w2) => w1 * (1d - t) + w2 * t;
    public static double DeCasteljau3(double t, double w1, double w2, double w3)
        => DeCasteljau2(t, DeCasteljau2(t, w1, w2), DeCasteljau2(t, w2, w3));
    public static double DeCasteljau4(double t, double w1, double w2, double w3, double w4)
        => DeCasteljau2(t, DeCasteljau3(t, w1, w2, w3), DeCasteljau3(t, w2, w3, w4));
    public static ((double Start, double Control1, double Control2, double End) Left, (double Start, double Control1, double Control2, double End) Right) Subdivide4(double t, double w1, double w2, double w3, double w4)
    {
        var p01 = DeCasteljau2(t, w1, w2);
        var p12 = DeCasteljau2(t, w2, w3);
        var p23 = DeCasteljau2(t, w3, w4);
        var p012 = DeCasteljau2(t, p01, p12);
        var p123 = DeCasteljau2(t, p12, p23);
        var point = DeCasteljau2(t, p012, p123);
        return ((w1, p01, p012, point), (point, p123, p23, w4));
    }
    public static (double First, double Second, double Third) Derivative4(double w1, double w2, double w3, double w4)
        => (3d * (w2 - w1), 3d * (w3 - w2), 3d * (w4 - w3));
    public static (double First, double Second) Derivative3(double w1, double w2, double w3)
        => (2d * (w2 - w1), 2d * (w3 - w2));
    public static double Derivative2(double w1, double w2) => w2 - w1;
    public static ((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Left, (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Right) Subdivide4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.Subdivide4(t, w1, w2, w3, w4);
    public static (TPoint First, TPoint Second, TPoint Third) Derivative4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative4(w1, w2, w3, w4);
    public static (TPoint First, TPoint Second) Derivative3<TPoint>(TPoint w1, TPoint w2, TPoint w3) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative3(w1, w2, w3);
    public static TPoint Derivative2<TPoint>(TPoint w1, TPoint w2) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative2(w1, w2);
    public static IReadOnlyList<double> SolveBasisForT(double w1, double w2, double w3, double w4, double point)
    {
        var roots = BezierPointSolver.SolveBasisForT(w1, w2, w3, w4, point);
        roots.RemoveAll(root => root <= 0d || root >= 1d);
        const double tinyT = 1e-6d;
        if (w1 == point)
        {
            roots.RemoveAll(root => root <= tinyT);
            roots.Insert(0, 0d);
        }
        if (w4 == point)
        {
            roots.RemoveAll(root => root >= 1d - tinyT);
            roots.Add(1d);
        }
        return roots;
    }
    public static IReadOnlyList<TPoint> DerivativeN<TPoint>(IReadOnlyList<TPoint> points) where TPoint : ICoordinate<TPoint>
    {
        var result = new TPoint[points.Count - 1];
        for (var index = 0; index < result.Length; index++) result[index] = (points[index + 1] - points[index]) * result.Length;
        return result;
    }
    public static IReadOnlyList<double> SearchBounds4<TPoint>(double minSize, TPoint w1, TPoint w2, TPoint w3, TPoint w4, Func<TPoint, TPoint, bool> match) where TPoint : ICoordinate<TPoint> => CubicBezierSearch.SearchBounds4(minSize, w1, w2, w3, w4, match);
    public static IReadOnlyList<double> SearchBounds4(double minSize, double w1, double w2, double w3, double w4, Func<double, double, bool> match) => CubicBezierSearch.SearchBounds4(minSize, w1, w2, w3, w4, match);
    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsRay<TPoint>(Curve<TPoint> curve, (TPoint Start, TPoint End) line) where TPoint : ICoordinate2D<TPoint> => BezierLineIntersection.IntersectsRay(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, line.Start, line.End, 0.001d);
    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsLine<TPoint>(Curve<TPoint> curve, (TPoint Start, TPoint End) line) where TPoint : ICoordinate2D<TPoint> => BezierLineIntersection.IntersectsLine(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, line.Start, line.End, 0.001d);
    public static IReadOnlyList<double> FindExtremities<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.FindExtremities(w1, w2, w3, w4);
    public static (TPoint Min, TPoint Max) BoundingBox4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.BoundingBox4(w1, w2, w3, w4);
}
