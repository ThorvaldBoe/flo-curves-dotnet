using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class OffsetRepeatedCuspStressV031Tests
{
    [Fact]
    public void RepeatedCuspOffsetMatchesPinnedRustAcrossScalesAndTranslations()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-repeated-cusp-stress-0.3.1.csv"));
        var cases = new Dictionary<string, OracleCase>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
                cases.Add(fields[1], new OracleCase(int.Parse(fields[2], CultureInfo.InvariantCulture)));
            else if (fields[0] == "curve")
                cases[fields[1]].Curves.Add((int.Parse(fields[2], CultureInfo.InvariantCulture),
                    fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
        }

        Assert.Equal(4, cases.Count);
        foreach (var (name, scale, tx, ty) in new[]
        {
            ("tiny_repeated_cusp", 1e-6d, 0d, 0d),
            ("large_repeated_cusp", 1e6d, 0d, 0d),
            ("translated_repeated_cusp", 10d, 1e9d, -1e9d),
            ("translated_large_repeated_cusp", 1e6d, 1e12d, -1e12d)
        })
        {
            var source = Curve<Coord2>.FromPoints(new(tx, ty),
                (new(tx + scale, ty), new(tx + scale, ty)), new(tx, ty));
            var actual = CurveOffset.Offset(source, 3d * scale, 17d * scale);
            var expected = cases[name];
            Assert.Equal(expected.Count, actual.Count);
            Assert.Equal(expected.Count, expected.Curves.Count);
            for (var segment = 0; segment < actual.Count; segment++)
            {
                var curve = actual[segment];
                var actualPoints = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                var (expectedSegment, expectedPoints) = expected.Curves[segment];
                Assert.Equal(segment, expectedSegment);
                Assert.Equal(8, expectedPoints.Length);
                for (var coordinate = 0; coordinate < actualPoints.Length; coordinate++)
                    Assert.True(Math.Abs(actualPoints[coordinate] - expectedPoints[coordinate]) <= 1e-6d,
                        $"{name}, segment {segment}, coordinate {coordinate}: C# {actualPoints[coordinate]:R}, Rust {expectedPoints[coordinate]:R}");
            }
        }
    }

    private sealed class OracleCase(int count)
    {
        public int Count { get; } = count;
        public List<(int Segment, double[] Points)> Curves { get; } = [];
    }
}
