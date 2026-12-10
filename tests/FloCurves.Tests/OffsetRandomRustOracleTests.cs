using FloCurves.Supplemental.V0_3_1.Bezier;
using System.Globalization;
using FloCurves.Geometry;
using V031 = FloCurves.V0_3_1.Bezier;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class OffsetRandomRustOracleTests
{
    [Fact]
    public void FeatureSplitOffsetMatches048Seeded031Curves()
    {
        var fixtures = LoadInputs();
        var expected = LoadRows031();
        Assert.Equal(64, fixtures.Length);
        foreach (var input in fixtures)
        {
            var actual = V031.CurveOffset.Offset(Create031(input.Points), input.Initial, input.Final);
            AssertCurves(actual.Select(curve => curve.AllPoints()).ToArray(), expected[input.Index], $"0.3.1 case {input.Index}");
        }
    }

    [Fact]
    public void SamplingAndScalingOffsetMatch048Seeded080Curves()
    {
        var fixtures = LoadInputs();
        var expected = LoadRows080();
        Assert.Equal(64, fixtures.Length);
        foreach (var input in fixtures)
        {
            var source = Create080(input.Points);
            AssertCurves(V080.CurveOffset.Offset(source, input.Initial, input.Final)
                .Select(curve => curve.AllPoints()).ToArray(), expected[(input.Index, "offset")], $"0.8.0 offset case {input.Index}");
            AssertCurves(V080.CurveOffset.OffsetScaling(source, input.Initial, input.Final)
                .Select(curve => curve.AllPoints()).ToArray(), expected[(input.Index, "scaling")], $"0.8.0 scaling case {input.Index}");
            AssertCurves(V080.CurveOffset.OffsetLmsSampling(source, t => (input.Final - input.Initial) * t + input.Initial,
                    _ => 0d, 16, 0.01d)!.Select(curve => curve.AllPoints()).ToArray(),
                expected[(input.Index, "sampling")], $"0.8.0 sampling case {input.Index}");
            AssertCurves(V080.CurveOffset.OffsetLmsSubdivisions(source, t => (input.Final - input.Initial) * t + input.Initial,
                    _ => 0d, new V080.SubdivisionOffsetOptions())!.Select(curve => curve.AllPoints()).ToArray(),
                expected[(input.Index, "subdivisions")], $"0.8.0 subdivisions case {input.Index}");
        }
    }

    private static InputRow[] LoadInputs()
    {
        var path = FixturePath("curve-offset-random-inputs.csv");
        return File.ReadLines(path).Select(line =>
        {
            var fields = line.Split(',');
            if (fields.Length != 11) throw new FormatException($"Invalid random offset input row: {line}");
            return new InputRow(int.Parse(fields[0], CultureInfo.InvariantCulture),
                fields.Skip(1).Take(8).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray(),
                double.Parse(fields[9], CultureInfo.InvariantCulture), double.Parse(fields[10], CultureInfo.InvariantCulture));
        }).ToArray();
    }

    private static Dictionary<int, OracleCurve[]> LoadRows031()
    {
        var path = FixturePath("curve-offset-random-0.3.1-windows.csv");
        return File.ReadLines(path).Select(line =>
        {
            var fields = line.Split(',');
            if (fields.Length != 10) throw new FormatException($"Invalid 0.3.1 random offset result row: {line}");
            return (Case: int.Parse(fields[0], CultureInfo.InvariantCulture),
                Curve: new OracleCurve(int.Parse(fields[1], CultureInfo.InvariantCulture),
                    fields.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
        }).GroupBy(row => row.Case).ToDictionary(group => group.Key,
            group => group.Select(row => row.Curve).OrderBy(curve => curve.Index).ToArray());
    }

    private static Dictionary<(int Case, string Method), OracleCurve[]> LoadRows080()
    {
        var path = FixturePath("curve-offset-random-0.8.0-windows.csv");
        return File.ReadLines(path).Select(line =>
        {
            var fields = line.Split(',');
            if (fields.Length != 11) throw new FormatException($"Invalid 0.8.0 random offset result row: {line}");
            return (Key: (Case: int.Parse(fields[0], CultureInfo.InvariantCulture), Method: fields[1]),
                Curve: new OracleCurve(int.Parse(fields[2], CultureInfo.InvariantCulture),
                    fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
        }).GroupBy(row => row.Key).ToDictionary(group => group.Key,
            group => group.Select(row => row.Curve).OrderBy(curve => curve.Index).ToArray());
    }
    private static void AssertCurves((Coord2 Start, (Coord2 Control1, Coord2 Control2) Controls, Coord2 End)[] actual,
        OracleCurve[] expected, string context)
    {
        Assert.True(actual.Length == expected.Length, $"{context}: expected {expected.Length} segments, got {actual.Length}");
        for (var segment = 0; segment < actual.Length; segment++)
        {
            var points = new[] { actual[segment].Start, actual[segment].Controls.Control1,
                actual[segment].Controls.Control2, actual[segment].End }
                .SelectMany(point => new[] { point.X, point.Y }).ToArray();
            Assert.Equal(8, expected[segment].Points.Length);
            for (var coordinate = 0; coordinate < points.Length; coordinate++)
            {
                var expectedValue = expected[segment].Points[coordinate];
                if (double.IsNaN(expectedValue)) Assert.True(double.IsNaN(points[coordinate]), $"{context} segment {segment} coordinate {coordinate}: expected NaN");
                else if (double.IsInfinity(expectedValue)) Assert.Equal(expectedValue, points[coordinate]);
                else Assert.True(Math.Abs(points[coordinate] - expectedValue) <= 1e-6d,
                    $"{context} segment {segment} coordinate {coordinate}: actual {points[coordinate]:R}, Rust {expectedValue:R}");
            }
        }
    }

    private static V031.Curve<Coord2> Create031(double[] p) => V031.Curve<Coord2>.FromPoints(new(p[0], p[1]),
        (new(p[2], p[3]), new(p[4], p[5])), new(p[6], p[7]));
    private static V080.Curve<Coord2> Create080(double[] p) => V080.Curve<Coord2>.FromPoints(new(p[0], p[1]),
        (new(p[2], p[3]), new(p[4], p[5])), new(p[6], p[7]));
    private static string FixturePath(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private sealed record InputRow(int Index, double[] Points, double Initial, double Final);
    private sealed record OracleCurve(int Index, double[] Points);
}
