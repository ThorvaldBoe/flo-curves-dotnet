using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Line;

/// <summary>Adapts the Rust 0.3.1 tuple line representation to the self-typed C# line contract.</summary>
public readonly record struct TupleLine<TPoint>(TPoint Start, TPoint End) : ILine<TupleLine<TPoint>, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    public (TPoint Start, TPoint End) Points => (Start, End);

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
            if (Math.Abs(lineComponent) > 0.000001d)
                return deltaPoint.GetComponent(index) / lineComponent;
        }
        return 0d;
    }

    public TupleLine((TPoint Start, TPoint End) points) : this(points.Start, points.End) { }

    public static TupleLine<TPoint> FromPoints(TPoint startPoint, TPoint endPoint)
        => new(startPoint, endPoint);

    public static implicit operator TupleLine<TPoint>((TPoint Start, TPoint End) points)
        => new(points);

    public static implicit operator (TPoint Start, TPoint End)(TupleLine<TPoint> line)
        => line.Points;
}

/// <summary>Exposes the 0.3.1 line defaults directly on value-tuple lines.</summary>
public static class TupleLineExtensions
{
    public static TPoint PointAtPos<TPoint>(this (TPoint Start, TPoint End) line, double t)
        where TPoint : struct, ICoordinate<TPoint>
        => new TupleLine<TPoint>(line).PointAtPos(t);

    public static double PosForPoint<TPoint>(this (TPoint Start, TPoint End) line, TPoint point)
        where TPoint : struct, ICoordinate<TPoint>
        => new TupleLine<TPoint>(line).PosForPoint(point);
}
