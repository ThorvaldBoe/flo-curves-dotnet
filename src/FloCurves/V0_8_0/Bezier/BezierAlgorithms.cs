using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

public static class BezierAlgorithms
{
    public static TPoint Basis<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.Basis(t, w1, w2, w3, w4);
    public static TPoint DeCasteljau2<TPoint>(double t, TPoint w1, TPoint w2) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau2(t, w1, w2);
    public static TPoint DeCasteljau3<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau3(t, w1, w2, w3);
    public static TPoint DeCasteljau4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.DeCasteljau4(t, w1, w2, w3, w4);
    public static ((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Left, (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Right) Subdivide4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierCore.Subdivide4(t, w1, w2, w3, w4);
    public static (TPoint First, TPoint Second, TPoint Third) Derivative4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative4(w1, w2, w3, w4);
    public static (TPoint First, TPoint Second) Derivative3<TPoint>(TPoint w1, TPoint w2, TPoint w3) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative3(w1, w2, w3);
    public static TPoint Derivative2<TPoint>(TPoint w1, TPoint w2) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.Derivative2(w1, w2);
    public static IReadOnlyList<TPoint> DerivativeN<TPoint>(IReadOnlyList<TPoint> points) where TPoint : ICoordinate<TPoint>
    {
        var result = new TPoint[points.Count - 1];
        for (var index = 0; index < result.Length; index++) result[index] = (points[index + 1] - points[index]) * result.Length;
        return result;
    }
    public static IReadOnlyList<double> FindExtremities<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.FindExtremities(w1, w2, w3, w4);
    public static (TPoint Min, TPoint Max) BoundingBox4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : ICoordinate<TPoint> => CubicBezierGeometry.BoundingBox4(w1, w2, w3, w4);
}
