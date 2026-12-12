using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetNormalIntersectionOracleV031Tests
{
    [Fact]
    public void SafeQuarterArcMatchesPinnedRustWhenEndpointNormalRaysIntersect()
    {
        var source = Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0.18d, -0.24d), new Coord2(0.62d, -0.24d)), new Coord2(0.8d, 0d));
        var expected = LoadFixture();
        var cases = new (string Name, double Initial, double Final)[]
        {
            ("constant", 2d, 2d),
            ("varying", 2d, 6d),
            ("crosses_zero", -2d, 3d)
        };

        Assert.Equal(cases.Length, expected.Count);
        foreach (var (name, initial, final) in cases)
        {
            var oracle = expected[name];
            var actual = CurveOffset.Offset(source, initial, final);
            Assert.Equal(oracle.Count, actual.Count);
            Assert.Equal(oracle.Curves.Count, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, oracle.Curves[index].Index);
                var actualPoints = AllPoints(actual[index]);
                for (var coordinate = 0; coordinate < actualPoints.Length; coordinate++)
                    Assert.InRange(Math.Abs(actualPoints[coordinate] - oracle.Curves[index].Points[coordinate]),
                        0d, 1e-6d);
            }
        }
    }

    private static Dictionary<string, OracleCase> LoadFixture()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-normal-intersection-0.3.1-windows.csv");
        var cases = new Dictionary<string, OracleCase>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
            {
                Assert.Equal(5, fields.Length);
                cases.Add(fields[1], new OracleCase(int.Parse(fields[4], CultureInfo.InvariantCulture)));
            }
            else if (fields[0] == "curve")
            {
                Assert.Equal(11, fields.Length);
                cases[fields[1]].Curves.Add(new OracleCurve(
                    int.Parse(fields[2], CultureInfo.InvariantCulture),
                    fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
            }
            else
            {
                throw new InvalidDataException($"Unknown normal-intersection offset fixture row: {line}");
            }
        }
        return cases;
    }

    private static double[] AllPoints(Curve<Coord2> curve)
        => [curve.StartPoint.X, curve.StartPoint.Y,
            curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
            curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
            curve.EndPoint.X, curve.EndPoint.Y];

    private sealed class OracleCase(int count)
    {
        public int Count { get; } = count;
        public List<OracleCurve> Curves { get; } = [];
    }

    private sealed record OracleCurve(int Index, double[] Points);
}
