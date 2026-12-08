using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CubicBezierGeometry
{
    internal static (double A, double B, double C, double D) BezierCoefficients<TPoint>(nuint dimension, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var p1 = w1.GetComponent(dimension);
        var p2 = w2.GetComponent(dimension);
        var p3 = w3.GetComponent(dimension);
        var p4 = w4.GetComponent(dimension);
        return (p4 - 3d * p3 + 3d * p2 - p1, 3d * p3 - 6d * p2 + 3d * p1, 3d * p2 - 3d * p1, p1);
    }

    internal static (TPoint First, TPoint Second, TPoint Third) Derivative4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint> => ((w2 - w1) * 3d, (w3 - w2) * 3d, (w4 - w3) * 3d);

    internal static (TPoint First, TPoint Second) Derivative3<TPoint>(TPoint w1, TPoint w2, TPoint w3)
        where TPoint : struct, ICoordinate<TPoint> => ((w2 - w1) * 2d, (w3 - w2) * 2d);

    internal static TPoint Derivative2<TPoint>(TPoint w1, TPoint w2)
        where TPoint : struct, ICoordinate<TPoint> => w2 - w1;

    internal static TPoint TangentAt<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var derivative = Derivative4(w1, w2, w3, w4);
        return CubicBezierCore.DeCasteljau3(t, derivative.First, derivative.Second, derivative.Third);
    }

    internal static IReadOnlyList<double> FindExtremities<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var extremes = new List<double> { 1d };
        for (nuint component = 0; component < TPoint.ComponentCount; component++)
        {
            var p1 = w1.GetComponent(component);
            var p2 = w2.GetComponent(component);
            var p3 = w3.GetComponent(component);
            var p4 = w4.GetComponent(component);
            var a = (-p1 + p2 * 3d - p3 * 3d + p4) * 3d;
            var b = (p1 - p2 * 2d + p3) * 6d;
            var c = (p2 - p1) * 3d;

            var discriminant = b * b - a * c * 4d;
            var root1 = (-b + Math.Sqrt(discriminant)) / (a * 2d);
            var root2 = (-b - Math.Sqrt(discriminant)) / (a * 2d);
            if (root1 > 0d && root1 < 1d) extremes.Add(root1);
            if (root2 > 0d && root2 < 1d) extremes.Add(root2);

            var aa = 2d * (b - a);
            var bb = 2d * (c - a);
            if (aa != 0d)
            {
                var root3 = -bb / aa;
                if (root3 > 0d && root3 < 1d) extremes.Add(root3);
            }
        }
        return extremes;
    }

    internal static (TPoint Min, TPoint Max) BoundingBox4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var point = CubicBezierCore.DeCasteljau4(0d, w1, w2, w3, w4);
        var min = point;
        var max = point;
        foreach (var t in FindExtremities(w1, w2, w3, w4))
        {
            point = CubicBezierCore.DeCasteljau4(t, w1, w2, w3, w4);
            min = TPoint.FromSmallestComponents(min, point);
            max = TPoint.FromBiggestComponents(max, point);
        }
        return (min, max);
    }
}
