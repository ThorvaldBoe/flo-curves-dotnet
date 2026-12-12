using System.Globalization;
using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetTangentOracleV080Tests
{
    [Fact]
    public void LmsOffsetVariantsMatchPinnedRustWithVaryingNormalAndTangentCallbacks()
    {
        var curve = V080.Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, -10d)), new Coord2(10d, 0d));
        var expected = LoadFixture();
        var actual = new Dictionary<string, IReadOnlyList<V080.Curve<Coord2>>?>
        {
            ["sampling"] = V080.CurveOffset.OffsetLmsSampling(curve,
                t => 1d + 2d * t, t => -2d + 4d * t, 32, 0.1d),
            ["subdivisions"] = V080.CurveOffset.OffsetLmsSubdivisions(curve,
                t => 1d + 2d * t, t => -2d + 4d * t,
                new V080.SubdivisionOffsetOptions())
        };

        Assert.Equal(new[] { "sampling", "subdivisions" }, actual.Keys.Order());
        foreach (var (variant, outputs) in actual)
        {
            var oracle = expected[variant];
            Assert.Equal(oracle.Count, outputs?.Count);
            Assert.NotNull(outputs);
            for (var index = 0; index < oracle.Curves.Count; index++)
            {
                var actualPoints = AllPoints(outputs![index]);
                Assert.Equal(index, oracle.Curves[index].Index);
                for (var coordinate = 0; coordinate < actualPoints.Length; coordinate++)
                    Assert.InRange(Math.Abs(actualPoints[coordinate] - oracle.Curves[index].Points[coordinate]),
                        0d, 1e-7d);
            }
        }
    }

    [Fact]
    public void LmsOffsetVariantsInvokeCallbacksInPinnedRustOrderAndParameterSequence()
    {
        var curve = V080.Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, -10d)), new Coord2(10d, 0d));
        var fixture = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-callback-trace-0.8.0.csv");
        var expected = File.ReadLines(fixture).Skip(1).ToArray();
        var actual = new List<string>();
        var method = "sampling";

        double Normal(double t)
        {
            var bits = BitConverter.DoubleToUInt64Bits(t).ToString("x16", CultureInfo.InvariantCulture);
            actual.Add(method + ",n," + bits);
            return 0.5d + 6d * t * (1d - t);
        }

        double Tangent(double t)
        {
            var bits = BitConverter.DoubleToUInt64Bits(t).ToString("x16", CultureInfo.InvariantCulture);
            actual.Add(method + ",t," + bits);
            return 3d * Math.Sin(2d * Math.PI * t) + 1.5d * Math.Sin(6d * Math.PI * t);
        }

        _ = V080.CurveOffset.OffsetLmsSampling(curve, Normal, Tangent, 48, 0.1d);
        method = "subdivisions";
        var options = new V080.SubdivisionOffsetOptions().WithMaxDistance(10d).WithMaxError(0.25d);
        _ = V080.CurveOffset.OffsetLmsSubdivisions(curve, Normal, Tangent, options);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void LmsOffsetVariantsMatchPinnedRustWithNonlinearSignChangingCallbacks()
    {
        var curve = V080.Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, -10d)), new Coord2(10d, 0d));
        var expected = LoadFixture("offset-nonlinear-callbacks-0.8.0.csv");
        var normalOffset = (double t) => 0.5d + 6d * t * (1d - t);
        var tangentOffset = (double t) => 3d * Math.Sin(2d * Math.PI * t) + 1.5d * Math.Sin(6d * Math.PI * t);
        var options = new V080.SubdivisionOffsetOptions().WithMaxDistance(10d).WithMaxError(0.25d);
        var actual = new Dictionary<string, IReadOnlyList<V080.Curve<Coord2>>?>
        {
            ["sampling"] = V080.CurveOffset.OffsetLmsSampling(curve, normalOffset, tangentOffset, 48, 0.1d),
            ["subdivisions"] = V080.CurveOffset.OffsetLmsSubdivisions(curve, normalOffset, tangentOffset, options)
        };

        foreach (var (variant, outputs) in actual)
        {
            var oracle = expected[variant];
            Assert.Equal(oracle.Count, outputs?.Count);
            Assert.NotNull(outputs);
            for (var index = 0; index < oracle.Curves.Count; index++)
            {
                var points = AllPoints(outputs![index]);
                Assert.Equal(index, oracle.Curves[index].Index);
                for (var coordinate = 0; coordinate < points.Length; coordinate++)
                    Assert.InRange(Math.Abs(points[coordinate] - oracle.Curves[index].Points[coordinate]), 0d, 1e-7d);
            }
        }
    }

    [Fact]
    public void LmsOffsetVariantsMatchPinnedRustAcrossRepeatedNormalOffsetSignChanges()
    {
        var curve = V080.Curve<Coord2>.FromPoints(new Coord2(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, -10d)), new Coord2(10d, 0d));
        var expected = LoadFixture("offset-repeated-normal-sign-changes-0.8.0.csv");
        var normalOffset = (double t) => 4d * Math.Cos(4d * Math.PI * t);
        var tangentOffset = (double t) => 2d * Math.Sin(2d * Math.PI * t);
        var options = new V080.SubdivisionOffsetOptions().WithMaxDistance(12d).WithMaxError(0.2d);
        var actual = new Dictionary<string, IReadOnlyList<V080.Curve<Coord2>>?>
        {
            ["sampling"] = V080.CurveOffset.OffsetLmsSampling(curve, normalOffset, tangentOffset, 64, 0.1d),
            ["subdivisions"] = V080.CurveOffset.OffsetLmsSubdivisions(curve, normalOffset, tangentOffset, options)
        };

        foreach (var (variant, outputs) in actual)
        {
            var oracle = expected[variant];
            Assert.Equal(oracle.Count, outputs?.Count);
            Assert.NotNull(outputs);
            for (var index = 0; index < oracle.Curves.Count; index++)
            {
                var points = AllPoints(outputs![index]);
                Assert.Equal(index, oracle.Curves[index].Index);
                for (var coordinate = 0; coordinate < points.Length; coordinate++)
                    Assert.InRange(Math.Abs(points[coordinate] - oracle.Curves[index].Points[coordinate]), 0d, 1e-7d);
            }
        }
    }

    private static Dictionary<string, OracleResult> LoadFixture(string filename = "offset-tangent-callbacks-0.8.0.csv")
    {
        var fixtureDirectory = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var path = System.IO.Path.Combine(fixtureDirectory, filename);
        var linuxPath = System.IO.Path.Combine(fixtureDirectory,
            System.IO.Path.GetFileNameWithoutExtension(filename) + "-linux.csv");
        if (OperatingSystem.IsLinux() && File.Exists(linuxPath))
            path = linuxPath;
        var results = new Dictionary<string, OracleResult>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(',');
            if (fields[0] == "result")
            {
                Assert.Equal(4, fields.Length);
                Assert.Equal("some", fields[2]);
                results.Add(fields[1], new OracleResult(int.Parse(fields[3], CultureInfo.InvariantCulture)));
            }
            else if (fields[0] == "curve")
            {
                Assert.Equal(11, fields.Length);
                var variant = results[fields[1]];
                variant.Curves.Add(new OracleCurve(int.Parse(fields[2], CultureInfo.InvariantCulture),
                    fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray()));
            }
            else
            {
                throw new InvalidDataException($"Unknown tangent-offset fixture row: {line}");
            }
        }
        return results;
    }

    private static double[] AllPoints(V080.Curve<Coord2> curve)
    {
        var (start, controls, end) = curve.AllPoints();
        return [start.X, start.Y, controls.Control1.X, controls.Control1.Y,
            controls.Control2.X, controls.Control2.Y, end.X, end.Y];
    }

    private sealed class OracleResult(int count)
    {
        public int Count { get; } = count;
        public List<OracleCurve> Curves { get; } = [];
    }

    private sealed record OracleCurve(int Index, double[] Points);
}
