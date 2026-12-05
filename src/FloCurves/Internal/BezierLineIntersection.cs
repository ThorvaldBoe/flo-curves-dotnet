using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class BezierLineIntersection
{
    internal static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> IntersectsRay<TPoint>(
        TPoint w1, TPoint w2, TPoint w3, TPoint w4, TPoint lineStart, TPoint lineEnd, double endpointTolerance)
        where TPoint : ICoordinate2D<TPoint>
    {
        var lineA = lineEnd.Y - lineStart.Y;
        var lineB = lineStart.X - lineEnd.X;
        var lineC = lineStart.X * (lineStart.Y - lineEnd.Y) + lineStart.Y * (lineEnd.X - lineStart.X);
        if (lineA == 0d && lineB == 0d) return [];

        var x = BezierCoefficients(w1.X, w2.X, w3.X, w4.X);
        var y = BezierCoefficients(w1.Y, w2.Y, w3.Y, w4.Y);
        var coefficients = (A: lineA * x.A + lineB * y.A,
            B: lineA * x.B + lineB * y.B,
            C: lineA * x.C + lineB * y.C,
            D: lineA * x.D + lineB * y.D + lineC);

        List<double> roots;
        if (Math.Abs(coefficients.A) < 1e-8d)
        {
            if (Math.Abs(coefficients.B) < 1e-8d
                && Math.Abs(coefficients.C) < 1e-8d
                && Math.Abs(coefficients.D) < 1e-8d)
                roots = [0d, 1d];
            else
                roots = RealPolynomialRoots.SolveQuadratic(coefficients.B, coefficients.C, coefficients.D);
        }
        else
        {
            roots = RealPolynomialRoots.SolveCubic(coefficients.A, coefficients.B, coefficients.C, coefficients.D);
        }

        var result = new List<(double CurveT, double LineT, TPoint Point)>();
        var factor = Math.Sqrt(lineA * lineA + lineB * lineB);
        foreach (var rawT in roots)
        {
            var t = rawT;
            if (t < 0d && t > -0.01d
                && Math.Abs((lineA * w1.X + lineB * w1.Y + lineC) / factor) < endpointTolerance)
                t = 0d;
            else if (t > 1d && t < 1.01d
                && Math.Abs((lineA * w4.X + lineB * w4.Y + lineC) / factor) < endpointTolerance)
                t = 1d;

            if (t < 0d || t > 1d) continue;
            var point = CubicBezierCore.Basis(t, w1, w2, w3, w4);
            var lineT = Math.Abs(lineB) > Math.Abs(lineA)
                ? (point.X - lineStart.X) / (lineEnd.X - lineStart.X)
                : (point.Y - lineStart.Y) / (lineEnd.Y - lineStart.Y);
            result.Add((t, lineT, point));
        }
        return result;
    }

    internal static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> IntersectsLine<TPoint>(
        TPoint w1, TPoint w2, TPoint w3, TPoint w4, TPoint lineStart, TPoint lineEnd, double endpointTolerance)
        where TPoint : ICoordinate2D<TPoint>
        => IntersectsRay(w1, w2, w3, w4, lineStart, lineEnd, endpointTolerance)
            .Where(hit => hit.LineT >= 0d && hit.LineT <= 1d)
            .ToArray();

    private static (double A, double B, double C, double D) BezierCoefficients(double w1, double w2, double w3, double w4)
    {
        var c = 3d * (w2 - w1);
        var b = 3d * (w3 - w2) - c;
        var a = w4 - w1 - c - b;
        return (a, b, c, w1);
    }
}
