using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Line;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Arbitrary-degree Bézier operations exposed by flo_curves 0.8.0.</summary>
internal static class BezierArbitraryDegree
{
    internal static TPoint DeCasteljau<TPoint>(double t, IReadOnlyList<TPoint> points)
        where TPoint : struct, ICoordinate<TPoint>
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0) throw new ArgumentException("At least one control point is required.", nameof(points));
        var work = points.ToArray();
        for (var count = work.Length - 1; count > 0; count--)
            for (var index = 0; index < count; index++)
                work[index] = work[index] * (1d - t) + work[index + 1] * t;
        return work[0];
    }

    internal static (TPoint[] Left, TPoint[] Right) Subdivide<TPoint>(double t, IReadOnlyList<TPoint> points)
        where TPoint : struct, ICoordinate<TPoint>
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0) throw new ArgumentException("At least one control point is required.", nameof(points));
        var work = points.ToArray();
        var left = new TPoint[work.Length];
        var right = new TPoint[work.Length];
        left[0] = work[0];
        right[^1] = work[^1];
        for (var level = 1; level < work.Length; level++)
        {
            for (var index = 0; index < work.Length - level; index++)
                work[index] = work[index] * (1d - t) + work[index + 1] * t;
            left[level] = work[0];
            right[work.Length - 1 - level] = work[work.Length - 1 - level];
        }
        return (left, right);
    }

    internal static TPoint[] PolynomialToBezier<TPoint>(IReadOnlyList<double> coefficients)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(coefficients);
        var controlY = coefficients.ToArray();
        var count = controlY.Length;
        for (var j = 1; j < count; j++)
        {
            var c = 1d / (count - j);
            var d = 1d;
            var e = c;
            for (var index = count - 1; index >= j; index--)
            {
                controlY[index] = d * controlY[index] + e * controlY[index - 1];
                d -= c;
                e += c;
            }
        }

        var points = new TPoint[count];
        Span<double> components = stackalloc double[2];
        for (var index = 0; index < count; index++)
        {
            components[0] = (double)index / (count - 1);
            components[1] = controlY[index];
            points[index] = TPoint.FromComponents(components);
        }
        return points;
    }

    internal static double FindXInterceptNewtonRaphson(IReadOnlyList<double> values, double estimatedT)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count < 2) throw new ArgumentException("At least two Bézier values are required.", nameof(values));
        var derivative = Derivative(values);
        for (var iteration = 0; iteration < 30; iteration++)
        {
            var numerator = DeCasteljau(estimatedT, values);
            var denominator = DeCasteljau(estimatedT, derivative);
            if (Math.Abs(numerator) <= 1e-10d || denominator == 0d) return estimatedT;
            estimatedT -= numerator / denominator;
        }
        return estimatedT;
    }

    internal static IReadOnlyList<double> FindRoots<TPoint>(IReadOnlyList<TPoint> controlPoints)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(controlPoints);
        if (controlPoints.Count == 0) return Array.Empty<double>();
        var pending = new Stack<TPoint[]>();
        var roots = new List<double>();
        pending.Push(controlPoints.ToArray());
        while (pending.TryPop(out var section))
        {
            var crossings = CountXAxisCrossings(section);
            if (crossings == 0) continue;
            if (crossings == 1 && IsFlatEnough(section))
            {
                var t = FindXIntercept(section);
                roots.Add(DeCasteljau(t, section.Select(point => point.X).ToArray()));
                continue;
            }

            var endpointRoot = 0d;
            var hasOneSidedZeroEndpoint = crossings == 1 && TryGetOneSidedZeroEndpointRoot(
                section, static point => point.X, static point => point.Y, out endpointRoot);

            var (left, right) = Subdivide(0.5d, section);
            if (hasOneSidedZeroEndpoint &&
                (HasSameControlCoordinates(section, left) || HasSameControlCoordinates(section, right)))
            {
                // Return an exact one-sided crossing only after subdivision stops changing
                // the control polygon. Earlier return changes finite source results.
                roots.Add(endpointRoot);
                continue;
            }

            pending.Push(right);
            pending.Push(left);
        }
        return roots;
    }

    internal static bool TryGetOneSidedZeroEndpointRoot<TPoint>(
        IReadOnlyList<TPoint> points, Func<TPoint, double> xForPoint, Func<TPoint, double> yForPoint, out double rootX)
    {
        rootX = 0d;
        if (points.Count == 0) return false;

        if (yForPoint(points[0]) == 0d && AllRemainingControlsNonpositive(points, yForPoint, 1, points.Count))
        {
            rootX = xForPoint(points[0]);
            return true;
        }

        var last = points.Count - 1;
        if (yForPoint(points[last]) == 0d && AllRemainingControlsNonpositive(points, yForPoint, 0, last))
        {
            rootX = xForPoint(points[last]);
            return true;
        }

        return false;
    }

    private static bool AllRemainingControlsNonpositive<TPoint>(
        IReadOnlyList<TPoint> points, Func<TPoint, double> yForPoint, int start, int end)
    {
        var hasNegativeControl = false;
        for (var index = start; index < end; index++)
        {
            var y = yForPoint(points[index]);
            if (y > 0d) return false;
            hasNegativeControl |= y < 0d;
        }

        return hasNegativeControl;
    }
    private static bool HasSameControlCoordinates<TPoint>(IReadOnlyList<TPoint> first, IReadOnlyList<TPoint> second)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (first.Count != second.Count) return false;
        for (var index = 0; index < first.Count; index++)
            if (first[index].X != second[index].X || first[index].Y != second[index].Y)
                return false;
        return true;
    }
    private static int CountXAxisCrossings<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var crossings = 0;
        for (var index = 0; index < points.Count - 1; index++)
        {
            var y1 = points[index].Y;
            var y2 = points[index + 1].Y;
            if ((y1 < 0d && y2 >= 0d) || (y1 >= 0d && y2 < 0d)) crossings++;
        }
        return crossings;
    }

    private static bool IsFlatEnough<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var direction = RustFloatMath.Signum(points[1].Y - points[0].Y);
        for (var index = 1; index < points.Count - 1; index++)
            if (RustFloatMath.Signum(points[index + 1].Y - points[index].Y) != direction) return false;

        var baseline = LineOperations.Coefficients(points[0], points[^1]);
        var maxDistance = 0d;
        foreach (var point in points)
            maxDistance = RustFloatMath.Max(maxDistance, baseline.DistanceTo(point));
        return maxDistance <= 0.1d;
    }

    private static double FindXIntercept<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var baseline = LineOperations.Coefficients(points[0], points[^1]);
        var xIntercept = -baseline.C / baseline.A;
        var estimate = (xIntercept - points[0].X) / (points[^1].X - points[0].X);
        return FindXInterceptNewtonRaphson(points.Select(point => point.Y).ToArray(), estimate);
    }

    private static double[] Derivative(IReadOnlyList<double> points)
    {
        var derivative = new double[points.Count - 1];
        for (var index = 0; index < derivative.Length; index++)
            derivative[index] = (points[index + 1] - points[index]) * derivative.Length;
        return derivative;
    }

    private static double DeCasteljau(double t, IReadOnlyList<double> values)
    {
        var work = values.ToArray();
        for (var count = work.Length - 1; count > 0; count--)
            for (var index = 0; index < count; index++)
                work[index] = work[index] * (1d - t) + work[index + 1] * t;
        return work[0];
    }
}
