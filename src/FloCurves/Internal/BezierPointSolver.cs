namespace FloCurves.Internal;

internal static class RealPolynomialRoots
{
    internal static List<double> SolveQuadratic(double a, double b, double c)
    {
        if (a == 0d)
        {
            if (b == 0d) return c == 0d ? [0d] : [];
            return [-c / b];
        }

        var discriminant = b * b - 4d * a * c;
        if (discriminant < 0d) return [];
        if (discriminant == 0d) return [-b / (2d * a)];

        var squareRoot = Math.Sqrt(discriminant);
        var q = -0.5d * (b + Math.CopySign(squareRoot, b));
        var first = q / a;
        var second = c / q;
        return first < second ? [first, second] : [second, first];
    }

    internal static List<double> SolveCubic(double a, double b, double c, double d)
    {
        if (Math.Abs(a) < 1e-15d) return SolveQuadratic(b, c, d);

        var normalizedB = b / a;
        var normalizedC = c / a;
        var normalizedD = d / a;
        var p = normalizedC - normalizedB * normalizedB / 3d;
        var q = 2d * normalizedB * normalizedB * normalizedB / 27d
            - normalizedB * normalizedC / 3d + normalizedD;
        var discriminant = q * q / 4d + p * p * p / 27d;
        var shift = normalizedB / 3d;

        if (discriminant > 0d)
        {
            var squareRoot = Math.Sqrt(discriminant);
            return [Math.Cbrt(-q / 2d + squareRoot) + Math.Cbrt(-q / 2d - squareRoot) - shift];
        }

        if (discriminant == 0d)
        {
            var u = Math.Cbrt(-q / 2d);
            var first = 2d * u - shift;
            var second = -u - shift;
            if (first == second) return [first];
            return first < second ? [first, second] : [second, first];
        }

        var radius = 2d * Math.Sqrt(-p / 3d);
        var cosine = -q / (2d * Math.Sqrt(-(p * p * p) / 27d));
        var angle = Math.Acos(Math.Clamp(cosine, -1d, 1d)) / 3d;
        var roots = new List<double>(3)
        {
            radius * Math.Cos(angle) - shift,
            radius * Math.Cos(angle - 2d * Math.PI / 3d) - shift,
            radius * Math.Cos(angle - 4d * Math.PI / 3d) - shift
        };
        roots.Sort();
        return roots;
    }
}

internal static class BezierPointSolver
{
    internal static List<double> SolveBasisForT(double w1, double w2, double w3, double w4, double point)
    {
        var d = w1 - point;
        var c = 3d * (w2 - w1);
        var b = 3d * (w3 - w2) - c;
        var a = w4 - w1 - c - b;
        var roots = Math.Abs(a) < 0.00000001d
            ? RealPolynomialRoots.SolveQuadratic(b, c, d)
            : RealPolynomialRoots.SolveCubic(a, b, c, d);
        roots.Sort();
        return roots;
    }

    internal static double? SolveCurveForT<TPoint>(
        TPoint start, TPoint control1, TPoint control2, TPoint end, TPoint point,
        Func<double, TPoint> pointAt, double accuracy, bool use031EndpointClipping)
        where TPoint : Geometry.ICoordinate<TPoint>
    {
        for (var dimension = 0; dimension < TPoint.ComponentCount; dimension++)
        {
            var w1 = start.GetComponent(dimension);
            var w2 = control1.GetComponent(dimension);
            var w3 = control2.GetComponent(dimension);
            var w4 = end.GetComponent(dimension);
            var p = point.GetComponent(dimension);
            var roots = SolveBasisForT(w1, w2, w3, w4, p);

            if (use031EndpointClipping)
            {
                for (var index = 0; index < roots.Count; index++)
                {
                    if (roots[index] < 0d && roots[index] > -0.001d) roots[index] = 0d;
                    if (roots[index] > 1d && roots[index] < 1.001d) roots[index] = 1d;
                }
                roots.RemoveAll(root => root < 0d || root > 1d);
            }
            else
            {
                roots.RemoveAll(root => root <= 0d || root >= 1d);
                const double tinyT = 1e-6d;
                if (w1 == p)
                {
                    roots.RemoveAll(root => root <= tinyT);
                    roots.Insert(0, 0d);
                }
                if (w4 == p)
                {
                    roots.RemoveAll(root => root >= 1d - tinyT);
                    roots.Add(1d);
                }
            }

            foreach (var t in roots)
            {
                if (t < -0.001d || t > 1.001d) continue;
                if (pointAt(t).IsNearTo(point, accuracy)) return t;
            }
        }

        return null;
    }
}
