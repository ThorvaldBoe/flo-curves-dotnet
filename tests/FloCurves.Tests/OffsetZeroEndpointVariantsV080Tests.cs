using System.Globalization;
using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetZeroEndpointVariantsV080Tests
{
    [Fact]
    public void AllOffsetVariantsMatchPinnedRustForExactlyZeroEndpointTangents()
    {
        var expected = ReadFixture();
        foreach (var (name, curve) in new[]
        {
            ("zero_start_tangent", V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(0d, 0d), new(1d, 1d)), new(2d, 0d))),
            ("zero_end_tangent", V080.Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 1d), new(2d, 0d)), new(2d, 0d)))
        })
        {
            var actual = new Dictionary<string, IReadOnlyList<V080.Curve<Coord2>>?>
            {
                ["scaling"] = V080.CurveOffset.OffsetScaling(curve, 0.25d, 1.5d),
                ["sampling"] = V080.CurveOffset.OffsetLmsSampling(curve, t => 0.25d + 1.25d * t, _ => 0d, 16, 0.01d),
                ["subdivisions"] = V080.CurveOffset.OffsetLmsSubdivisions(curve, t => 0.25d + 1.25d * t, _ => 0d,
                    new V080.SubdivisionOffsetOptions())
            };

            foreach (var (method, output) in actual)
            {
                var oracle = expected[(name, method)];
                Assert.NotNull(output);
                Assert.Equal(oracle.Length, output!.Count);
                for (var index = 0; index < output.Count; index++)
                {
                    var actualPoints = Points(output[index]);
                    Assert.Equal(8, oracle[index].Length);
                    for (var coordinate = 0; coordinate < 8; coordinate++)
                    {
                        var rust = oracle[index][coordinate];
                        var tolerance = Math.Max(16d * Math.Abs(Math.BitIncrement(rust) - rust), 1e-8d);
                        Assert.True(Math.Abs(actualPoints[coordinate] - rust) <= tolerance,
                            $"{name}/{method}, segment {index}, coordinate {coordinate}: C# {actualPoints[coordinate]:R}, Rust {rust:R}, tolerance {tolerance:R}.");
                    }
                }
            }
        }
    }

    private static Dictionary<(string Case, string Method), double[][]> ReadFixture()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "offset-zero-endpoint-variants-0.8.0.csv");
        var counts = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "result")
            .ToDictionary(fields => (fields[1], fields[2]), fields =>
            {
                Assert.Equal("some", fields[3]);
                return int.Parse(fields[4], CultureInfo.InvariantCulture);
            });
        var curves = File.ReadLines(path).Select(line => line.Split(',')).Where(fields => fields[0] == "curve")
            .GroupBy(fields => (fields[1], fields[2]))
            .ToDictionary(group => group.Key, group => group.Select(fields =>
            {
                Assert.Equal(12, fields.Length);
                return (Index: int.Parse(fields[3], CultureInfo.InvariantCulture),
                    Points: fields.Skip(4).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
            }).OrderBy(item => item.Index).ToArray());
        var result = counts.ToDictionary(pair => pair.Key, pair => curves[pair.Key].Select((item, index) =>
        {
            Assert.Equal(index, item.Index);
            return item.Points;
        }).ToArray());
        foreach (var (key, outputs) in result) Assert.Equal(counts[key], outputs.Length);
        Assert.Equal(6, result.Count);
        return result;
    }

    private static double[] Points(V080.Curve<Coord2> curve)
    {
        var (start, controls, end) = curve.AllPoints();
        return [start.X, start.Y, controls.Control1.X, controls.Control1.Y,
            controls.Control2.X, controls.Control2.Y, end.X, end.Y];
    }
}
