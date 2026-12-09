using System.Globalization;
using FloCurves.Geometry;

namespace FloCurves.Tests;

public sealed class GenericCoordinateOracleV031Tests
{
    [Fact]
    public void DefaultCoordinateOperationsMatchPinnedRustCustomCoordinate()
    {
        var first = new Probe3(1d, 2d, 2d);
        var second = new Probe3(4d, 6d, 5d);
        var actual = new List<string>
        {
            $"dot,default,{Encode(CoordinateOperations.Dot(first, second))}",
            $"magnitude,default,{Encode(CoordinateOperations.Magnitude(first))}",
            $"distance,default,{Encode(CoordinateOperations.DistanceTo(first, second))}"
        };
        AddPoint(actual, "unit", CoordinateOperations.ToUnitVector(first));
        AddPoint(actual, "unit_zero", CoordinateOperations.ToUnitVector(Probe3.Origin));
        actual.Add($"is_nan,finite,{Bool(CoordinateOperations.IsNaN(first))}");
        actual.Add($"is_nan,nan_component,{Bool(CoordinateOperations.IsNaN(new Probe3(1d, double.NaN, 2d)))}");
        actual.Add($"is_nan,infinity,{Bool(CoordinateOperations.IsNaN(new Probe3(1d, double.PositiveInfinity, 2d)))}");
        AddPoint(actual, "round", CoordinateOperations.Round(new Probe3(1.25d, -2.75d, 3.5d), 0.5d));
        actual.Add($"near,boundary,{Bool(CoordinateOperations.IsNearTo(first, second, Math.Sqrt(34d)))}");
        actual.Add($"near,below,{Bool(CoordinateOperations.IsNearTo(first, second, Math.BitDecrement(Math.Sqrt(34d))))}");

        AddPoint(actual, "biggest_nan_order", Probe3.FromBiggestComponents(
            new(double.NaN, 3d, double.NaN), new(4d, double.NaN, 6d)));
        AddPoint(actual, "smallest_nan_order", Probe3.FromSmallestComponents(
            new(double.NaN, 3d, double.NaN), new(4d, double.NaN, 6d)));

        Probe3[] points = [new(1d, 10d, -1d), new(2d, 20d, -2d), new(3d, 30d, -3d)];
        var smoothCases = new (string Id, double[] Weights)[]
        {
            ("two", [0.5d, 0.5d]),
            ("four", [0.1d, 0.2d, 0.3d, 0.4d]),
            ("wide", [0.05d, 0.1d, 0.15d, 0.2d, 0.2d, 0.15d, 0.15d]),
            ("nan", [0d, double.NaN, 0d])
        };
        foreach (var (id, weights) in smoothCases)
        {
            var smoothed = CoordinateOperations.Smooth(points, weights);
            for (var index = 0; index < smoothed.Count; index++)
                AddPoint(actual, $"smooth,{id},{index}", smoothed[index]);
        }

        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "generic-coordinate-0.3.1.csv"));
        Assert.Equal(expected, actual);
    }

    private static void AddPoint(List<string> rows, string prefix, Probe3 point)
        => rows.Add($"{prefix},{Encode(point.X)},{Encode(point.Y)},{Encode(point.Z)}");

    private static string Bool(bool value) => value ? "true" : "false";

    private static string Encode(double value)
    {
        if (double.IsNaN(value)) return "nan";
        if (double.IsPositiveInfinity(value)) return "+inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        return unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("X16", CultureInfo.InvariantCulture);
    }

    private readonly record struct Probe3(double X, double Y, double Z) : ICoordinate<Probe3>
    {
        public static nuint ComponentCount => 3;
        public static Probe3 Origin => new(0d, 0d, 0d);
        public static Probe3 FromComponents(ReadOnlySpan<double> components)
            => new(components[0], components[1], components[2]);
        public double GetComponent(nuint index) => index switch
        {
            0 => X,
            1 => Y,
            2 => Z,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static Probe3 FromBiggestComponents(Probe3 first, Probe3 second)
            => new(first.X > second.X ? first.X : second.X,
                first.Y > second.Y ? first.Y : second.Y,
                first.Z > second.Z ? first.Z : second.Z);
        public static Probe3 FromSmallestComponents(Probe3 first, Probe3 second)
            => new(first.X < second.X ? first.X : second.X,
                first.Y < second.Y ? first.Y : second.Y,
                first.Z < second.Z ? first.Z : second.Z);
        public static Probe3 operator +(Probe3 first, Probe3 second)
            => new(first.X + second.X, first.Y + second.Y, first.Z + second.Z);
        public static Probe3 operator -(Probe3 first, Probe3 second)
            => new(first.X - second.X, first.Y - second.Y, first.Z - second.Z);
        public static Probe3 operator *(Probe3 point, double scale)
            => new(point.X * scale, point.Y * scale, point.Z * scale);
    }
}
