using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CubicBezierCore
{
    internal static TPoint Basis<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var tSquared = t * t;
        var tCubed = tSquared * t;
        var oneMinusT = 1d - t;
        var oneMinusTSquared = oneMinusT * oneMinusT;
        var oneMinusTCubed = oneMinusTSquared * oneMinusT;
        return w1 * oneMinusTCubed
            + w2 * 3d * oneMinusTSquared * t
            + w3 * 3d * oneMinusT * tSquared
            + w4 * tCubed;
    }

    internal static TPoint DeCasteljau2<TPoint>(double t, TPoint w1, TPoint w2)
        where TPoint : struct, ICoordinate<TPoint> => w1 * (1d - t) + w2 * t;

    internal static TPoint DeCasteljau3<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var w1To2 = DeCasteljau2(t, w1, w2);
        var w2To3 = DeCasteljau2(t, w2, w3);
        return DeCasteljau2(t, w1To2, w2To3);
    }

    internal static TPoint DeCasteljau4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var w1To2 = DeCasteljau2(t, w1, w2);
        var w2To3 = DeCasteljau2(t, w2, w3);
        var w3To4 = DeCasteljau2(t, w3, w4);
        var left = DeCasteljau2(t, w1To2, w2To3);
        var right = DeCasteljau2(t, w2To3, w3To4);
        return DeCasteljau2(t, left, right);
    }

    internal static ((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Left,
        (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Right)
        Subdivide4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var wn1 = DeCasteljau2(t, w1, w2);
        var wn2 = DeCasteljau2(t, w2, w3);
        var wn3 = DeCasteljau2(t, w3, w4);
        var wnn1 = DeCasteljau2(t, wn1, wn2);
        var wnn2 = DeCasteljau2(t, wn2, wn3);
        var p = DeCasteljau2(t, wnn1, wnn2);
        return ((w1, wn1, wnn1, p), (p, wnn2, wn3, w4));
    }
}
