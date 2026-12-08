using FloCurves.Geometry;

namespace FloCurves.Internal;

/// <summary>Internal scalar coordinate used by algorithms that project a multidimensional curve onto one axis.</summary>
internal readonly record struct ScalarCoordinate1(double Value) : ICoordinate<ScalarCoordinate1>
{
    public double X => Value;
    public double Item1 => Value;
    public static nuint ComponentCount => (nuint)1;
    public static ScalarCoordinate1 Origin => new(0d);

    public double GetComponent(int index) => Value;
    public double GetComponent(nuint index) => Value;
    public double Dot(ScalarCoordinate1 other) => Value * other.Value;
    public double DistanceTo(ScalarCoordinate1 target) => Math.Abs(Value - target.Value);
    public bool Equals(ScalarCoordinate1 other) => Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();
    public static ScalarCoordinate1 FromComponents(ReadOnlySpan<double> components) => new(components[0]);
    public static ScalarCoordinate1 FromBiggestComponents(ScalarCoordinate1 first, ScalarCoordinate1 second)
        => new(first.Value > second.Value ? first.Value : second.Value);
    public static ScalarCoordinate1 FromSmallestComponents(ScalarCoordinate1 first, ScalarCoordinate1 second)
        => new(first.Value < second.Value ? first.Value : second.Value);
    public static ScalarCoordinate1 operator +(ScalarCoordinate1 first, ScalarCoordinate1 second) => new(first.Value + second.Value);
    public static ScalarCoordinate1 operator -(ScalarCoordinate1 first, ScalarCoordinate1 second) => new(first.Value - second.Value);
    public static ScalarCoordinate1 operator *(ScalarCoordinate1 point, double scale) => new(point.Value * scale);
    public static ScalarCoordinate1 operator *(double scale, ScalarCoordinate1 point) => point * scale;
}
