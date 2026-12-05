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
}
