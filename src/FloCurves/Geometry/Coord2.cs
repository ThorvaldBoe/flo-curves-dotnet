using FloCurves.Geometry;

namespace FloCurves;

public readonly record struct Coord2(double X, double Y) : ICoordinate2D<Coord2>
{
    public double Item1 => X;
    public double Item2 => Y;
    public static int ComponentCount => 2;
    public static Coord2 Origin => new(0d, 0d);

    public double GetComponent(int index) => index switch
    {
        0 => X,
        1 => Y,
        _ => throw new ArgumentOutOfRangeException(nameof(index), "Coord2 only has two components.")
    };

    public static Coord2 FromComponents(ReadOnlySpan<double> components) => new(components[0], components[1]);
    public static Coord2 FromBiggestComponents(Coord2 first, Coord2 second) => new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y));
    public static Coord2 FromSmallestComponents(Coord2 first, Coord2 second) => new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y));

    public static Coord2 operator +(Coord2 first, Coord2 second) => new(first.X + second.X, first.Y + second.Y);
    public static Coord2 operator -(Coord2 first, Coord2 second) => new(first.X - second.X, first.Y - second.Y);
    public static Coord2 operator *(Coord2 point, double scale) => new(point.X * scale, point.Y * scale);
    public static Coord2 operator *(double scale, Coord2 point) => point * scale;

    public void Deconstruct(out double x, out double y) => (x, y) = (X, Y);
}
