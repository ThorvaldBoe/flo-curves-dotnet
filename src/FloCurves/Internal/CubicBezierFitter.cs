using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CubicBezierFitter
{
    internal static List<TCurve> FitLegacyFactory<TCurve, TPoint>(
        IReadOnlyList<TPoint> points, TPoint startTangent, TPoint endTangent, double maxError)
        where TCurve : FloCurves.V0_3_1.Bezier.IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (points.Count < 2) throw new ArgumentException("At least two points are required.", nameof(points));
        if (points.Count == 2)
        {
            var direction = points[1] - points[0];
            return [TCurve.FromPoints(points[0],
                (points[0] + direction * 0.33d, points[0] + direction * 0.66d), points[1])];
        }

        var chords = Chords(points);
        var curve = GenerateFactoryLegacy<TCurve, TPoint>(points, chords, startTangent, endTangent);
        var (error, split) = MaxErrorFactoryLegacy(points, chords, curve);

        if (error > maxError && error < maxError * 4d)
        {
            for (var iteration = 0; iteration < 4; iteration++)
            {
                chords = ReparameterizeFactoryLegacy(points, chords, curve);
                curve = GenerateFactoryLegacy<TCurve, TPoint>(points, chords, startTangent, endTangent);
                (error, split) = MaxErrorFactoryLegacy(points, chords, curve);
                if (error <= maxError) break;
            }
        }

        if (error <= maxError) return [curve];
        var centerTangent = (((points[split - 1] - points[split])
            + (points[split] - points[split + 1])) * 0.5d).ToUnitVector();
        var left = FitLegacyFactory<TCurve, TPoint>(points.Take(split + 1).ToArray(), startTangent, centerTangent, maxError);
        left.AddRange(FitLegacyFactory<TCurve, TPoint>(points.Skip(split).ToArray(), centerTangent * -1d, endTangent, maxError));
        return left;
    }

    private static TCurve GenerateFactoryLegacy<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TPoint startTangent, TPoint endTangent)
        where TCurve : FloCurves.V0_3_1.Bezier.IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var generated = Generate(points, chords, startTangent, endTangent);
        return TCurve.FromPoints(generated.Start, (generated.Control1, generated.Control2), generated.End);
    }

    private static (double Error, int Split) MaxErrorFactoryLegacy<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TCurve curve)
        where TCurve : FloCurves.V0_3_1.Bezier.IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var maxSquared = 0d;
        var split = 0;
        for (var index = 0; index < points.Count; index++)
        {
            var delta = points[index] - curve.PointAtPos(chords[index]);
            var squared = delta.Dot(delta);
            if (squared > maxSquared) (maxSquared, split) = (squared, index);
        }
        return (Math.Sqrt(maxSquared), split);
    }

    private static List<double> ReparameterizeFactoryLegacy<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TCurve curve)
        where TCurve : FloCurves.V0_3_1.Bezier.IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var q1 = curve.StartPoint;
        var (q2, q3) = curve.ControlPoints;
        var q4 = curve.EndPoint;
        var qn1 = (q2 - q1) * 3d;
        var qn2 = (q3 - q2) * 3d;
        var qn3 = (q4 - q3) * 3d;
        var qnn1 = (qn2 - qn1) * 2d;
        var qnn2 = (qn3 - qn2) * 2d;
        var result = new List<double>(points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            var t = chords[index];
            var qt = curve.PointAtPos(t);
            var qnt = CubicBezierCore.DeCasteljau3(t, qn1, qn2, qn3);
            var qnnt = CubicBezierCore.DeCasteljau2(t, qnn1, qnn2);
            var delta = qt - points[index];
            var numerator = delta.Dot(qnt);
            var denominator = qnt.Dot(qnt) + delta.Dot(qnnt);
            result.Add(denominator == 0d ? t : t - numerator / denominator);
        }
        return result;
    }

    internal static List<TCurve> FitFactory<TCurve, TPoint>(
        IReadOnlyList<TPoint> points, TPoint startTangent, TPoint endTangent, double maxError,
        bool useV081Refinement = false)
        where TCurve : FloCurves.V0_8_0.Bezier.IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (points.Count < 2) throw new ArgumentException("At least two points are required.", nameof(points));
        if (points.Count == 2)
        {
            var direction = points[1] - points[0];
            return [TCurve.FromPoints(points[0],
                (points[0] + direction * 0.33d, points[0] + direction * 0.66d), points[1])];
        }

        var chords = Chords(points);
        var curve = GenerateFactory<TCurve, TPoint>(points, chords, startTangent, endTangent);
        chords = ReparameterizeFactory(points, chords, curve, clampToUnitInterval: useV081Refinement);
        curve = GenerateFactory<TCurve, TPoint>(points, chords, startTangent, endTangent);
        var (error, split) = MaxErrorFactory(points, chords, curve);
        if (useV081Refinement ? error > maxError : error > maxError && error < maxError * 4d)
        {
            var lastError = error;
            var iterationLimit = useV081Refinement ? 8 : 4;
            for (var iteration = 1; iteration < iterationLimit; iteration++)
            {
                chords = ReparameterizeFactory(points, chords, curve, clampToUnitInterval: useV081Refinement);
                curve = GenerateFactory<TCurve, TPoint>(points, chords, startTangent, endTangent);
                (error, split) = MaxErrorFactory(points, chords, curve);
                if (useV081Refinement && error / lastError > 0.95d) break;
                if (error <= maxError) break;
                lastError = error;
            }
        }

        if (error <= maxError) return [curve];
        var centerTangent = (((points[split - 1] - points[split])
            + (points[split] - points[split + 1])) * 0.5d).ToUnitVector();
        var left = FitFactory<TCurve, TPoint>(points.Take(split + 1).ToArray(), startTangent, centerTangent, maxError, useV081Refinement);
        left.AddRange(FitFactory<TCurve, TPoint>(points.Skip(split).ToArray(), centerTangent * -1d, endTangent, maxError, useV081Refinement));
        return left;
    }

    private static TCurve GenerateFactory<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TPoint startTangent, TPoint endTangent)
        where TCurve : FloCurves.V0_8_0.Bezier.IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var generated = Generate(points, chords, startTangent, endTangent);
        return TCurve.FromPoints(generated.Start, (generated.Control1, generated.Control2), generated.End);
    }

    private static (double Error, int Split) MaxErrorFactory<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TCurve curve)
        where TCurve : FloCurves.V0_8_0.Bezier.IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var maxSquared = 0d;
        var split = 0;
        for (var index = 0; index < points.Count; index++)
        {
            var delta = points[index] - curve.PointAtPos(chords[index]);
            var squared = delta.Dot(delta);
            if (squared > maxSquared) (maxSquared, split) = (squared, index);
        }
        return (Math.Sqrt(maxSquared), split);
    }

    private static List<double> ReparameterizeFactory<TCurve, TPoint>(IReadOnlyList<TPoint> points,
        IReadOnlyList<double> chords, TCurve curve, bool clampToUnitInterval = false)
        where TCurve : FloCurves.V0_8_0.Bezier.IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var q1 = curve.StartPoint;
        var (q2, q3) = curve.ControlPoints;
        var q4 = curve.EndPoint;
        var qn1 = (q2 - q1) * 3d;
        var qn2 = (q3 - q2) * 3d;
        var qn3 = (q4 - q3) * 3d;
        var qnn1 = (qn2 - qn1) * 2d;
        var qnn2 = (qn3 - qn2) * 2d;
        var result = new List<double>(points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            var t = chords[index];
            var qt = curve.PointAtPos(t);
            var qnt = CubicBezierCore.DeCasteljau3(t, qn1, qn2, qn3);
            var qnnt = CubicBezierCore.DeCasteljau2(t, qnn1, qnn2);
            var delta = qt - points[index];
            var numerator = delta.Dot(qnt);
            var denominator = qnt.Dot(qnt) + delta.Dot(qnnt);
            var nextT = denominator == 0d ? t : t - numerator / denominator;
            result.Add(clampToUnitInterval ? Math.Clamp(nextT, 0d, 1d) : nextT);
        }
        return result;
    }

    internal static List<(TPoint Start, TPoint Control1, TPoint Control2, TPoint End)> Fit<TPoint>(
        IReadOnlyList<TPoint> points, TPoint startTangent, TPoint endTangent, double maxError,
        bool useV081Refinement = false)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (points.Count < 2) throw new ArgumentException("At least two points are required.", nameof(points));
        if (points.Count == 2)
        {
            var direction = points[1] - points[0];
            return [(points[0], points[0] + direction * 0.33d, points[0] + direction * 0.66d, points[1])];
        }

        var chords = Chords(points);
        var curve = Generate(points, chords, startTangent, endTangent);
        chords = Reparameterize(points, chords, curve, clampToUnitInterval: useV081Refinement);
        curve = Generate(points, chords, startTangent, endTangent);
        var (error, split) = MaxError(points, chords, curve);
        if (useV081Refinement ? error > maxError : error > maxError && error < maxError * 4d)
        {
            var lastError = error;
            var iterationLimit = useV081Refinement ? 8 : 4;
            for (var iteration = 1; iteration < iterationLimit; iteration++)
            {
                chords = Reparameterize(points, chords, curve, clampToUnitInterval: useV081Refinement);
                curve = Generate(points, chords, startTangent, endTangent);
                (error, split) = MaxError(points, chords, curve);
                if (useV081Refinement && error / lastError > 0.95d) break;
                if (error <= maxError) break;
                lastError = error;
            }
        }
        if (error <= maxError) return [curve];

        var centerTangent = (((points[split - 1] - points[split])
            + (points[split] - points[split + 1])) * 0.5d).ToUnitVector();
        var left = Fit(points.Take(split + 1).ToArray(), startTangent, centerTangent,
            maxError, useV081Refinement);
        var right = Fit(points.Skip(split).ToArray(), centerTangent * -1d, endTangent,
            maxError, useV081Refinement);
        left.AddRange(right);
        return left;
    }

    internal static TPoint StartTangent<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
        => (points[1] - points[0]).ToUnitVector();

    internal static TPoint EndTangent<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
        => (points[^2] - points[^1]).ToUnitVector();

    private static List<double> Chords<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
    {
        var result = new List<double>(points.Count) { 0d };
        var total = 0d;
        for (var index = 1; index < points.Count; index++)
        {
            total += points[index - 1].DistanceTo(points[index]);
            result.Add(total);
        }
        for (var index = 0; index < result.Count; index++) result[index] /= total;
        return result;
    }

    private static (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Generate<TPoint>(
        IReadOnlyList<TPoint> points, IReadOnlyList<double> chords, TPoint startTangent, TPoint endTangent)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var c00 = 0d; var c01 = 0d; var c11 = 0d; var x0 = 0d; var x1 = 0d;
        var first = points[0]; var last = points[^1];
        for (var index = 0; index < points.Count; index++)
        {
            var t = chords[index]; var inverseT = 1d - t;
            var b1 = 3d * t * (inverseT * inverseT);
            var b2 = 3d * t * t * inverseT;
            var a0 = startTangent * b1; var a1 = endTangent * b2;
            c00 += a0.Dot(a0); c01 += a0.Dot(a1); c11 += a1.Dot(a1);
            var b0 = inverseT * inverseT * inverseT; var b3 = t * t * t;
            // Keep the four basis terms separate, matching both pinned Rust
            // baselines' evaluation order and its floating-point rounding.
            var tmp = points[index] - (first * b0 + first * b1 + last * b2 + last * b3);
            x0 += a0.Dot(tmp); x1 += a1.Dot(tmp);
        }
        var determinant = c00 * c11 - c01 * c01;
        var alphaStart = Math.Abs(determinant) < 1e-4d ? 0d : (x0 * c11 - x1 * c01) / determinant;
        var alphaEnd = Math.Abs(determinant) < 1e-4d ? 0d : (c00 * x1 - c01 * x0) / determinant;
        var length = first.DistanceTo(last);
        var epsilon = 1e-6d * length;
        if (alphaStart < epsilon || alphaEnd < epsilon)
        {
            var distance = length / 3d;
            return (first, first + startTangent * distance, last + endTangent * distance, last);
        }
        return (first, first + startTangent * alphaStart, last + endTangent * alphaEnd, last);
    }

    private static (double Error, int Split) MaxError<TPoint>(IReadOnlyList<TPoint> points, IReadOnlyList<double> chords,
        (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) curve) where TPoint : struct, ICoordinate<TPoint>
    {
        var maxSquared = 0d; var split = 0;
        for (var index = 0; index < points.Count; index++)
        {
            var actual = CubicBezierCore.Basis(chords[index], curve.Start, curve.Control1, curve.Control2, curve.End);
            var delta = points[index] - actual;
            var squared = delta.Dot(delta);
            if (squared > maxSquared) (maxSquared, split) = (squared, index);
        }
        return (Math.Sqrt(maxSquared), split);
    }

    private static List<double> Reparameterize<TPoint>(IReadOnlyList<TPoint> points, IReadOnlyList<double> chords,
        (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) curve, bool clampToUnitInterval = false) where TPoint : struct, ICoordinate<TPoint>
    {
        var firstDerivative = (curve.Control1 - curve.Start) * 3d;
        var secondDerivative = (curve.Control2 - curve.Control1) * 3d;
        var thirdDerivative = (curve.End - curve.Control2) * 3d;
        var secondFirst = (secondDerivative - firstDerivative) * 2d;
        var secondSecond = (thirdDerivative - secondDerivative) * 2d;
        var result = new List<double>(points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            var t = chords[index];
            var qt = CubicBezierCore.Basis(t, curve.Start, curve.Control1, curve.Control2, curve.End);
            var qdt = CubicBezierCore.DeCasteljau3(t, firstDerivative, secondDerivative, thirdDerivative);
            var qddt = CubicBezierCore.DeCasteljau2(t, secondFirst, secondSecond);
            var delta = qt - points[index];
            var numerator = delta.Dot(qdt);
            var denominator = qdt.Dot(qdt) + delta.Dot(qddt);
            var reparameterizedT = denominator == 0d ? t : t - numerator / denominator;
            if (clampToUnitInterval) reparameterizedT = Math.Clamp(reparameterizedT, 0d, 1d);
            result.Add(reparameterizedT);
        }
        return result;
    }
}
