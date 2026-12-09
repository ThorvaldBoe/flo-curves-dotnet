using System.Globalization;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class FillSettingsEdgesOracleV080Tests
{
    [Fact]
    public void StepAndFitErrorBoundaryCasesMatchPinnedRust080Oracle()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "fill-settings-edges-0.8.0.csv"));
        var actual = new List<string>();
        var center = Coord2.Origin;
        var near = 0.7071067811865476d;
        var stepCases = new (string Id, double Value)[]
        {
            ("negative", -0.75d),
            ("near_below", Math.BitDecrement(near)),
            ("near_equal", near),
            ("near_above", Math.BitIncrement(near)),
            ("positive_infinity", double.PositiveInfinity),
            ("negative_infinity", double.NegativeInfinity)
        };
        foreach (var (id, step) in stepCases)
        {
            var outline = PathFillAlgorithms.TraceOutlineConvex(center, new FillSettings().WithStep(step), CircleRayCast(center, 1d));
            actual.Add($"step,{id},{Encode(step)},{outline.Count}");
        }

        foreach (var (id, step) in new[] { ("zero_no_hits", 0d), ("nan_no_hits", double.NaN) })
        {
            var outline = PathFillAlgorithms.TraceOutlineConvex(center, new FillSettings().WithStep(step),
                static (_, _) => Array.Empty<RayCollision<Coord2, int>>());
            actual.Add($"step,{id},{Encode(step)},{outline.Count}");
        }

        var fitCases = new (string Id, double Value)[]
        {
            ("zero", 0d),
            ("negative", -0.25d),
            ("below_default", Math.BitDecrement(0.5d)),
            ("default", 0.5d),
            ("above_default", Math.BitIncrement(0.5d)),
            ("nan", double.NaN),
            ("positive_infinity", double.PositiveInfinity),
            ("negative_infinity", double.NegativeInfinity)
        };
        foreach (var (id, fitError) in fitCases)
        {
            var path = PathFillAlgorithms.FloodFillConvex(center,
                new FillSettings().WithStep(100d).WithFitError(fitError), CircleRayCast(center, 10d));
            actual.Add(path is null
                ? $"fit,{id},{Encode(fitError)},none"
                : $"fit,{id},{Encode(fitError)},{path.ToCurves().Count()}");
        }

        Assert.Equal(expected, actual);
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            var direction = (to - from).ToUnitVector();
            return [new RayCollision<Coord2, int>(center + direction * radius, 0)];
        };

    private static string Encode(double value)
    {
        if (double.IsNaN(value)) return "nan";
        if (double.IsPositiveInfinity(value)) return "+inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        return unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("X16", CultureInfo.InvariantCulture);
    }
}
