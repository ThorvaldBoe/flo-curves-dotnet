using FloCurves.Geometry;
using FloCurves;

namespace FloCurves.V0_8_0.Bezier;

public enum CurveCategory
{
    Point,
    Linear,
    Arch,
    SingleInflectionPoint,
    DoubleInflectionPoint,
    Parabolic,
    Cusp,
    Loop
}

public enum CurveFeatureKind
{
    Point,
    Linear,
    Arch,
    SingleInflectionPoint,
    DoubleInflectionPoint,
    Parabolic,
    Cusp,
    Loop
}

public readonly record struct CurveFeatures(CurveFeatureKind Kind, double FirstT = 0d, double SecondT = 0d);

internal static class CurveCharacteristics
{
    private const double SmallDivisor = 1e-7d;
    private const double SmallDistance = 0.001d;
    private const double MachineEpsilon = 2.2204460492503131e-16d;

    private enum Category { Point, Linear, Arch, SingleInflectionPoint, DoubleInflectionPoint, Parabolic, Cusp, Loop }

    public static CurveCategory Characterize<TPoint>(Curve<TPoint> curve) where TPoint : ICoordinate2D<TPoint>
        => (CurveCategory)Characterize(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);

    public static CurveFeatures Features<TPoint>(Curve<TPoint> curve, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        var p0 = curve.StartPoint;
        var p1 = curve.ControlPoints.Control1;
        var p2 = curve.ControlPoints.Control2;
        var p3 = curve.EndPoint;
        if (ToCanonical(p0, p1, p2, p3) is { } canonical)
            return FeaturesFromCanonical(canonical.X, canonical.Y, p0, p1, p2, p3, accuracy);

        if (Near(p1, p2, SmallDistance))
        {
            if (Near(p1, p0, SmallDistance))
                return Near(p2, p3, SmallDistance) ? new(CurveFeatureKind.Point) : new(CurveFeatureKind.Linear);
            if (Near(p2, p3, SmallDistance)) return new(CurveFeatureKind.Linear);

            var lineDistance = DistanceFromLine(p0, p2, p3);
            return Math.Abs(lineDistance) < SmallDistance
                ? new(CurveFeatureKind.Linear)
                : new(CurveFeatureKind.DoubleInflectionPoint, 0d, 1d);
        }

        if (ToCanonical(p3, p2, p1, p0) is not { } reverseCanonical)
            return new(CurveFeatureKind.Linear);

        return FeaturesFromCanonical(reverseCanonical.X, reverseCanonical.Y, p0, p1, p2, p3, accuracy) switch
        {
            { Kind: CurveFeatureKind.SingleInflectionPoint } feature => feature with { FirstT = 1d - feature.FirstT },
            { Kind: CurveFeatureKind.DoubleInflectionPoint } feature => feature with { FirstT = 1d - feature.FirstT, SecondT = 1d - feature.SecondT },
            { Kind: CurveFeatureKind.Loop } feature => feature with { FirstT = 1d - feature.FirstT, SecondT = 1d - feature.SecondT },
            var feature => feature
        };
    }

    private static Category Characterize<TPoint>(TPoint p0, TPoint p1, TPoint p2, TPoint p3) where TPoint : ICoordinate2D<TPoint>
    {
        if (ToCanonical(p0, p1, p2, p3) is { } canonical)
            return CharacterizeCanonical(canonical.X, canonical.Y);

        if (Near(p1, p2, SmallDistance))
        {
            if (Near(p1, p0, SmallDistance))
            {
                if (Near(p2, p3, SmallDistance)) return Category.Point;
                return Category.Linear;
            }
            if (Near(p2, p3, SmallDistance)) return Category.Linear;
            return Math.Abs(DistanceFromLine(p0, p2, p3)) < SmallDistance ? Category.Linear : Category.DoubleInflectionPoint;
        }

        return ToCanonical(p3, p2, p1, p0) is { } reverse
            ? CharacterizeCanonical(reverse.X, reverse.Y)
            : Category.Linear;
    }

    private static CurveFeatures FeaturesFromCanonical<TPoint>(double x, double y, TPoint p0, TPoint p1, TPoint p2, TPoint p3, double accuracy)
        where TPoint : ICoordinate2D<TPoint>
    {
        switch (CharacterizeCanonical(x, y))
        {
            case Category.Arch: return new(CurveFeatureKind.Arch);
            case Category.Linear: return new(CurveFeatureKind.Linear);
            case Category.Cusp: return new(CurveFeatureKind.Cusp);
            case Category.Parabolic: return new(CurveFeatureKind.Parabolic);
            case Category.Point: return new(CurveFeatureKind.Point);
            case Category.SingleInflectionPoint:
            case Category.DoubleInflectionPoint:
                return FindInflections(x, y);
            case Category.Loop:
                if (FindSelfIntersectionParameters(p0, p1, p2, p3, accuracy) is { } loop)
                    return new(CurveFeatureKind.Loop, loop.First, loop.Second);
                return new(CurveFeatureKind.Arch);
            default:
                return new(CurveFeatureKind.Arch);
        }
    }

    private static CurveFeatures FindInflections(double x, double y)
    {
        var a = -3d + x + y;
        var b = 3d - x;
        if (Math.Abs(a) <= MachineEpsilon) return new(CurveFeatureKind.Arch);

        var lhs = -b / (2d * a);
        var rhs = Math.Sqrt(4d * a + b * b) / (2d * a);
        var t1 = lhs - rhs;
        var t2 = lhs + rhs;
        var t1Valid = t1 >= 0d && t1 <= 1d;
        var t2Valid = t2 >= 0d && t2 <= 1d;
        if (!t1Valid && !t2Valid) return new(CurveFeatureKind.Arch);
        if (!t1Valid) return new(CurveFeatureKind.SingleInflectionPoint, t2);
        if (!t2Valid) return new(CurveFeatureKind.SingleInflectionPoint, t1);
        return new(CurveFeatureKind.DoubleInflectionPoint, t1, t2);
    }

    private static Category CharacterizeCanonical(double x, double y)
    {
        var delta = x * x - 2d * x + 4d * y - 3d;
        if (Math.Abs(delta) <= MachineEpsilon) return x <= 1d ? Category.Cusp : Category.Arch;
        if (delta <= 0d)
        {
            if (x > 1d) return y > 1d ? Category.SingleInflectionPoint : Category.Arch;
            if (x * x - 3d * x + 3d * y >= 0d)
                return x * x + y * y + x * y - 3d * x >= 0d ? Category.Loop : Category.Arch;
            return Category.Arch;
        }

        if (y >= 1d) return Category.SingleInflectionPoint;
        if (x <= 0d) return Category.DoubleInflectionPoint;
        return Math.Abs(x - 3d) <= MachineEpsilon && Math.Abs(y) <= MachineEpsilon
            ? Category.Parabolic
            : Category.Arch;
    }

    private static (double X, double Y)? ToCanonical<TPoint>(TPoint p0, TPoint p1, TPoint p2, TPoint p3)
        where TPoint : ICoordinate2D<TPoint>
    {
        var divisor = (p2.Y - p1.Y) * (p0.X - p1.X) - (p2.X - p1.X) * (p0.Y - p1.Y);
        if (Math.Abs(divisor) <= SmallDivisor) return null;
        var a = -(p0.Y - p1.Y) / divisor;
        var b = -(p0.X - p1.X) / ((p2.X - p1.X) * (p0.Y - p1.Y) - (p2.Y - p1.Y) * (p0.X - p1.X));
        var c = -a * p0.X - b * p0.Y;
        var d = (p1.Y - p2.Y) / ((p0.X - p1.X) * (p2.Y - p1.Y) - (p2.X - p1.X) * (p0.Y - p1.Y));
        var e = (p1.X - p2.X) / ((p0.Y - p1.Y) * (p2.X - p1.X) - (p2.Y - p1.Y) * (p0.X - p1.X));
        var f = -d * p0.X - e * p0.Y;
        return (a * p3.X + b * p3.Y + c, d * p3.X + e * p3.Y + f);
    }

    private static double DistanceFromLine<TPoint>(TPoint from, TPoint through, TPoint point)
        where TPoint : ICoordinate2D<TPoint>
    {
        var dx = through.X - from.X;
        var dy = through.Y - from.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        return length == 0d ? 0d : (dx * (from.Y - point.Y) - (from.X - point.X) * dy) / length;
    }

    private static bool Near<TPoint>(TPoint a, TPoint b, double distance)
        where TPoint : ICoordinate<TPoint>
    {
        var delta = a - b;
        return delta.Dot(delta) <= distance * distance;
    }

    private static (double First, double Second)? FindSelfIntersectionParameters<TPoint>(TPoint p0, TPoint p1, TPoint p2, TPoint p3, double accuracy)
        where TPoint : ICoordinate2D<TPoint>
    {
        var ax = -p0.X + 3d * p1.X - 3d * p2.X + p3.X;
        var ay = -p0.Y + 3d * p1.Y - 3d * p2.Y + p3.Y;
        var bx = 3d * p0.X - 6d * p1.X + 3d * p2.X;
        var by = 3d * p0.Y - 6d * p1.Y + 3d * p2.Y;
        var cx = -3d * p0.X + 3d * p1.X;
        var cy = -3d * p0.Y + 3d * p1.Y;
        var determinant = ax * by - ay * bx;
        if (Math.Abs(determinant) <= 1e-14d) return null;
        var q = (-cx * by + bx * cy) / determinant;
        var sum = (-ax * cy + ay * cx) / determinant;
        var discriminant = 4d * q - 3d * sum * sum;
        if (discriminant < 0d) return null;
        var root = Math.Sqrt(discriminant);
        var first = (sum - root) / 2d;
        var second = (sum + root) / 2d;
        if (first < 0d || second > 1d || second - first <= 1e-12d) return null;

        var firstPoint = Evaluate(p0, p1, p2, p3, first);
        var secondPoint = Evaluate(p0, p1, p2, p3, second);
        return firstPoint.DistanceTo(secondPoint) <= Math.Max(0d, accuracy) ? (first, second) : null;
    }

    private static TPoint Evaluate<TPoint>(TPoint p0, TPoint p1, TPoint p2, TPoint p3, double t)
        where TPoint : ICoordinate<TPoint>
    {
        var oneMinusT = 1d - t;
        return p0 * (oneMinusT * oneMinusT * oneMinusT)
            + p1 * (3d * oneMinusT * oneMinusT * t)
            + p2 * (3d * oneMinusT * t * t)
            + p3 * (t * t * t);
    }
}
