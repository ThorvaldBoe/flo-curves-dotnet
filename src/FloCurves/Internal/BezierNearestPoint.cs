using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Line;

namespace FloCurves.Internal;

internal static class BezierNearestPoint
{
    internal readonly record struct Point(double X, double Y)
    {
        public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
        public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);
        public static Point operator *(Point a, double scale) => new(a.X * scale, a.Y * scale);
        public double Dot(Point other) => X * other.X + Y * other.Y;
    }

    internal static double Find<TPoint>(CurveData<TPoint> curve, TPoint query, Func<double, TPoint> pointAtPos)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var p = new Point(query.X, query.Y);
        var controls = new[]
        {
            new Point(curve.Start.X, curve.Start.Y), new Point(curve.Control1.X, curve.Control1.Y),
            new Point(curve.Control2.X, curve.Control2.Y), new Point(curve.End.X, curve.End.Y)
        };
        var offsets = controls.Select(control => control - p).ToArray();
        var derivatives = new Point[3];
        for (var i = 0; i < 3; i++) derivatives[i] = (controls[i + 1] - controls[i]) * 3d;
        var z = new[,] { { 1d, 0.6d, 0.3d, 0.1d }, { 0.4d, 0.6d, 0.6d, 0.4d }, { 0.1d, 0.3d, 0.6d, 1d } };
        var polynomial = Enumerable.Range(0, 6).Select(i => new Point(i / 5d, 0d)).ToArray();
        for (var k = 0; k <= 5; k++)
        {
            var lower = Math.Max(0, k - 2);
            var upper = Math.Min(k, 3);
            for (var i = lower; i <= upper; i++)
            {
                var j = k - i;
                polynomial[k] = polynomial[k] with { Y = polynomial[k].Y + derivatives[j].Dot(offsets[i]) * z[j, i] };
            }
        }

        var roots = FindRoots(polynomial);
        var bestT = 0d;
        var bestDistance = DistanceSquared(pointAtPos(0d), query);
        foreach (var t in roots.Where(t => t > 0d && t < 1d).Append(1d))
        {
            var distance = DistanceSquared(pointAtPos(t), query);
            if (distance <= bestDistance) (bestT, bestDistance) = (t, distance);
        }
        return bestT;
    }

    private static List<double> FindRoots(Point[] initial)
    {
        var pending = new Stack<Point[]>();
        var roots = new List<double>();
        pending.Push(initial);
        while (pending.TryPop(out var points))
        {
            var crossings = 0;
            for (var i = 0; i < points.Length - 1; i++)
                if ((points[i].Y < 0d && points[i + 1].Y >= 0d) || (points[i].Y >= 0d && points[i + 1].Y < 0d)) crossings++;
            if (crossings == 0) continue;
            if (crossings == 1 && FlatEnough(points))
            {
                var baseline = LineOperations.Coefficients(
                    new FloCurves.Coord2(points[0].X, points[0].Y),
                    new FloCurves.Coord2(points[^1].X, points[^1].Y));
                var xIntercept = -baseline.C / baseline.A;
                var guess = (xIntercept - points[0].X) / (points[^1].X - points[0].X);
                var ys = points.Select(point => point.Y).ToArray();
                var derivative = DerivativeValues(ys);
                for (var i = 0; i < 30; i++)
                {
                    var y = Evaluate(ys, guess);
                    var dy = Evaluate(derivative, guess);
                    if (Math.Abs(y) <= 1e-10d || dy == 0d) break;
                    guess -= y / dy;
                }
                roots.Add(Evaluate(points, guess).X);
                continue;
            }
            if (crossings == 1 && BezierArbitraryDegree.TryGetOneSidedZeroEndpointRoot(
                points, static point => point.X, static point => point.Y, out var endpointRoot))
            {
                roots.Add(endpointRoot);
                continue;
            }
            var split = Subdivide(points, 0.5d);
            pending.Push(split.Right);
            pending.Push(split.Left);
        }
        return roots;
    }

    internal static bool FlatEnough(Point[] points)
    {
        var direction = RustFloatMath.Signum(points[1].Y - points[0].Y);
        for (var i = 1; i < points.Length - 1; i++)
            if (RustFloatMath.Signum(points[i + 1].Y - points[i].Y) != direction) return false;
        var baseline = LineOperations.Coefficients(
            new FloCurves.Coord2(points[0].X, points[0].Y),
            new FloCurves.Coord2(points[^1].X, points[^1].Y));
        var maxDistance = 0d;
        foreach (var point in points)
        {
            var distance = baseline.DistanceTo(new FloCurves.Coord2(point.X, point.Y));
            maxDistance = RustFloatMath.Max(maxDistance, distance);
        }
        return maxDistance <= 0.1d;
    }

    private static double[] DerivativeValues(double[] points)
    {
        var derivative = new double[Math.Max(1, points.Length - 1)];
        if (points.Length <= 1) return derivative;
        for (var i = 0; i < derivative.Length; i++) derivative[i] = (points[i + 1] - points[i]) * derivative.Length;
        return derivative;
    }

    private static Point Evaluate(Point[] points, double t)
    {
        var work = points.ToArray();
        for (var count = work.Length - 1; count > 0; count--)
            for (var i = 0; i < count; i++) work[i] = work[i] * (1d - t) + work[i + 1] * t;
        return work[0];
    }

    private static double Evaluate(double[] points, double t)
    {
        var work = points.ToArray();
        for (var count = work.Length - 1; count > 0; count--)
            for (var i = 0; i < count; i++) work[i] = work[i] * (1d - t) + work[i + 1] * t;
        return work[0];
    }

    private static (Point[] Left, Point[] Right) Subdivide(Point[] points, double t)
    {
        var work = points.ToArray();
        var left = new Point[points.Length];
        var right = new Point[points.Length];
        left[0] = work[0];
        right[^1] = work[^1];
        for (var level = 1; level < points.Length; level++)
        {
            for (var i = 0; i < points.Length - level; i++) work[i] = work[i] * (1d - t) + work[i + 1] * t;
            left[level] = work[0];
            right[points.Length - 1 - level] = work[points.Length - 1 - level];
        }
        return (left, right);
    }

    private static double DistanceSquared<TPoint>(TPoint a, TPoint b)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var delta = a - b;
        return delta.Dot(delta);
    }
}

internal readonly record struct CurveData<TPoint>(TPoint Start, TPoint Control1, TPoint Control2, TPoint End);
