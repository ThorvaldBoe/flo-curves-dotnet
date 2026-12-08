using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class BezierLineIntersection
{
    internal static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> IntersectsRay<TPoint>(
        TPoint w1, TPoint w2, TPoint w3, TPoint w4, TPoint lineStart, TPoint lineEnd, double endpointTolerance,
        bool useRoots008 = true)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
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
                roots = useRoots008
                    ? RealPolynomialRoots.SolveQuadratic(coefficients.B, coefficients.C, coefficients.D)
                    : RealPolynomialRoots.SolveQuadratic006(coefficients.B, coefficients.C, coefficients.D);
        }
        else
        {
            roots = RealPolynomialRoots.SolveCubic(coefficients.A, coefficients.B, coefficients.C, coefficients.D,
                useRoots006: !useRoots008);
        }
        var result = new List<(double CurveT, double LineT, TPoint Point)>();
        var factor = Math.Sqrt(lineA * lineA + lineB * lineB);
        var normalizedA = lineA / factor;
        var normalizedB = lineB / factor;
        var normalizedC = lineC / factor;
        foreach (var rawT in roots)
        {
            var t = rawT;
            if (t < 0d && t > -0.01d
                && Math.Abs(w1.X * normalizedA + w1.Y * normalizedB + normalizedC) < endpointTolerance)
                t = 0d;
            else if (t > 1d && t < 1.01d
                && Math.Abs(w4.X * normalizedA + w4.Y * normalizedB + normalizedC) < endpointTolerance)
                t = 1d;

            if (!(t >= 0d && t <= 1d)) continue;
            var point = CubicBezierCore.DeCasteljau4(t, w1, w2, w3, w4);
            var lineT = Math.Abs(lineB) > Math.Abs(lineA)
                ? (point.X - lineStart.X) / (lineEnd.X - lineStart.X)
                : (point.Y - lineStart.Y) / (lineEnd.Y - lineStart.Y);
            result.Add((t, lineT, point));
        }
        return result;
    }

    internal static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> IntersectsLine<TPoint>(
        TPoint w1, TPoint w2, TPoint w3, TPoint w4, TPoint lineStart, TPoint lineEnd, double endpointTolerance,
        bool useRoots008 = true)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => IntersectsRay(w1, w2, w3, w4, lineStart, lineEnd, endpointTolerance, useRoots008)
            .Where(hit => hit.LineT >= 0d && hit.LineT <= 1d)
            .ToArray();

    private static (double A, double B, double C, double D) BezierCoefficients(double w1, double w2, double w3, double w4)
        => (w4 - (3d * w3) + (3d * w2) - w1,
            (3d * w3) - (6d * w2) + (3d * w1),
            (3d * w2) - (3d * w1),
            w1);
}
