using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>A three-dimensional coordinate for generic curve evaluation and geometry operations.</summary>
public readonly record struct Coord3(double X, double Y, double Z) : ICoordinate3D<Coord3>
{
    public double Item1 => X;
    public double Item2 => Y;
    public double Item3 => Z;
    public static int ComponentCount => 3;
    public static Coord3 Origin => new(0d, 0d, 0d);

    public Coord3(Coord2 position, double z) : this(position.X, position.Y, z) { }

    public double GetComponent(int index) => index switch
    {
        0 => X,
        1 => Y,
        2 => Z,
        _ => throw new ArgumentOutOfRangeException(nameof(index), "Coord3 only has three components.")
    };

    public static Coord3 FromComponents(ReadOnlySpan<double> components) => new(components[0], components[1], components[2]);
    public static Coord3 FromBiggestComponents(Coord3 first, Coord3 second)
        => new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y), Math.Max(first.Z, second.Z));
    public static Coord3 FromSmallestComponents(Coord3 first, Coord3 second)
        => new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y), Math.Min(first.Z, second.Z));

    public static Coord3 operator +(Coord3 first, Coord3 second) => new(first.X + second.X, first.Y + second.Y, first.Z + second.Z);
    public static Coord3 operator -(Coord3 first, Coord3 second) => new(first.X - second.X, first.Y - second.Y, first.Z - second.Z);
    public static Coord3 operator *(Coord3 point, double scale) => new(point.X * scale, point.Y * scale, point.Z * scale);
    public static Coord3 operator *(double scale, Coord3 point) => point * scale;
}
