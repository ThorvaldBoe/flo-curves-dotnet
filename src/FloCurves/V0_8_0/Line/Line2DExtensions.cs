using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Line;

/// <summary>2D line operations corresponding to the 0.8.0 Line2D blanket implementation.</summary>
public static class Line2DExtensions
{
    public static LineCoefficients Coefficients<TLine, TPoint>(this ILine<TLine, TPoint> line)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        return LineOperations.Coefficients(start, end);
    }

    public static LineCoefficients UnnormalizedCoefficients<TLine, TPoint>(this ILine<TLine, TPoint> line)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        return LineOperations.UnnormalizedCoefficients(start, end);
    }

    public static double DistanceTo<TLine, TPoint>(this ILine<TLine, TPoint> line, TPoint point)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => line.Coefficients().DistanceTo(point);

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

    public static TPoint NearestPoint<TLine, TPoint>(this ILine<TLine, TPoint> line, TPoint point)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => line.Coefficients().NearestPoint(point);

    public static double NearestPos<TLine, TPoint>(this ILine<TLine, TPoint> line, TPoint point)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => line.PosForPoint(line.NearestPoint(point));

    public static double Angle<TLine, TPoint>(this ILine<TLine, TPoint> line)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (start, end) = line.Points;
        var direction = end - start;
        var angle = Math.Atan2(direction.Y, direction.X);
        return angle < 0d ? angle + 2d * Math.PI : angle;
    }

    public static double AngleTo<TLine, TOtherLine, TPoint>(this ILine<TLine, TPoint> line,
        ILine<TOtherLine, TPoint> otherLine)
        where TLine : ILine<TLine, TPoint>
        where TOtherLine : ILine<TOtherLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var delta = line.Angle() - otherLine.Angle();
        return delta < 0d ? delta + 2d * Math.PI : delta;
    }

    public static LineCoefficients Coefficients<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).Coefficients();

    public static LineCoefficients UnnormalizedCoefficients<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).UnnormalizedCoefficients();

    public static double DistanceTo<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).DistanceTo(point);

    public static sbyte WhichSide<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).WhichSide(point);

    public static TPoint NearestPoint<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).NearestPoint(point);

    public static double NearestPos<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).NearestPos(point);

    public static double Angle<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TupleLine<TPoint>.FromTuple(line).Angle();

    public static double AngleTo<TPoint>(this (TPoint Start, TPoint End) line,
        (TPoint Start, TPoint End) otherLine)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => AngleTo<TupleLine<TPoint>, TupleLine<TPoint>, TPoint>(
            TupleLine<TPoint>.FromTuple(line), TupleLine<TPoint>.FromTuple(otherLine));

    public static double AngleTo<TLine, TPoint>(this (TPoint Start, TPoint End) line,
        ILine<TLine, TPoint> otherLine)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => AngleTo<TupleLine<TPoint>, TLine, TPoint>(TupleLine<TPoint>.FromTuple(line), otherLine);

    public static double AngleTo<TLine, TPoint>(this ILine<TLine, TPoint> line,
        (TPoint Start, TPoint End) otherLine)
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => AngleTo<TLine, TupleLine<TPoint>, TPoint>(line, TupleLine<TPoint>.FromTuple(otherLine));
}
