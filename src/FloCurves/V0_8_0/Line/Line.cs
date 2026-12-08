using FloCurves;
using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_8_0.Line;

/// <summary>A directed line segment between two points.</summary>
public sealed class Line<TPoint> : ILine<Line<TPoint>, TPoint> where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    public TPoint StartPoint { get; }
    public TPoint EndPoint { get; }
    public (TPoint Start, TPoint End) Points => (StartPoint, EndPoint);

    public Line(TPoint startPoint, TPoint endPoint) => (StartPoint, EndPoint) = (startPoint, endPoint);
    public static Line<TPoint> FromPoints(TPoint startPoint, TPoint endPoint) => new(startPoint, endPoint);
    public TPoint PointAtPos(double t) => StartPoint + (EndPoint - StartPoint) * t;

    /// <summary>Returns the parameter obtained from the first coordinate component that varies for both deltas.</summary>
    public double PosForPoint(TPoint point)
    {
        var direction = EndPoint - StartPoint;
        var offset = point - StartPoint;
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            var lineComponent = direction.GetComponent(index);
            var pointComponent = offset.GetComponent(index);
            if (Math.Abs(lineComponent) > 0.000001d && Math.Abs(pointComponent) > 0.000001d)
                return pointComponent / lineComponent;
        }
        return 0d;
    }

    public LineCoefficients Coefficients() => LineOperations.Coefficients(StartPoint, EndPoint);
    public LineCoefficients UnnormalizedCoefficients() => LineOperations.UnnormalizedCoefficients(StartPoint, EndPoint);
    public double DistanceTo(TPoint point) => Coefficients().DistanceTo(point);
    public TPoint NearestPoint(TPoint point) => Coefficients().NearestPoint(point);
    public double NearestPos(TPoint point) => PosForPoint(NearestPoint(point));
    public sbyte WhichSide(TPoint point)
    {
        var value = (point.X - StartPoint.X) * (EndPoint.Y - StartPoint.Y)
            - (point.Y - StartPoint.Y) * (EndPoint.X - StartPoint.X);
        var sign = RustFloatMath.Signum(value);
        return (sbyte)(sign < 0d ? -1 : sign > 0d ? 1 : 0);
    }
    public double Angle()
    {
        var direction = EndPoint - StartPoint;
        var angle = Math.Atan2(direction.Y, direction.X);
        return angle < 0d ? angle + 2d * Math.PI : angle;
    }
    public double AngleTo(Line<TPoint> other)
    {
        var delta = Angle() - other.Angle();
        if (delta < 0d) delta += 2d * Math.PI;
        return delta;
    }
    public Curve<TPoint> ToBezierCurve() => LineOperations.ToBezierCurve<TPoint>(StartPoint, EndPoint);
    public TCurve ToBezierCurve<TCurve>() where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => LineOperations.ToBezierCurve<TCurve, Line<TPoint>, TPoint>(this);
}

/// <summary>Coefficients for ax + by + c = 0.</summary>
public record struct LineCoefficients(double A, double B, double C)
{
    public double Item1 { get => A; set => A = value; }
    public double Item2 { get => B; set => B = value; }
    public double Item3 { get => C; set => C = value; }

    public (double A, double B, double C) ToTuple() => (A, B, C);

    public static implicit operator (double A, double B, double C)(LineCoefficients value)
        => (value.A, value.B, value.C);

    public bool Equals(LineCoefficients other) => A == other.A && B == other.B && C == other.C;

    public override int GetHashCode() => HashCode.Combine(A, B, C);

    public bool IsPoint => A == 0d && B == 0d && C == 0d;
    public double DistanceTo<TPoint>(TPoint point) where TPoint : struct, ICoordinate2D<TPoint>
        => A * point.X + B * point.Y + C;
    public LineCoefficients ToPerpendicularLine<TPoint>(TPoint point) where TPoint : struct, ICoordinate2D<TPoint>
    {
        var a = B; var b = A;
        return new(a, b, -a * point.X - b * point.Y);
    }
    public TPoint NearestPoint<TPoint>(TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var c2 = -B * point.X + A * point.Y;
        var denominator = A * A + B * B;
        var x = (-A * C - B * c2) / denominator;
        var y = (A * c2 - B * C) / denominator;
        return TPoint.FromComponents([x, y]);
    }
    public double XForY(double y) => (-B * y - C) / A;
    public double YForX(double x) => (-A * x - C) / B;
}

/// <summary>Operations on two-dimensional line segments and rays.</summary>
public static partial class LineOperations
{
    public static LineCoefficients Coefficients<TPoint>(TPoint start, TPoint end) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Normalize(UnnormalizedCoefficients(start, end));
    public static LineCoefficients UnnormalizedCoefficients<TPoint>(TPoint start, TPoint end) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var offset = end - start;
        var dx = offset.X; var dy = offset.Y;
        if (dx == 0d && dy == 0d) return new(0d, 0d, 0d);
        double a, b, c;
        if (Math.Abs(dx) > Math.Abs(dy))
        {
            a = dy / dx; b = -1d; c = -(a * start.X + b * start.Y);
            if (dx > 0d) (a, b, c) = (-a, -b, -c);
        }
        else
        {
            a = -1d; b = dx / dy; c = -(a * start.X + b * start.Y);
            if (dy > 0d) (a, b, c) = (-a, -b, -c);
        }
        return new(a, b, c);
    }

    public static bool TryLineIntersection<TPoint>(TPoint a0, TPoint a1, TPoint b0, TPoint b1, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (x1, y1) = (a0.X, a0.Y); var (x2, y2) = (a1.X, a1.Y);
        var (x3, y3) = (b0.X, b0.Y); var (x4, y4) = (b1.X, b1.Y);
        var divisor = (y4 - y3) * (x2 - x1) - (x4 - x3) * (y2 - y1);
        var ua = ((x4 - x3) * (y1 - y3) - (y4 - y3) * (x1 - x3)) / divisor;
        var ub = ((x2 - x1) * (y1 - y3) - (y2 - y1) * (x1 - x3)) / divisor;
        if (!(ua >= 0d && ua <= 1d && ub >= 0d && ub <= 1d)) { intersection = default!; return false; }
        intersection = TPoint.FromComponents([x1 + ua * (x2 - x1), y1 + ua * (y2 - y1)]);
        return true;
    }

    public static bool TryLineIntersection<TLine, TPoint>(TLine line1, TLine line2, out TPoint intersection)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (a0, a1) = line1.Points;
        var (b0, b1) = line2.Points;
        return TryLineIntersection(a0, a1, b0, b1, out intersection);
    }

    public static bool TryLineRayIntersection<TPoint>(TPoint lineStart, TPoint lineEnd, TPoint rayStart, TPoint rayThrough, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (x1, y1) = (lineStart.X, lineStart.Y); var (x2, y2) = (lineEnd.X, lineEnd.Y);
        var (x3, y3) = (rayStart.X, rayStart.Y); var (x4, y4) = (rayThrough.X, rayThrough.Y);
        var divisor = (y4 - y3) * (x2 - x1) - (x4 - x3) * (y2 - y1);
        var ua = ((x4 - x3) * (y1 - y3) - (y4 - y3) * (x1 - x3)) / divisor;
        if (!(ua >= 0d && ua <= 1d)) { intersection = default!; return false; }
        intersection = TPoint.FromComponents([x1 + ua * (x2 - x1), y1 + ua * (y2 - y1)]);
        return true;
    }

    public static bool TryLineRayIntersection<TLine, TPoint>(TLine line, TLine ray, out TPoint intersection)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (lineStart, lineEnd) = line.Points;
        var (rayStart, rayThrough) = ray.Points;
        return TryLineRayIntersection(lineStart, lineEnd, rayStart, rayThrough, out intersection);
    }

    public static bool TryRayIntersection<TPoint>(TPoint originA, TPoint throughA, TPoint originB, TPoint throughB, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (x1, y1) = (originA.X, originA.Y); var (x2, y2) = (throughA.X, throughA.Y);
        var (x3, y3) = (originB.X, originB.Y); var (x4, y4) = (throughB.X, throughB.Y);
        var denominator = (y4 - y3) * (x2 - x1) - (x4 - x3) * (y2 - y1);
        if (!(Math.Abs(denominator) > 2e-12d)) { intersection = default!; return false; }
        var ua = ((x4 - x3) * (y1 - y3) - (y4 - y3) * (x1 - x3)) / denominator;
        intersection = TPoint.FromComponents([x1 + ua * (x2 - x1), y1 + ua * (y2 - y1)]);
        return true;
    }

    public static bool TryRayIntersection<TLine, TPoint>(TLine rayA, TLine rayB, out TPoint intersection)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (originA, throughA) = rayA.Points;
        var (originB, throughB) = rayB.Points;
        return TryRayIntersection(originA, throughA, originB, throughB, out intersection);
    }

    public static bool TryClipToBounds<TPoint>(TPoint start, TPoint end, TPoint min, TPoint max, out (TPoint Start, TPoint End) clipped)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var boundsMinX = RustFloatMath.Min(min.X, max.X); var boundsMaxX = RustFloatMath.Max(min.X, max.X);
        var boundsMinY = RustFloatMath.Min(min.Y, max.Y); var boundsMaxY = RustFloatMath.Max(min.Y, max.Y);
        min = TPoint.FromComponents([boundsMinX, boundsMinY]);
        max = TPoint.FromComponents([boundsMaxX, boundsMaxY]);
        var (x1, y1) = (start.X, start.Y); var (x2, y2) = (end.X, end.Y);
        var (dx, dy) = (x2 - x1, y2 - y1);
        var deltas = new[] { -dx, dx, -dy, dy };
        var edges = new[] { x1 - min.X, max.X - x1, y1 - min.Y, max.Y - y1 };
        var t1 = 0d; var t2 = 1d;
        for (var i = 0; i < deltas.Length; i++)
        {
            var delta = deltas[i]; var edge = edges[i];
            if (delta == 0d)
            {
                if (edge < 0d) { clipped = default; return false; }
            }
            else
            {
                var t = edge / delta;
                if (delta < 0d && t1 < t) t1 = t;
                else if (delta > 0d && t2 > t) t2 = t;
            }
        }
        if (t1 > t2 || t1 > 1d || t2 < 0d) { clipped = default; return false; }
        clipped = (TPoint.FromComponents([x1 + t1 * dx, y1 + t1 * dy]),
            TPoint.FromComponents([x1 + t2 * dx, y1 + t2 * dy]));
        return true;
    }

    public static bool TryClipToBounds<TLine, TPoint>(TLine line, TPoint min, TPoint max, out TLine clipped)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        if (!TryClipToBounds(start, end, min, max, out var points))
        {
            clipped = default!;
            return false;
        }

        clipped = TLine.FromPoints(points.Start, points.End);
        return true;
    }

    public static Curve<TPoint> ToBezierCurve<TPoint>(TPoint start, TPoint end) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Curve<TPoint>.FromPoints(start, (start + (end - start) * 0.3333d, start + (end - start) * 0.6666d), end);

    public static bool TryLineIntersection<TPoint>((TPoint Start, TPoint End) line1,
        (TPoint Start, TPoint End) line2, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TryLineIntersection(line1.Start, line1.End, line2.Start, line2.End, out intersection);

    public static bool TryLineRayIntersection<TPoint>((TPoint Start, TPoint End) line,
        (TPoint Start, TPoint End) ray, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TryLineRayIntersection(line.Start, line.End, ray.Start, ray.End, out intersection);

    public static bool TryRayIntersection<TPoint>((TPoint Start, TPoint End) rayA,
        (TPoint Start, TPoint End) rayB, out TPoint intersection)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TryRayIntersection(rayA.Start, rayA.End, rayB.Start, rayB.End, out intersection);

    public static bool TryClipToBounds<TPoint>((TPoint Start, TPoint End) line, TPoint min, TPoint max,
        out (TPoint Start, TPoint End) clipped)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TryClipToBounds(line.Start, line.End, min, max, out clipped);
    private static double Cross<TPoint>(TPoint a, TPoint b) where TPoint : struct, IVectorCoordinate2D<TPoint> => a.X * b.Y - a.Y * b.X;
    private static LineCoefficients Normalize(LineCoefficients coefficients)
    {
        var factor = Math.Sqrt(coefficients.A * coefficients.A + coefficients.B * coefficients.B);
        return new(coefficients.A / factor, coefficients.B / factor, coefficients.C / factor);
    }
}
