using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Tests;

public sealed class CoordinateEdgeOracleV080Tests
{
    [Fact]
    public void CoordinateEdgeCasesMatchPinnedRust080Oracle()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "coordinate-edges-0.8.0.csv"));
        var actual = new List<string>();
        var nan1 = FromBits(0x7ff8_0000_0000_0001UL);
        var nan2 = FromBits(0x7ff8_0000_0000_0002UL);
        var positiveZero = 0d;
        var negativeZero = -0d;

        foreach (var (id, first, second) in new (string, Coord2, Coord2)[]
        {
            ("signed_zero_forward", new(negativeZero, 4d), new(positiveZero, 4d)),
            ("signed_zero_reverse", new(positiveZero, 4d), new(negativeZero, 4d)),
            ("nan_first", new(nan1, nan1), new(3d, 4d)),
            ("nan_second", new(3d, 4d), new(nan2, nan2)),
            ("nan_payload_tie", new(nan1, nan1), new(nan2, nan2))
        })
            AddSelection(actual, "coord2", id, first, second, Coord2.FromBiggestComponents, Coord2.FromSmallestComponents,
                (point, component) => Get(point, component), 2);

        foreach (var (id, first, second) in new (string, Coord3, Coord3)[]
        {
            ("signed_zero_forward", new(negativeZero, 4d, 7d), new(positiveZero, 4d, 8d)),
            ("signed_zero_reverse", new(positiveZero, 4d, 8d), new(negativeZero, 4d, 7d)),
            ("nan_first", new(nan1, nan1, nan1), new(3d, 4d, 5d)),
            ("nan_second", new(3d, 4d, 5d), new(nan2, nan2, nan2)),
            ("nan_payload_tie", new(nan1, nan1, nan1), new(nan2, nan2, nan2))
        })
            AddSelection(actual, "coord3", id, first, second, Coord3.FromBiggestComponents, Coord3.FromSmallestComponents,
                (point, component) => Get(point, component), 3);

        foreach (var (id, point, accuracy) in new (string, Coord3, double)[]
        {
            ("half_ties", new(0.5d, -0.5d, 1.5d), 1d),
            ("negative_accuracy", new(1.2d, -1.2d, 0.1d), -0.5d),
            ("signed_zero", new(negativeZero, positiveZero, negativeZero), 1d),
            ("zero_accuracy", new(1.25d, -2.75d, 0d), 0d),
            ("nan_accuracy", new(1.25d, -2.75d, 3.5d), double.NaN),
            ("infinite_accuracy", new(1.25d, -2.75d, 3.5d), double.PositiveInfinity),
            ("nonfinite_values", new(double.PositiveInfinity, double.NegativeInfinity, nan1), 1d)
        })
        {
            var rounded = point.Round(accuracy);
            actual.Add($"round,coord3,{id},{Encode(rounded.X)},{Encode(rounded.Y)},{Encode(rounded.Z)}");
        }

        foreach (var (id, point, other, maxDistance) in new (string, Coord3, Coord3, double)[]
        {
            ("boundary", new(0d, 0d, 0d), new(3d, 4d, 0d), 5d),
            ("below_boundary", new(0d, 0d, 0d), new(3d, 4d, 0d), Math.BitDecrement(5d)),
            ("negative_threshold", new(0d, 0d, 0d), new(3d, 4d, 0d), -5d),
            ("infinite_delta_finite_threshold", new(double.PositiveInfinity, 0d, 0d), Coord3.Origin, 5d),
            ("infinite_delta_infinite_threshold", new(double.PositiveInfinity, 0d, 0d), Coord3.Origin, double.PositiveInfinity),
            ("same_infinity", new(double.PositiveInfinity, 0d, 0d), new(double.PositiveInfinity, 0d, 0d), double.PositiveInfinity),
            ("nan_delta", new(nan1, 0d, 0d), Coord3.Origin, double.PositiveInfinity),
            ("infinite_threshold", new(1d, 2d, 3d), new(3d, 4d, 5d), double.PositiveInfinity),
            ("nan_threshold", new(1d, 2d, 3d), new(3d, 4d, 5d), double.NaN)
        })
            actual.Add($"near,coord3,{id},{point.IsNearTo(other, maxDistance).ToString().ToLowerInvariant()}");

        Coord3[] points = [new(1d, 10d, 100d), new(2d, 20d, 200d), new(3d, 30d, 300d)];
        foreach (var (id, weights) in new (string, double[])[]
        {
            ("empty", []),
            ("single", [1d]),
            ("even_two", [0.25d, 0.75d]),
            ("even_four", [0.1d, 0.2d, 0.3d, 0.4d]),
            ("wide_seven", [0.05d, 0.1d, 0.15d, 0.2d, 0.2d, 0.15d, 0.15d]),
            ("nan_weight", [0d, double.NaN, 0d])
        })
        {
            var smoothed = CoordinateOperations.Smooth(points, weights);
            for (var index = 0; index < smoothed.Count; index++)
                actual.Add($"smooth,coord3,{id},{index},{Encode(smoothed[index].X)},{Encode(smoothed[index].Y)},{Encode(smoothed[index].Z)}");
        }

        Assert.Equal(expected, actual);
    }

    private static void AddSelection<T>(List<string> rows, string dimensions, string id, T first, T second,
        Func<T, T, T> biggest, Func<T, T, T> smallest, Func<T, int, double> get, int count)
    {
        foreach (var (operation, selected) in new[] { ("big", biggest(first, second)), ("small", smallest(first, second)) })
            for (var component = 0; component < count; component++)
                rows.Add($"select,{dimensions},{id},{operation},{component},{EncodeBits(get(selected, component))}");
    }

    private static double Get(Coord2 point, int component) => component == 0 ? point.X : point.Y;
    private static double Get(Coord3 point, int component) => component switch { 0 => point.X, 1 => point.Y, _ => point.Z };

    private static double FromBits(ulong bits) => BitConverter.Int64BitsToDouble(unchecked((long)bits));

    private static string Encode(double value)
    {
        if (double.IsNaN(value)) return "nan";
        if (double.IsPositiveInfinity(value)) return "+inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        return EncodeBits(value);
    }

    private static string EncodeBits(double value) =>
        unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("X16", CultureInfo.InvariantCulture);
}
