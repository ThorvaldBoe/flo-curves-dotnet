using System.Globalization;

namespace FloCurves.Tests;

public sealed class CoordinateEdgeOracleV031Tests
{
    [Fact]
    public void CoordinateEdgeCasesMatchPinnedRustOracle()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "coordinate-edges-0.3.1.csv"));
        var actual = new List<string>();
        var nanCases = new (string Id, Coord2 Point)[]
        {
            ("x_nan", new(double.NaN, 0d)),
            ("y_nan", new(0d, double.NaN)),
            ("positive_infinity", new(double.PositiveInfinity, 0d)),
            ("negative_infinity", new(0d, double.NegativeInfinity)),
            ("nan_and_infinity", new(double.NaN, double.PositiveInfinity))
        };
        foreach (var (id, point) in nanCases)
            actual.Add($"nan,{id},{point.IsNaN().ToString().ToLowerInvariant()}");

        var roundCases = new (string Id, Coord2 Point, double Accuracy)[]
        {
            ("half_ties", new(0.5d, -0.5d), 1d),
            ("negative_accuracy", new(1.2d, -1.2d), -0.5d),
            ("signed_zero", new(-0d, 0d), 1d),
            ("zero_accuracy", new(1.25d, -2.75d), 0d),
            ("nan_accuracy", new(1.25d, -2.75d), double.NaN),
            ("infinite_accuracy", new(1.25d, -2.75d), double.PositiveInfinity),
            ("infinite_values", new(double.PositiveInfinity, double.NegativeInfinity), 1d),
            ("nan_component", new(double.NaN, double.PositiveInfinity), 1d)
        };
        foreach (var (id, point, accuracy) in roundCases)
        {
            var rounded = point.Round(accuracy);
            actual.Add($"round,{id},{Encode(rounded.X)},{Encode(rounded.Y)}");
        }

        var nearCases = new (string Id, Coord2 Point, Coord2 Other, double MaxDistance)[]
        {
            ("boundary", new(0d, 0d), new(3d, 4d), 5d),
            ("below_boundary", new(0d, 0d), new(3d, 4d), Math.BitDecrement(5d)),
            ("negative_threshold", new(0d, 0d), new(3d, 4d), -5d),
            ("infinite_delta_finite_threshold", new(double.PositiveInfinity, 0d), new(0d, 0d), 5d),
            ("infinite_delta_infinite_threshold", new(double.PositiveInfinity, 0d), new(0d, 0d), double.PositiveInfinity),
            ("same_infinity", new(double.PositiveInfinity, 0d), new(double.PositiveInfinity, 0d), double.PositiveInfinity),
            ("nan_delta", new(double.NaN, 0d), new(0d, 0d), double.PositiveInfinity),
            ("finite_infinite_threshold", new(1d, 2d), new(3d, 4d), double.PositiveInfinity),
            ("nan_threshold", new(1d, 2d), new(3d, 4d), double.NaN)
        };
        foreach (var (id, point, other, maxDistance) in nearCases)
            actual.Add($"near,{id},{point.IsNearTo(other, maxDistance).ToString().ToLowerInvariant()}");

        Coord2[] points = [new(1d, 10d), new(2d, 20d), new(3d, 30d)];
        var smoothCases = new (string Id, double[] Weights)[]
        {
            ("empty", []),
            ("single", [1d]),
            ("even_two", [0.5d, 0.5d]),
            ("even_four", [0.1d, 0.2d, 0.3d, 0.4d]),
            ("wide_seven", [0.05d, 0.1d, 0.15d, 0.2d, 0.2d, 0.15d, 0.15d]),
            ("nan_weight", [0d, double.NaN, 0d])
        };
        foreach (var (id, weights) in smoothCases)
        {
            var smoothed = CoordinateOperations.Smooth(points, weights);
            for (var index = 0; index < smoothed.Count; index++)
                actual.Add($"smooth,{id},{index},{Encode(smoothed[index].X)},{Encode(smoothed[index].Y)}");
        }

        foreach (var indexText in new[] { "2", "3", "18446744073709551615" })
        {
            var index = indexText == "18446744073709551615" ? nuint.MaxValue
                : nuint.Parse(indexText, CultureInfo.InvariantCulture);
            Assert.Throws<ArgumentOutOfRangeException>(() => new Coord2(1d, 2d).GetComponent(index));
            actual.Add($"invalid_index,{indexText},true");
        }

        Assert.Equal(expected, actual);
    }

    private static string Encode(double value)
    {
        if (double.IsNaN(value)) return "nan";
        if (double.IsPositiveInfinity(value)) return "+inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        return unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("X16", CultureInfo.InvariantCulture);
    }
}
