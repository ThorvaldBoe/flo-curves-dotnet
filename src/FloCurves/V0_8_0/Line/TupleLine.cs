using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_8_0.Line;

/// <summary>A line adapter for the Rust <c>(Point, Point)</c> line implementation.</summary>
public readonly struct TupleLine<TPoint> : ILine<TupleLine<TPoint>, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    public TPoint Start { get; }
    public TPoint End { get; }
    public (TPoint Start, TPoint End) Points => (Start, End);

    public TupleLine(TPoint start, TPoint end) => (Start, End) = (start, end);

    public TupleLine((TPoint Start, TPoint End) points)
        : this(points.Start, points.End)
    {
    }

    public static TupleLine<TPoint> FromPoints(TPoint startPoint, TPoint endPoint)
        => new(startPoint, endPoint);

    public static TupleLine<TPoint> FromTuple((TPoint Start, TPoint End) line)
        => new(line);

    public TPoint PointAtPos(double t)
    {
        var delta = End - Start;
        return Start + delta * t;
    }

    public double PosForPoint(TPoint point)
    {
        var deltaLine = End - Start;
        var deltaPoint = point - Start;
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            var lineComponent = deltaLine.GetComponent(index);
            var pointComponent = deltaPoint.GetComponent(index);
            if (Math.Abs(lineComponent) > 0.000001d && Math.Abs(pointComponent) > 0.000001d)
                return pointComponent / lineComponent;
        }
        return 0d;
    }
    public TCurve ToBezierCurve<TCurve>()
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => LineOperations.ToBezierCurve<TCurve, TupleLine<TPoint>, TPoint>(this);
    public (TPoint Start, TPoint End) ToTuple() => Points;

    public static implicit operator TupleLine<TPoint>((TPoint Start, TPoint End) line)
        => FromTuple(line);

    public static implicit operator (TPoint Start, TPoint End)(TupleLine<TPoint> line)
        => line.Points;
}

/// <summary>Convenience conversions between value tuples and <see cref="TupleLine{TPoint}"/>.</summary>
public static class TupleLineExtensions
{
    public static TPoint PointAtPos<TPoint>(this (TPoint Start, TPoint End) line, double t)
        where TPoint : struct, ICoordinate<TPoint>
        => TupleLine<TPoint>.FromTuple(line).PointAtPos(t);

    public static double PosForPoint<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, ICoordinate<TPoint>
        => TupleLine<TPoint>.FromTuple(line).PosForPoint(point);

    public static Curve<TPoint> ToBezierCurve<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => LineOperations.ToBezierCurve(line.Start, line.End);
    public static TupleLine<TPoint> AsLine<TPoint>(this (TPoint Start, TPoint End) line)
        where TPoint : struct, ICoordinate<TPoint>
        => TupleLine<TPoint>.FromTuple(line);
}
