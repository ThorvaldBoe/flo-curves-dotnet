using FloCurves.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Geometry;

/// <summary>A supplemental one-dimensional coordinate helper; the 0.3.1 Rust baseline does not export this type.</summary>
public readonly record struct Coord1(double Value) : ICoordinate<Coord1>
{
    public double X => Value;
    public double Item1 => Value;
    public static nuint ComponentCount => (nuint)1;
    public static Coord1 Origin => new(0d);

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
