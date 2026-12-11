using System.Globalization;
using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetVariantsStressV080Tests
{
    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustOnTransformedSInterval()
        => AssertOracleMatrix("offset-variants-stress-inputs-0.8.0.csv",
            "offset-variants-stress-0.8.0.csv", 2, 6);

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustOnZeroAndSignedOffsetBoundaries()
        => AssertOracleMatrix("offset-variant-boundary-inputs-0.8.0.csv",
            "offset-variant-boundary-0.8.0.csv", 4, 12);

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustOnNonfiniteOffsetsAndDegenerateCurves()
        => AssertOracleMatrix("offset-variant-nonfinite-inputs-0.8.0.csv",
            "offset-variant-nonfinite-0.8.0.csv", 6, 18);

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustOnNonfiniteControlCoordinates()
        => AssertOracleMatrix("offset-variant-nonfinite-control-inputs-0.8.0.csv",
            "offset-variant-nonfinite-controls-0.8.0.csv", 4, 12);

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustAtAnInteriorStationaryTangent()
        => AssertOracleMatrix("offset-variant-interior-stationary-inputs-0.8.0.csv",
            "offset-variant-interior-stationary-0.8.0.csv", 1, 3);

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustNearAnInteriorStationaryTangent()
    {
        var outputFixture = OperatingSystem.IsLinux()
            ? "offset-near-stationary-interior-0.8.0-linux.csv"
            : "offset-near-stationary-interior-0.8.0.csv";
        AssertOracleMatrix("offset-near-stationary-interior-inputs-0.8.0.csv",
            outputFixture, 11, 33);
    }

    [Fact]
    public void ScalingAndLmsVariantsMatchPinnedRustNearStationaryAcrossScaleRange()
        => AssertOracleMatrix("offset-near-stationary-scale-inputs-0.8.0.csv",
            "offset-near-stationary-scale-0.8.0.csv", 2, 6);
    private static void AssertOracleMatrix(string inputFile, string outputFile, int expectedInputCount,
        int expectedOutputCount)
    {
        var inputs = File.ReadLines(FixturePath(inputFile))
            .Select(ParseInput).ToArray();
        var expected = LoadExpected(outputFile);
        Assert.Equal(expectedInputCount, inputs.Length);
        Assert.Equal(expectedOutputCount, expected.Count);

        foreach (var input in inputs)
        {
            var source = V080.Curve<Coord2>.FromPoints(
                new(input.Points[0], input.Points[1]),
                (new(input.Points[2], input.Points[3]), new(input.Points[4], input.Points[5])),
                new(input.Points[6], input.Points[7]));
            var context = input.Name;
            var outputs = new Dictionary<string, IReadOnlyList<V080.Curve<Coord2>>?>
            {
                ["scaling"] = V080.CurveOffset.OffsetScaling(source, input.Initial, input.Final),
                ["sampling"] = V080.CurveOffset.OffsetLmsSampling(source,
                    t => (input.Final - input.Initial) * t + input.Initial,
                    _ => 0d, 16, input.Scale * 0.01d),
                ["subdivisions"] = V080.CurveOffset.OffsetLmsSubdivisions(source,
                    t => (input.Final - input.Initial) * t + input.Initial,
                    _ => 0d,
                    new V080.SubdivisionOffsetOptions().WithInitialSubdivisions(3)
                        .WithMinDistance(0.1d * input.Scale)
                        .WithMaxDistance(30d * input.Scale)
                        .WithMaxError(input.Scale))
            };

            foreach (var (method, actual) in outputs)
            {
                var oracle = expected[(input.Name, method)];
                Assert.Equal(oracle.Status == "some", actual is not null);
                if (actual is null) continue;
                Assert.Equal(oracle.Count, actual.Count);
                Assert.Equal(oracle.Count, oracle.Curves.Count);

                for (var index = 0; index < actual.Count; index++)
                {
                    var (start, controls, end) = actual[index].AllPoints();
                    var points = new[] { start.X, start.Y, controls.Control1.X, controls.Control1.Y,
                        controls.Control2.X, controls.Control2.Y, end.X, end.Y };
                    var expectedPoints = oracle.Curves[index];
                    Assert.Equal(index, expectedPoints.Index);
                    for (var coordinate = 0; coordinate < points.Length; coordinate++)
                    {
                        var rust = expectedPoints.Coordinates[coordinate];
                        if (double.IsNaN(rust))
                        {
                            Assert.True(double.IsNaN(points[coordinate]),
                                $"{context}/{method} curve {index}, coordinate {coordinate}: expected NaN, C# {points[coordinate]:R}");
                            continue;
                        }
                        if (double.IsInfinity(rust))
                        {
                            Assert.Equal(rust, points[coordinate]);
                            continue;
                        }
                        Assert.True(double.IsFinite(points[coordinate]),
                            $"{context}/{method} curve {index}, coordinate {coordinate}: C# returned non-finite {points[coordinate]:R}");
                        var ulp = Math.Abs(Math.BitIncrement(rust) - rust);
                        var tolerance = Math.Max(16d * ulp, input.Scale * 1e-8d);
                        Assert.True(Math.Abs(points[coordinate] - rust) <= tolerance,
                            $"{context}/{method} curve {index}, coordinate {coordinate}: C# {points[coordinate]:R}, Rust {rust:R}, tolerance {tolerance:R}");
                    }
                }
            }
        }
    }

    private static Input ParseInput(string line)
    {
        var fields = line.Split(',');
        if (fields.Length != 14) throw new FormatException($"Invalid offset stress input: {line}");
        double Number(int index) => double.Parse(fields[index], CultureInfo.InvariantCulture);
        return new Input(fields[0], Number(1), Number(4), Number(5),
            fields.Skip(6).Select((_, index) => Number(index + 6)).ToArray());
    }

    private static Dictionary<(string Case, string Method), ExpectedOutput> LoadExpected(string filename)
    {
        var result = new Dictionary<(string Case, string Method), ExpectedOutput>();
        foreach (var line in File.ReadLines(FixturePath(filename)))
        {
            var fields = line.Split(',');
            if (fields[0] == "result")
            {
                if (fields.Length != 5) throw new FormatException($"Invalid offset result row: {line}");
                result.Add((fields[1], fields[2]), new ExpectedOutput(fields[3],
                    int.Parse(fields[4], CultureInfo.InvariantCulture), []));
            }
            else if (fields[0] == "curve")
            {
                if (fields.Length != 12 || !result.TryGetValue((fields[1], fields[2]), out var output))
                    throw new FormatException($"Invalid offset curve row: {line}");
                output.Curves.Add(new OracleCurve(int.Parse(fields[3], CultureInfo.InvariantCulture),
                    fields.Skip(4).Select(ParseRustNumber).ToArray()));
            }
            else
            {
                throw new FormatException($"Unknown offset stress row: {line}");
            }
        }
        return result;
    }

    private static string FixturePath(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static double ParseRustNumber(string value) => value switch
    {
        "inf" => double.PositiveInfinity,
        "-inf" => double.NegativeInfinity,
        "NaN" => double.NaN,
        _ => double.Parse(value, CultureInfo.InvariantCulture)
    };

    private sealed record Input(string Name, double Scale, double Initial, double Final, double[] Points);
    private sealed record OracleCurve(int Index, double[] Coordinates);
    private sealed record ExpectedOutput(string Status, int Count, List<OracleCurve> Curves);
}
