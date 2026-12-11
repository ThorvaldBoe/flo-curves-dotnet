using System.Globalization;
using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class OffsetExtremeWidthOracleV080Tests
{
    [Fact]
    public void FiniteWidthsNearDoubleMaxMatchPinnedRustOffsetVariants()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-extreme-width-0.8.0.csv");
        var rows = File.ReadAllLines(path).Select(line => line.Split(',')).ToArray();
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 0d), new Coord2(1d, 0d)), new(1d, 0d));

        foreach (var (id, width) in new[] { ("positive", 1.7e308d), ("negative", -1.7e308d) })
        {
            AssertMatches(rows, id, "offset", CurveOffset.Offset(curve, width, width));
            AssertMatches(rows, id, "scaling", CurveOffset.OffsetScaling(curve, width, width));
            AssertMatches(rows, id, "sampling", CurveOffset.OffsetLmsSampling(curve,
                _ => width, _ => 0d, 16, 0.01d)!);
        }
    }

    [Fact]
    public void AdaptiveSubdivisionFailsFastWhenFiniteSampleDistanceOverflows()
    {
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 0d), new Coord2(1d, 0d)), new(1d, 0d));
        var options = new SubdivisionOffsetOptions();

        var concrete = Assert.Throws<InvalidOperationException>(() =>
            CurveOffset.OffsetLmsSubdivisions(curve, _ => 1.7e308d, _ => 0d, options));
        Assert.Contains("overflowed", concrete.Message, StringComparison.Ordinal);

        var generic = Assert.Throws<InvalidOperationException>(() =>
            CurveOffset.OffsetLmsSubdivisions<Curve<Coord2>, Coord2>(curve,
                _ => 1.7e308d, _ => 0d, options));
        Assert.Contains("overflowed", generic.Message, StringComparison.Ordinal);
    }

    private static void AssertMatches(string[][] rows, string id, string method,
        IReadOnlyList<Curve<Coord2>> actual)
    {
        var expected = rows.Where(row => row[0] == id && row[1] == method)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(expected.Length, actual.Count);
        for (var index = 0; index < actual.Count; index++)
        {
            var curve = actual[index];
            var coordinates = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            Assert.Equal(8, coordinates.Length);
            for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
            {
                var rust = double.Parse(expected[index][coordinate + 3], CultureInfo.InvariantCulture);
                if (double.IsNaN(rust)) Assert.True(double.IsNaN(coordinates[coordinate]),
                    $"{id}/{method} coordinate {coordinate}: expected NaN, got {coordinates[coordinate]:R}");
                else Assert.Equal(rust, coordinates[coordinate]);
            }
        }
    }
}
