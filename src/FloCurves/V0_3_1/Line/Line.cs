using FloCurves;
using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Line;

/// <summary>A directed line segment between two points.</summary>
public sealed class Line<TPoint> where TPoint : ICoordinate2D<TPoint>
{
    public TPoint StartPoint { get; }
    public TPoint EndPoint { get; }
    public (TPoint Start, TPoint End) Points => (StartPoint, EndPoint);

    public Line(TPoint startPoint, TPoint endPoint) => (StartPoint, EndPoint) = (startPoint, endPoint);
    public static Line<TPoint> FromPoints(TPoint startPoint, TPoint endPoint) => new(startPoint, endPoint);
    public TPoint PointAtPos(double t) => StartPoint + (EndPoint - StartPoint) * t;

    /// <summary>Returns the unbounded segment parameter of the orthogonal projection of a point.</summary>
    public double PosForPoint(TPoint point)
    {
        var direction = EndPoint - StartPoint;
        var offset = point - StartPoint;
        if (Math.Abs(direction.X) > 0.000001d && Math.Abs(offset.X) > 0.000001d) return offset.X / direction.X;
        if (Math.Abs(direction.Y) > 0.000001d && Math.Abs(offset.Y) > 0.000001d) return offset.Y / direction.Y;
        return 0d;
    }

    public LineCoefficients Coefficients() => LineOperations.Coefficients(StartPoint, EndPoint);
    public LineCoefficients UnnormalizedCoefficients() => LineOperations.UnnormalizedCoefficients(StartPoint, EndPoint);
    public double DistanceTo(TPoint point) => Coefficients().DistanceTo(point);
    public TPoint NearestPoint(TPoint point) => Coefficients().NearestPoint(point);
    public double NearestPos(TPoint point) => PosForPoint(NearestPoint(point));
    public int WhichSide(TPoint point)
    {
        var value = Coefficients().A * point.X + Coefficients().B * point.Y + Coefficients().C;
        return value < 0d ? -1 : value > 0d ? 1 : 0;
    }
    public double Angle()
    {
        var angle = Math.Atan2(EndPoint.Y - StartPoint.Y, EndPoint.X - StartPoint.X);
        return angle < 0d ? angle + 2d * Math.PI : angle;
    }
    public double AngleTo(Line<TPoint> other)
    {
        var delta = Angle() - other.Angle();
        if (delta < 0d) delta += 2d * Math.PI;
        return delta;
    }
    public Curve<TPoint> ToBezierCurve() => LineOperations.ToBezierCurve<TPoint>(StartPoint, EndPoint);
}

/// <summary>Coefficients for ax + by + c = 0.</summary>
public readonly record struct LineCoefficients(double A, double B, double C)
{
    public bool IsPoint => A == 0d && B == 0d;
    public double DistanceTo<TPoint>(TPoint point) where TPoint : ICoordinate2D<TPoint>
        => IsPoint ? double.NaN : A * point.X + B * point.Y + C;
    public LineCoefficients ToPerpendicularLine<TPoint>(TPoint point) where TPoint : ICoordinate2D<TPoint>
    {
        if (IsPoint) return new(0d, 0d, 0d);
        var a = B; var b = A;
        return new(a, b, -(a * point.X + b * point.Y));
    }
    public TPoint NearestPoint<TPoint>(TPoint point) where TPoint : ICoordinate2D<TPoint>
    {
        var distance = DistanceTo(point);
        return TPoint.FromComponents([point.X - A * distance, point.Y - B * distance]);
    }
    public double XForY(double y) => -(B * y + C) / A;
    public double YForX(double x) => -(A * x + C) / B;
}

/// <summary>Operations on two-dimensional line segments and rays.</summary>
public static class LineOperations
{
    public static LineCoefficients Coefficients<TPoint>(TPoint start, TPoint end) where TPoint : ICoordinate2D<TPoint>
        => Normalize(UnnormalizedCoefficients(start, end));
    public static LineCoefficients UnnormalizedCoefficients<TPoint>(TPoint start, TPoint end) where TPoint : ICoordinate2D<TPoint>
    {
        var dx = end.X - start.X; var dy = end.Y - start.Y;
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

    /// <summary>Intersects two finite line segments, including endpoints.</summary>
    public static bool TryLineIntersection<TPoint>(TPoint a0, TPoint a1, TPoint b0, TPoint b1, out TPoint intersection)
        where TPoint : ICoordinate2D<TPoint>
    {
        var a = a1 - a0; var b = b1 - b0;
        var denominator = Cross(a, b);
        if (denominator == 0d) { intersection = default!; return false; }
        var t = Cross(b0 - a0, b) / denominator;
        var u = Cross(b0 - a0, a) / denominator;
        if (t < 0d || t > 1d || u < 0d || u > 1d) { intersection = default!; return false; }
        intersection = a0 + a * t;
        return true;
    }

    public static bool TrySegmentIntersection<TPoint>(TPoint a0, TPoint a1, TPoint b0, TPoint b1, out TPoint intersection)
        where TPoint : ICoordinate2D<TPoint>
    {
        return TryLineIntersection(a0, a1, b0, b1, out intersection);
    }

    /// <summary>Intersects a finite segment with an infinite ray.</summary>
    public static bool TryLineRayIntersection<TPoint>(TPoint lineStart, TPoint lineEnd, TPoint rayStart, TPoint rayThrough, out TPoint intersection)
        where TPoint : ICoordinate2D<TPoint>
    {
        var line = lineEnd - lineStart; var ray = rayThrough - rayStart;
        var denominator = Cross(line, ray);
        if (denominator == 0d) { intersection = default!; return false; }
        var t = Cross(rayStart - lineStart, ray) / denominator;
        if (t < 0d || t > 1d) { intersection = default!; return false; }
        intersection = lineStart + line * t;
        return true;
    }

    /// <summary>Returns the infinite-line intersection of two rays, matching the upstream divisor threshold.</summary>
    public static bool TryRayIntersection<TPoint>(TPoint originA, TPoint throughA, TPoint originB, TPoint throughB, out TPoint intersection)
        where TPoint : ICoordinate2D<TPoint>
    {
        var a = throughA - originA; var b = throughB - originB;
        var denominator = Cross(a, b);
        if (Math.Abs(denominator) <= 2e-12d) { intersection = default!; return false; }
        var t = Cross(originB - originA, b) / denominator;
        intersection = originA + a * t;
        return true;
    }

    public static bool TryClipToBounds<TPoint>(TPoint start, TPoint end, TPoint min, TPoint max, out (TPoint Start, TPoint End) clipped)
        where TPoint : ICoordinate2D<TPoint>
    {
        var boundsMinX = Math.Min(min.X, max.X); var boundsMaxX = Math.Max(min.X, max.X);
        var boundsMinY = Math.Min(min.Y, max.Y); var boundsMaxY = Math.Max(min.Y, max.Y);
        min = TPoint.FromComponents([boundsMinX, boundsMinY]);
        max = TPoint.FromComponents([boundsMaxX, boundsMaxY]);
        var dx = end.X - start.X; var dy = end.Y - start.Y;
        var t0 = 0d; var t1 = 1d;
        if (!Clip(-dx, start.X - min.X, ref t0, ref t1) || !Clip(dx, max.X - start.X, ref t0, ref t1)
            || !Clip(-dy, start.Y - min.Y, ref t0, ref t1) || !Clip(dy, max.Y - start.Y, ref t0, ref t1))
        { clipped = default; return false; }
        clipped = (start + (end - start) * t0, start + (end - start) * t1);
        return true;
    }

    public static Curve<TPoint> ToBezierCurve<TPoint>(TPoint start, TPoint end) where TPoint : ICoordinate2D<TPoint>
        => Curve<TPoint>.FromPoints(start, (start + (end - start) * 0.3333d, start + (end - start) * 0.6666d), end);

    private static double Cross<TPoint>(TPoint a, TPoint b) where TPoint : ICoordinate2D<TPoint> => a.X * b.Y - a.Y * b.X;
    private static LineCoefficients Normalize(LineCoefficients coefficients)
    {
        var factor = Math.Sqrt(coefficients.A * coefficients.A + coefficients.B * coefficients.B);
        return new(coefficients.A / factor, coefficients.B / factor, coefficients.C / factor);
    }
    private static bool Clip(double p, double q, ref double t0, ref double t1)
    {
        if (p == 0d) return q >= 0d;
        var r = q / p;
        if (p < 0d) { if (r > t1) return false; if (r > t0) t0 = r; }
        else { if (r < t0) return false; if (r < t1) t1 = r; }
        return true;
    }
}
