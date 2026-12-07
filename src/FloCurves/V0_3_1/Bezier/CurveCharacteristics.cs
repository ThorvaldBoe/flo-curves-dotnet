using FloCurves.Geometry;
using FloCurves;
using FloCurves.V0_3_1.Line;

namespace FloCurves.V0_3_1.Bezier;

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

public readonly record struct CurveFeatures(CurveFeatureKind Kind, double FirstT = 0d, double SecondT = 0d)
{
    public bool Equals(CurveFeatures other)
    {
        if (Kind != other.Kind) return false;
        return Kind switch
        {
            CurveFeatureKind.SingleInflectionPoint => FirstT == other.FirstT,
            CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop
                => FirstT == other.FirstT && SecondT == other.SecondT,
            CurveFeatureKind.Point or CurveFeatureKind.Linear or CurveFeatureKind.Arch
                or CurveFeatureKind.Parabolic or CurveFeatureKind.Cusp => true,
            _ => false
        };
    }

    public override int GetHashCode() => Kind switch
    {
        CurveFeatureKind.SingleInflectionPoint => HashCode.Combine(Kind, FirstT),
        CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop => HashCode.Combine(Kind, FirstT, SecondT),
        _ => Kind.GetHashCode()
    };
}

internal static class CurveCharacteristics
{
    private const double SmallDivisor = 1e-7d;
    private const double SmallDistance = 0.001d;
    private const double MachineEpsilon = 2.2204460492503131e-16d;

    private enum Category { Point, Linear, Arch, SingleInflectionPoint, DoubleInflectionPoint, Parabolic, Cusp, Loop }

    public static CurveCategory Characterize<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Characterize<Curve<TPoint>, TPoint>(curve);

    public static CurveCategory Characterize<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => (CurveCategory)Characterize(curve.StartPoint, curve.ControlPoints.Control1,
            curve.ControlPoints.Control2, curve.EndPoint);

    public static CurveFeatures Features<TPoint>(Curve<TPoint> curve, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Features<Curve<TPoint>, TPoint>(curve, accuracy);

    public static CurveFeatures Features<TCurve, TPoint>(TCurve curve, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var p0 = curve.StartPoint;
        var p1 = curve.ControlPoints.Control1;
        var p2 = curve.ControlPoints.Control2;
        var p3 = curve.EndPoint;
        if (ToCanonical(p0, p1, p2, p3) is { } canonical)
            return FeaturesFromCanonical(canonical.X, canonical.Y, p0, p1, p2, p3, accuracy, curve);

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

        var collinearDistance = DistanceFromLine(p1, p2, p3);
        if (Math.Abs(collinearDistance) < SmallDistance)
            return new(CurveFeatureKind.Linear);

        // The 0.3.1 implementation classifies the reversed cubic recursively.
        // 0.8.0 instead maps the reversed controls to canonical form directly.
        return Features<ReversedCurve<TCurve, TPoint>, TPoint>(new ReversedCurve<TCurve, TPoint>(curve), accuracy) switch
        {
            { Kind: CurveFeatureKind.SingleInflectionPoint } feature => feature with { FirstT = 1d - feature.FirstT },
            { Kind: CurveFeatureKind.DoubleInflectionPoint } feature => feature with { FirstT = 1d - feature.FirstT, SecondT = 1d - feature.SecondT },
            { Kind: CurveFeatureKind.Loop } feature => feature with { FirstT = 1d - feature.FirstT, SecondT = 1d - feature.SecondT },
            var feature => feature
        };
    }

    private static Category Characterize<TPoint>(TPoint p0, TPoint p1, TPoint p2, TPoint p3) where TPoint : struct, IVectorCoordinate2D<TPoint>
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

        var collinearDistance = DistanceFromLine(p1, p2, p3);
        return Math.Abs(collinearDistance) < SmallDistance
            ? Category.Linear
            : Characterize(p3, p2, p1, p0);
    }

    private static CurveFeatures FeaturesFromCanonical<TCurve, TPoint>(double x, double y, TPoint p0, TPoint p1,
        TPoint p2, TPoint p3, double accuracy, TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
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
                var cubic = Curve<TPoint>.FromPoints(p0, (p1, p2), p3);
                if (FindSelfIntersectionPoint<Curve<TPoint>, TPoint>(cubic, accuracy) is { } loop)
                    return new(CurveFeatureKind.Loop, loop.FirstT, loop.SecondT);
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
        if (t1 < 0d || t1 > 1d)
        {
            if (t2 < 0d || t2 > 1d) return new(CurveFeatureKind.Arch);
            return new(CurveFeatureKind.SingleInflectionPoint, t2);
        }
        if (t2 < 0d || t2 > 1d) return new(CurveFeatureKind.SingleInflectionPoint, t1);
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
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var divisor = (p2.Y - p1.Y) * (p0.X - p1.X) - (p2.X - p1.X) * (p0.Y - p1.Y);
        // Match Rust's `abs(divisor) > SMALL_DIVISOR`: an unordered NaN comparison
        // must take the degenerate path as well.
        if (!(Math.Abs(divisor) > SmallDivisor)) return null;
        var a = -(p0.Y - p1.Y) / divisor;
        var b = -(p0.X - p1.X) / ((p2.X - p1.X) * (p0.Y - p1.Y) - (p2.Y - p1.Y) * (p0.X - p1.X));
        var c = -a * p0.X - b * p0.Y;
        var d = (p1.Y - p2.Y) / ((p0.X - p1.X) * (p2.Y - p1.Y) - (p2.X - p1.X) * (p0.Y - p1.Y));
        var e = (p1.X - p2.X) / ((p0.Y - p1.Y) * (p2.X - p1.X) - (p2.Y - p1.Y) * (p0.X - p1.X));
        var f = -d * p0.X - e * p0.Y;
        return (a * p3.X + b * p3.Y + c, d * p3.X + e * p3.Y + f);
    }

    private static double DistanceFromLine<TPoint>(TPoint from, TPoint through, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (a, b, c) = LineOperations.Coefficients(from, through);
        return a * point.X + b * point.Y + c;
    }

    private static bool Near<TPoint>(TPoint a, TPoint b, double distance)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var delta = a - b;
        return delta.Dot(delta) <= distance * distance;
    }

    public static (double FirstT, double SecondT)? FindSelfIntersectionPoint<TPoint>(Curve<TPoint> curve, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FindSelfIntersectionPoint<Curve<TPoint>, TPoint>(curve, accuracy);

    public static (double FirstT, double SecondT)? FindSelfIntersectionPoint<TCurve, TPoint>(TCurve curve, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Characterize<TCurve, TPoint>(curve) == CurveCategory.Loop
            ? FindIntersectionPointInLoop(new CurveSection<TCurve, TPoint>(curve, 0d, 1d), accuracy)
            : null;

    private static (double FirstT, double SecondT)? FindIntersectionPointInLoop<TCurve, TPoint>(
        CurveSection<TCurve, TPoint> section, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var left = section.Subsection(0d, 0.5d);
        var right = section.Subsection(0.5d, 1d);
        var leftKind = Characterize<CurveSection<TCurve, TPoint>, TPoint>(left);
        var rightKind = Characterize<CurveSection<TCurve, TPoint>, TPoint>(right);

        if (leftKind == CurveCategory.Loop && rightKind == CurveCategory.Loop)
            throw new NotSupportedException("The pinned Rust implementation does not support splitting a loop at its intersection point.");
        if (leftKind == CurveCategory.Loop) return FindIntersectionPointInLoop(left, accuracy);
        if (rightKind == CurveCategory.Loop) return FindIntersectionPointInLoop(right, accuracy);

        var intersections = BezierAlgorithms.CurveIntersectsCurveClip<CurveSection<TCurve, TPoint>, TPoint>(left, right, accuracy);

        if (intersections.Count == 0 && left.StartPoint.IsNearTo(right.EndPoint, accuracy))
            return (left.TForT(0d), right.TForT(1d));

        if (intersections.Count == 1)
        {
            var intersection = intersections[0];
            return NormalizeLoopParameters(left.TForT(intersection.FirstT), right.TForT(intersection.SecondT));
        }

        foreach (var intersection in intersections)
            if (intersection.FirstT < 1d && intersection.SecondT > 0d)
                return NormalizeLoopParameters(left.TForT(intersection.FirstT), right.TForT(intersection.SecondT));

        return null;
    }

    private static (double FirstT, double SecondT) NormalizeLoopParameters(double firstT, double secondT)
    {
        if (Math.Abs(firstT) < 1e-12d) firstT = 0d;
        if (Math.Abs(secondT - 1d) < 1e-12d) secondT = 1d;
        return (firstT, secondT);
    }

    private sealed class ReversedCurve<TCurve, TPoint>(TCurve curve)
        : IBezierCurve<ReversedCurve<TCurve, TPoint>, TPoint>
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        public TPoint StartPoint => curve.EndPoint;
        public TPoint EndPoint => curve.StartPoint;
        public (TPoint Control1, TPoint Control2) ControlPoints
            => (curve.ControlPoints.Control2, curve.ControlPoints.Control1);
        public TPoint PointAtPos(double t) => curve.PointAtPos(1d - t);
        public ReversedCurve<TCurve, TPoint> Clone() => new(curve);
    }
}
