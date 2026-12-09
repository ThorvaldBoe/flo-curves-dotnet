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

        var fiveA = new Probe5(1d, 2d, 3d, 4d, 5d);
        var fiveB = new Probe5(6d, 4d, 3d, 2d, 1d);
        actual.Add($"five,dot,{Encode(CoordinateOperations.Dot(fiveA, fiveB))}");
        actual.Add($"five,magnitude,{Encode(CoordinateOperations.Magnitude(fiveA))}");
        actual.Add($"five,distance,{Encode(CoordinateOperations.DistanceTo(fiveA, fiveB))}");
        AddPoint(actual, "five,unit", CoordinateOperations.ToUnitVector(fiveA));
        AddPoint(actual, "five,unit_zero", CoordinateOperations.ToUnitVector(Probe5.Origin));
        actual.Add($"five,is_nan_last,{Bool(CoordinateOperations.IsNaN(new Probe5(1d, 2d, 3d, 4d, double.NaN)))}");
        actual.Add($"five,is_nan_infinity,{Bool(CoordinateOperations.IsNaN(new Probe5(1d, 2d, 3d, 4d, double.PositiveInfinity)))}");
        AddPoint(actual, "five,round", CoordinateOperations.Round(new Probe5(0.5d, -0.5d, 1.5d, -1.5d, 2.5d), 1d));
        actual.Add($"five,near,boundary,{Bool(CoordinateOperations.IsNearTo(fiveA, fiveB, 7d))}");
        actual.Add($"five,near,below,{Bool(CoordinateOperations.IsNearTo(fiveA, fiveB, Math.BitDecrement(7d)))}");

        Probe5[] fivePoints = [new(1d, 10d, 100d, -1d, -10d), new(2d, 20d, 200d, -2d, -20d), new(3d, 30d, 300d, -3d, -30d)];
        var fiveSmoothed = CoordinateOperations.Smooth(fivePoints, [0.1d, 0.2d, 0.3d, 0.4d]);
        for (var index = 0; index < fiveSmoothed.Count; index++)
            AddPoint(actual, $"five,smooth,{index}", fiveSmoothed[index]);

        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "generic-coordinate-0.3.1.csv"));
        Assert.Equal(expected, actual);
    }

    private static void AddPoint(List<string> rows, string prefix, Probe3 point)
        => rows.Add($"{prefix},{Encode(point.X)},{Encode(point.Y)},{Encode(point.Z)}");

    private static void AddPoint(List<string> rows, string prefix, Probe5 point)
        => rows.Add($"{prefix},{Encode(point.A)},{Encode(point.B)},{Encode(point.C)},{Encode(point.D)},{Encode(point.E)}");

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

    private readonly record struct Probe5(double A, double B, double C, double D, double E) : ICoordinate<Probe5>
    {
        public static nuint ComponentCount => 5;
        public static Probe5 Origin => new(0d, 0d, 0d, 0d, 0d);
        public static Probe5 FromComponents(ReadOnlySpan<double> components)
            => new(components[0], components[1], components[2], components[3], components[4]);
        public double GetComponent(nuint index) => index switch
        {
            0 => A,
            1 => B,
            2 => C,
            3 => D,
            4 => E,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static Probe5 FromBiggestComponents(Probe5 first, Probe5 second)
            => new(first.A > second.A ? first.A : second.A,
                first.B > second.B ? first.B : second.B,
                first.C > second.C ? first.C : second.C,
                first.D > second.D ? first.D : second.D,
                first.E > second.E ? first.E : second.E);
        public static Probe5 FromSmallestComponents(Probe5 first, Probe5 second)
            => new(first.A < second.A ? first.A : second.A,
                first.B < second.B ? first.B : second.B,
                first.C < second.C ? first.C : second.C,
                first.D < second.D ? first.D : second.D,
                first.E < second.E ? first.E : second.E);
        public static Probe5 operator +(Probe5 first, Probe5 second)
            => new(first.A + second.A, first.B + second.B, first.C + second.C, first.D + second.D, first.E + second.E);
        public static Probe5 operator -(Probe5 first, Probe5 second)
            => new(first.A - second.A, first.B - second.B, first.C - second.C, first.D - second.D, first.E - second.E);
        public static Probe5 operator *(Probe5 point, double scale)
            => new(point.A * scale, point.B * scale, point.C * scale, point.D * scale, point.E * scale);
    }
}
