namespace FloCurves.Internal;

internal static class RealPolynomialRoots
{
    // flo_curves 0.8.0 resolves the published roots 0.0.8 crate, whose quadratic
    // solver is the unscaled stable-formula implementation below. Its Git tag
    // contains a later, scaled implementation that is not in the crate archive.
    // The 0.3.1 baseline selects the matching roots 0.0.6 routine below.
    // See LICENSES/roots-BSD-2-Clause.txt and THIRD_PARTY_NOTICES.md.
    internal static List<double> SolveQuadratic(double a, double b, double c)
    {
        if (a == 0d)
        {
            if (b == 0d) return c == 0d ? [0d] : [];
            return [-c / b];
        }

        var discriminant = b * b - 4d * a * c;
        if (discriminant < 0d) return [];
        var denominator = 2d * a;
        if (discriminant == 0d) return [-b / denominator];

        var squareRoot = Math.Sqrt(discriminant);
        var (sameSign, differentSign) = b < 0d
            ? (-b + squareRoot, -b - squareRoot)
            : (-b - squareRoot, -b + squareRoot);

        double first, second;
        if (Math.Abs(sameSign) > Math.Abs(denominator))
        {
            var twiceC = 2d * c;
            if (Math.Abs(differentSign) > Math.Abs(denominator))
                (first, second) = (twiceC / sameSign, twiceC / differentSign);
            else
                (first, second) = (twiceC / sameSign, sameSign / denominator);
        }
        else
        {
            (first, second) = (differentSign / denominator, sameSign / denominator);
        }

        return first < second ? [first, second] : [second, first];
    }

    // Exact quadratic algorithm used by the roots 0.0.6 dependency.
    internal static List<double> SolveQuadratic006(double a, double b, double c)
    {
        if (a == 0d)
        {
            if (b == 0d) return c == 0d ? [0d] : [];
            return [-c / b];
        }

        var discriminant = b * b - 4d * a * c;
        if (discriminant < 0d) return [];
        var denominator = 2d * a;
        if (discriminant == 0d) return [-b / denominator];

        var squareRoot = Math.Sqrt(discriminant);
        var (sameSign, differentSign) = b < 0d
            ? (-b + squareRoot, -b - squareRoot)
            : (-b - squareRoot, -b + squareRoot);

        double first, second;
        if (Math.Abs(sameSign) > Math.Abs(denominator))
        {
            var twiceC = 2d * c;
            if (Math.Abs(differentSign) > Math.Abs(denominator))
                (first, second) = (twiceC / sameSign, twiceC / differentSign);
            else
                (first, second) = (twiceC / sameSign, sameSign / denominator);
        }
        else
        {
            (first, second) = (differentSign / denominator, sameSign / denominator);
        }

        return first < second ? [first, second] : [second, first];
    }

    internal static List<double> SolveCubic(double a, double b, double c, double d, bool useRoots006 = false)
    {
        if (a == 0d) return useRoots006 ? SolveQuadratic006(b, c, d) : SolveQuadratic(b, c, d);
        if (b == 0d) return SolveCubicDepressed(c / a, d / a, useRoots006);
        if (a == 1d) return SolveCubicNormalized(b, c, d);

        const double two = 2d, three = 3d, four = 4d, nine = 9d, eighteen = 18d, twentySeven = 27d;
        var discriminant = eighteen * a * b * c * d - four * b * b * b * d + b * b * c * c
            - four * a * c * c * c - twentySeven * a * a * d * d;
        var d0 = b * b - three * a * c;
        var d1 = two * b * b * b - nine * a * b * c + twentySeven * a * a * d;
        if (discriminant < 0d)
        {
            var squareRoot = Math.Sqrt(-twentySeven * a * a * discriminant);
            var cValue = RustCbrt((d1 < 0d ? d1 - squareRoot : d1 + squareRoot) / two);
            return Normalize([-(b + cValue + d0 / cValue) / (three * a)]);
        }
        if (discriminant == 0d)
        {
            if (d0 == 0d) return [-b / (a * three)];
            return Normalize([
                (nine * a * d - b * c) / (d0 * two),
                (four * a * b * c - nine * a * a * d - b * b * b) / (a * d0)
            ]);
        }

        var c3Imag = Math.Sqrt(twentySeven * a * a * discriminant) / two;
        var c3Real = d1 / two;
        var c3Module = Math.Sqrt(c3Imag * c3Imag + c3Real * c3Real);
        var c3Phase = two * Math.Atan(c3Imag / (c3Real + c3Module));
        var cModule = RustCbrt(c3Module);
        var cPhase = c3Phase / three;
        var cReal = cModule * Math.Cos(cPhase);
        var cImag = cModule * Math.Sin(cPhase);
        var x0 = -(b + cReal + d0 * cReal / (cModule * cModule)) / (three * a);
        var eReal = -0.5d;
        var eImag = Math.Sqrt(three) / two;
        var c1Real = cReal * eReal - cImag * eImag;
        var c1Imag = cReal * eImag + cImag * eReal;
        var x1 = -(b + c1Real + d0 * c1Real / (c1Real * c1Real + c1Imag * c1Imag)) / (three * a);
        var c2Real = c1Real * eReal - c1Imag * eImag;
        var c2Imag = c1Real * eImag + c1Imag * eReal;
        var x2 = -(b + c2Real + d0 * c2Real / (c2Real * c2Real + c2Imag * c2Imag)) / (three * a);
        return Normalize([x0, x1, x2]);
    }

    private static List<double> SolveCubicDepressed(double a1, double a0, bool useRoots006)
    {
        const double two = 2d, three = 3d, four = 4d, twentySeven = 27d;
        if (a1 == 0d) return [-RustCbrt(a0)];
        if (a0 == 0d)
        {
            var quadraticRoots = useRoots006
                ? SolveQuadratic006(1d, 0d, a1)
                : SolveQuadratic(1d, 0d, a1);
            return Normalize(quadraticRoots.Append(0d));
        }
        var discriminant = a0 * a0 / four + a1 * a1 * a1 / twentySeven;
        if (discriminant < 0d)
        {
            var radius = Math.Sqrt(-four * a1 / three);
            var angle = Math.Acos(-four * a0 / (radius * radius * radius)) / three;
            var roots = new[]
            {
                radius * Math.Cos(angle),
                radius * Math.Cos(angle + TwoThirdsPi),
                radius * Math.Cos(angle - TwoThirdsPi)
            };
            if (!useRoots006) return Normalize(roots);

            // The 0.3.1 roots 0.0.6 path uses a different platform trig implementation than .NET.
            // Refine once so endpoint intersections do not move just beyond the finite line by a few ULPs.
            return Normalize(roots.Select(root =>
            {
                var derivative = three * root * root + a1;
                return root - (root * root * root + a1 * root + a0) / derivative;
            }));
        }
        var sqrt = Math.Sqrt(discriminant);
        var halfA0 = a0 / two;
        var root = RustCbrt(sqrt - halfA0) - RustCbrt(sqrt + halfA0);
        return discriminant == 0d ? Normalize([root, halfA0]) : [root];
    }

    private static List<double> SolveCubicNormalized(double a2, double a1, double a0)
    {
        const double two = 2d, three = 3d, nine = 9d, twentySeven = 27d, fiftyFour = 54d;
        var q = (three * a1 - a2 * a2) / nine;
        var r = (nine * a2 * a1 - twentySeven * a0 - two * a2 * a2 * a2) / fiftyFour;
        var q3 = q * q * q;
        var discriminant = q3 + r * r;
        var shift = a2 / three;
        if (discriminant < 0d)
        {
            var angle = Math.Acos(r / Math.Sqrt(-q3)) / three;
            var factor = two * Math.Sqrt(-q);
            return Normalize([
                factor * Math.Cos(angle) - shift,
                factor * Math.Cos(angle - TwoThirdsPi) - shift,
                factor * Math.Cos(angle + TwoThirdsPi) - shift
            ]);
        }
        var sqrt = Math.Sqrt(discriminant);
        var s = RustCbrt(r + sqrt);
        var t = RustCbrt(r - sqrt);
        if (s == t)
        {
            var pair = s + t;
            return pair == 0d ? [pair - shift] : Normalize([pair - shift, -pair / two - shift]);
        }
        return [s + t - shift];
    }

    // Match roots 0.0.8: 2 * FRAC_PI_3 rounds one ULP differently from 2 * (PI / 3).
    private const double TwoThirdsPi = 2.0943951023931957d;

    private static double RustCbrt(double value)
    {
        if (value == 0d) return value;
        return value < 0d ? -Math.Pow(-value, 1d / 3d) : Math.Pow(value, 1d / 3d);
    }

    private static List<double> Normalize(IEnumerable<double> roots)
    {
        var result = new List<double>();
        foreach (var root in roots)
        {
            var position = 0;
            var exists = false;
            for (; position < result.Count; position++)
            {
                if (result[position] == root)
                {
                    exists = true;
                    break;
                }
                if (result[position] > root) break;
            }
            if (!exists) result.Insert(position, root);
        }
        return result;
    }
}

internal static class BezierPointSolver
{
    internal static List<double> SolveBasisForT(double w1, double w2, double w3, double w4, double point, bool use031Behavior = false)
    {
        var d = w1 - point;
        var c = 3d * (w2 - w1);
        var b = 3d * (w3 - w2) - c;
        var a = w4 - w1 - c - b;
        var roots = Math.Abs(a) < 0.00000001d
            ? use031Behavior
                ? RealPolynomialRoots.SolveQuadratic006(b, c, d)
                : RealPolynomialRoots.SolveQuadratic(b, c, d)
            : RealPolynomialRoots.SolveCubic(a, b, c, d, useRoots006: use031Behavior);

        if (use031Behavior)
        {
            // The 0.3.1 source clamps roots just outside [0, 1] by 0.001,
            // then retains the inclusive interval. It does not separately
            // inject endpoint roots or pre-check the control-point range.
            for (var index = 0; index < roots.Count; index++)
            {
                var root = roots[index];
                if (root < 0d && root > -0.001d) root = 0d;
                if (root > 1d && root < 1.001d) root = 1d;
                roots[index] = root;
            }
            roots.RemoveAll(root => !(root >= 0d && root <= 1d));
            return roots;
        }

        // flo_curves 0.8.0 retains strict interior roots, then restores exact
        // endpoint matches using its 1e-6 endpoint tolerance.
        roots.RemoveAll(root => !(root > 0d && root < 1d));
        if (w1 == point)
        {
            roots.RemoveAll(root => root <= 1e-6d);
            roots.Insert(0, 0d);
        }
        if (w4 == point)
        {
            roots.RemoveAll(root => root >= 1d - 1e-6d);
            roots.Add(1d);
        }
        return roots;
    }

    internal static double? SolveCurveForT<TPoint>(
        TPoint start, TPoint control1, TPoint control2, TPoint end, TPoint point,
        Func<double, TPoint> pointAt, double accuracy, bool use031Behavior)
        where TPoint : struct, Geometry.ICoordinate<TPoint>
    {
        for (nuint dimension = 0; dimension < TPoint.ComponentCount; dimension++)
        {
            var w1 = start.GetComponent(dimension);
            var w2 = control1.GetComponent(dimension);
            var w3 = control2.GetComponent(dimension);
            var w4 = end.GetComponent(dimension);
            var p = point.GetComponent(dimension);
            var roots = SolveBasisForT(w1, w2, w3, w4, p, use031Behavior);

            foreach (var t in roots)
            {
                // 0.3.1 uses `t < min || t > max`, while 0.8.0 uses
                // RangeInclusive::contains; the NaN path differs.
                if (use031Behavior
                    ? t < -0.001d || t > 1.001d
                    : !(t >= -0.001d && t <= 1.001d)) continue;
                if (pointAt(t).IsNearTo(point, accuracy)) return t;
            }
        }

        return null;
    }
}
