using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetLargeTranslationRustOracleTests
{
    private const double Origin = 281_474_976_710_656d; // 2^48; binary64 spacing is 0.0625.
    private const double CoordinateTolerance = 0.0625d;

    [Fact]
    public void V031OffsetAtLargeTranslationMatchesPinnedTag()
    {
        var actual = V031.CurveOffset.Offset(Create031(), 0.5d, 1.5d);
        AssertMatches("offset-large-translation-0.3.1-rust.csv", actual.Select(Points).ToArray());
    }

    [Fact]
    public void V080OffsetAtLargeTranslationMatchesPublishedArchive()
    {
        var actual = V080.CurveOffset.Offset(Create080(), 0.5d, 1.5d);
        AssertMatches("offset-large-translation-0.8.0-rust.csv", actual.Select(Points).ToArray());
    }

    private static void AssertMatches(string filename, double[][] actual)
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", filename);
        var rows = File.ReadAllLines(path);
        var caseRow = Assert.Single(rows.Where(line => line.StartsWith("case,", StringComparison.Ordinal))).Split(',');
        Assert.Equal(0, int.Parse(caseRow[1], CultureInfo.InvariantCulture));
        Assert.Equal(0.5d, Number(caseRow[2]));
        Assert.Equal(1.5d, Number(caseRow[3]));
        Assert.Equal(actual.Length, int.Parse(caseRow[4], CultureInfo.InvariantCulture));

        var curves = rows.Where(line => line.StartsWith("curve,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(actual.Length, curves.Length);
        for (var segment = 0; segment < actual.Length; segment++)
        {
            Assert.Equal(segment, int.Parse(curves[segment][2], CultureInfo.InvariantCulture));
            var expected = curves[segment].Skip(3).Select(Number).ToArray();
            Assert.Equal(8, expected.Length);
            Assert.Equal(8, actual[segment].Length);
            for (var coordinate = 0; coordinate < expected.Length; coordinate++)
                Assert.True(Math.Abs(actual[segment][coordinate] - expected[coordinate]) <= CoordinateTolerance,
                    $"{filename} segment {segment} coordinate {coordinate}: C# {actual[segment][coordinate]:R}, Rust {expected[coordinate]:R}, tolerance {CoordinateTolerance:R}");
        }
    }

    private static double[] Points(V031.Curve<Coord2> curve)
    {
        var controls = curve.ControlPoints;
        return [curve.StartPoint.X, curve.StartPoint.Y, controls.Control1.X, controls.Control1.Y,
            controls.Control2.X, controls.Control2.Y, curve.EndPoint.X, curve.EndPoint.Y];
    }

    private static double[] Points(V080.Curve<Coord2> curve)
    {
        var controls = curve.ControlPoints;
        return [curve.StartPoint.X, curve.StartPoint.Y, controls.Control1.X, controls.Control1.Y,
            controls.Control2.X, controls.Control2.Y, curve.EndPoint.X, curve.EndPoint.Y];
    }

    private static V031.Curve<Coord2> Create031() => V031.Curve<Coord2>.FromPoints(
        new(Origin, -Origin), (new(Origin, -Origin + 16d), new(Origin + 16d, -Origin + 16d)),
        new(Origin + 16d, -Origin));

    private static V080.Curve<Coord2> Create080() => V080.Curve<Coord2>.FromPoints(
        new(Origin, -Origin), (new(Origin, -Origin + 16d), new(Origin + 16d, -Origin + 16d)),
        new(Origin + 16d, -Origin));

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
