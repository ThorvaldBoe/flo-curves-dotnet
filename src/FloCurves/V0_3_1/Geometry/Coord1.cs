using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Geometry;

/// <summary>A scalar coordinate for generic APIs, corresponding to Rust's <c>f64: Coordinate</c> implementation.</summary>
public readonly record struct Coord1(double Value) : ICoordinate<Coord1>
{
    public double X => Value;
    public double Item1 => Value;
    public static nuint ComponentCount => (nuint)1;
    public static Coord1 Origin => new(0d);

    /// <summary>The Rust scalar coordinate returns its value for any component index.</summary>
    public double GetComponent(int index) => Value;
    public double GetComponent(nuint index) => Value;

    public double Dot(Coord1 other) => Value * other.Value;
    public double DistanceTo(Coord1 target) => Math.Abs(Value - target.Value);
    public bool Equals(Coord1 other) => Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();

    public static Coord1 FromComponents(ReadOnlySpan<double> components) => new(components[0]);
    public static Coord1 FromBiggestComponents(Coord1 first, Coord1 second)
        => new(first.Value > second.Value ? first.Value : second.Value);
    public static Coord1 FromSmallestComponents(Coord1 first, Coord1 second)
        => new(first.Value < second.Value ? first.Value : second.Value);

    public static Coord1 operator +(Coord1 first, Coord1 second) => new(first.Value + second.Value);
    public static Coord1 operator -(Coord1 first, Coord1 second) => new(first.Value - second.Value);
    public static Coord1 operator *(Coord1 point, double scale) => new(point.Value * scale);
    public static Coord1 operator *(double scale, Coord1 point) => point * scale;
}
