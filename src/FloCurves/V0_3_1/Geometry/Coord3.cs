using FloCurves.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Geometry;

/// <summary>A three-dimensional coordinate for generic curve evaluation and geometry operations.</summary>
public record struct Coord3 : IVectorCoordinate3D<Coord3>
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }

    public Coord3(double x, double y, double z) => (X, Y, Z) = (x, y, z);

    public double Item1 => X;
    public double Item2 => Y;
    public double Item3 => Z;
    public static nuint ComponentCount => (nuint)3;
    public static Coord3 Origin => new(0d, 0d, 0d);

    public Coord3(Coord2 position, double z) : this(position.X, position.Y, z) { }

    public void Deconstruct(out double x, out double y, out double z) => (x, y, z) = (X, Y, Z);

    public double GetComponent(nuint index) => index switch
    {
        0 => X,
        1 => Y,
        2 => Z,
        _ => throw new ArgumentOutOfRangeException(nameof(index), "Coord3 only has three components.")
    };

    public double GetComponent(int index)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        return GetComponent((nuint)index);
    }

    public static Coord3 FromComponents(ReadOnlySpan<double> components) => new(components[0], components[1], components[2]);
    public static Coord3 FromBiggestComponents(Coord3 first, Coord3 second)
        => new(first.X > second.X ? first.X : second.X, first.Y > second.Y ? first.Y : second.Y, first.Z > second.Z ? first.Z : second.Z);
    public static Coord3 FromSmallestComponents(Coord3 first, Coord3 second)
        => new(first.X < second.X ? first.X : second.X, first.Y < second.Y ? first.Y : second.Y, first.Z < second.Z ? first.Z : second.Z);

    public static Coord3 operator +(Coord3 first, Coord3 second) => new(first.X + second.X, first.Y + second.Y, first.Z + second.Z);
    public static Coord3 operator -(Coord3 first, Coord3 second) => new(first.X - second.X, first.Y - second.Y, first.Z - second.Z);
    public static Coord3 operator *(Coord3 point, double scale) => new(point.X * scale, point.Y * scale, point.Z * scale);
    public static Coord3 operator *(double scale, Coord3 point) => point * scale;
}
