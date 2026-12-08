using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Line;

/// <summary>2D line operations corresponding to the 0.3.1 Line2D blanket implementation.</summary>
public static class Line2DExtensions
{
    public static (double A, double B, double C) Coefficients<TLine, TPoint>(this ILine<TLine, TPoint> line)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        return LineOperations.Coefficients(start, end);
    }

    public static (double A, double B, double C) UnnormalizedCoefficients<TLine, TPoint>(this ILine<TLine, TPoint> line)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        return LineOperations.UnnormalizedCoefficients(start, end);
    }

    public static double DistanceTo<TLine, TPoint>(this ILine<TLine, TPoint> line, TPoint point)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (a, b, c) = line.Coefficients();
        return a * point.X + b * point.Y + c;
    }

    public static sbyte WhichSide<TLine, TPoint>(this ILine<TLine, TPoint> line, TPoint point)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        var value = (point.X - start.X) * (end.Y - start.Y)
            - (point.Y - start.Y) * (end.X - start.X);
        var sign = RustFloatMath.Signum(value);
        return (sbyte)(sign < 0d ? -1 : sign > 0d ? 1 : 0);
    }

    public static (double A, double B, double C) Coefficients<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => LineOperations.Coefficients(line.Start, line.End);

    public static (double A, double B, double C) UnnormalizedCoefficients<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => LineOperations.UnnormalizedCoefficients(line.Start, line.End);

    public static double DistanceTo<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (a, b, c) = LineOperations.Coefficients(line.Start, line.End);
        return a * point.X + b * point.Y + c;
    }

    public static sbyte WhichSide<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var value = (point.X - line.Start.X) * (line.End.Y - line.Start.Y)
            - (point.Y - line.Start.Y) * (line.End.X - line.Start.X);
        var sign = RustFloatMath.Signum(value);
        return (sbyte)(sign < 0d ? -1 : sign > 0d ? 1 : 0);
    }
}
