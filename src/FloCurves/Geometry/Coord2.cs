using FloCurves.Geometry;

namespace FloCurves;

public record struct Coord2 : IVectorCoordinate2D<Coord2>
{
    public double X { get; set; }
    public double Y { get; set; }

    public Coord2(double x, double y) => (X, Y) = (x, y);

    public double Item1 => X;
    public double Item2 => Y;
    public static nuint ComponentCount => (nuint)2;
    public static Coord2 Origin => new(0d, 0d);

    public double GetComponent(nuint index) => index switch
    {
        0 => X,
        1 => Y,
        _ => throw new ArgumentOutOfRangeException(nameof(index), "Coord2 only has two components.")
    };

    public double GetComponent(int index)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        return GetComponent((nuint)index);
    }

    public static Coord2 FromCoordinate<TCoordinate>(TCoordinate coordinate) where TCoordinate : struct, ICoordinate2D<TCoordinate>
        => new(coordinate.X, coordinate.Y);
    public static Coord2 FromComponents(ReadOnlySpan<double> components) => new(components[0], components[1]);
    public static Coord2 FromBiggestComponents(Coord2 first, Coord2 second) => new(
        first.X > second.X ? first.X : second.X, first.Y > second.Y ? first.Y : second.Y);
    public static Coord2 FromSmallestComponents(Coord2 first, Coord2 second) => new(
        first.X < second.X ? first.X : second.X, first.Y < second.Y ? first.Y : second.Y);

    public double Dot(Coord2 other) => X * other.X + Y * other.Y;
    public double DistanceTo(Coord2 target)
    {
        var distanceX = target.X - X;
        var distanceY = target.Y - Y;
        return Math.Sqrt(distanceX * distanceX + distanceY * distanceY);
    }

    public bool Equals(Coord2 other) => X == other.X && Y == other.Y;
    public override int GetHashCode() => HashCode.Combine(X, Y);

    public static Coord2 operator +(Coord2 first, Coord2 second) => new(first.X + second.X, first.Y + second.Y);
    public static Coord2 operator -(Coord2 first, Coord2 second) => new(first.X - second.X, first.Y - second.Y);
    public static Coord2 operator *(Coord2 point, double scale) => new(point.X * scale, point.Y * scale);
    public static Coord2 operator *(double scale, Coord2 point) => point * scale;

    public void Deconstruct(out double x, out double y) => (x, y) = (X, Y);
}
