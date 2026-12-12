using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public sealed class OffsetSubdivisionDistanceThresholdV080Tests
{
    [Fact]
    public void MaxDistanceUsesStrictGreaterThanAtAdjacentFloatingPointValues()
    {
        var rows = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-subdivision-distance-threshold-0.8.0.csv"))
            .Select(line => line.Split(',')).ToArray();
        var thresholdRow = Assert.Single(rows.Where(row => row[0] == "threshold"));
        var threshold = Parse(thresholdRow[1]);
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d));
        var cases = new[]
        {
            (Name: "nextafter-below", MaxDistance: Math.BitDecrement(threshold)),
            (Name: "equal", MaxDistance: threshold),
            (Name: "nextafter-above", MaxDistance: Math.BitIncrement(threshold))
        };

        foreach (var item in cases)
        {
            var options = new SubdivisionOffsetOptions()
                .WithInitialSubdivisions(0)
                .WithMinDistance(0d)
                .WithMaxDistance(item.MaxDistance)
                .WithMaxError(1000d);
            var actual = CurveOffset.OffsetLmsSubdivisions(curve, _ => 0d, _ => 0d, options);
            Assert.NotNull(actual);

            var resultRow = Assert.Single(rows.Where(row => row[0] == "result" && row[1] == item.Name));
            Assert.Equal(int.Parse(resultRow[2], CultureInfo.InvariantCulture), actual!.Count);
            var expected = rows.Where(row => row[0] == "curve" && row[1] == item.Name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(actual.Count, expected.Length);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
                var points = new[]
                {
                    actual[index].StartPoint.X, actual[index].StartPoint.Y,
                    actual[index].ControlPoints.Control1.X, actual[index].ControlPoints.Control1.Y,
                    actual[index].ControlPoints.Control2.X, actual[index].ControlPoints.Control2.Y,
                    actual[index].EndPoint.X, actual[index].EndPoint.Y
                };
                for (var coordinate = 0; coordinate < points.Length; coordinate++)
                {
                    var rust = Parse(expected[index][coordinate + 3]);
                    Assert.True(Math.Abs(rust - points[coordinate]) <= 1e-10d,
                        $"{item.Name}, curve {index}, coordinate {coordinate}: Rust={rust:R}, C#={points[coordinate]:R}");
                }
            }
        }
    }

    [Fact]
    public void MinDistanceAndMaxErrorUseStrictGreaterThanAtAdjacentValues()
    {
        var rows = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-subdivision-min-error-threshold-0.8.0.csv"))
            .Select(line => line.Split(',')).ToArray();
        var minDistance = Parse(Assert.Single(rows.Where(row => row[0] == "threshold" && row[1] == "min-distance"))[2]);
        var maxError = Parse(Assert.Single(rows.Where(row => row[0] == "threshold" && row[1] == "max-error"))[2]);
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d));
        var cases = new[]
        {
            (Name: "min-below", MinDistance: Math.BitDecrement(minDistance), MaxError: 1d),
            (Name: "min-equal", MinDistance: minDistance, MaxError: 1d),
            (Name: "min-above", MinDistance: Math.BitIncrement(minDistance), MaxError: 1d),
            (Name: "error-below", MinDistance: 0d, MaxError: Math.BitDecrement(maxError)),
            (Name: "error-equal", MinDistance: 0d, MaxError: maxError),
            (Name: "error-above", MinDistance: 0d, MaxError: Math.BitIncrement(maxError))
        };

        foreach (var item in cases)
        {
            var options = new SubdivisionOffsetOptions()
                .WithInitialSubdivisions(0)
                .WithMinDistance(item.MinDistance)
                .WithMaxDistance(100d)
                .WithMaxError(item.MaxError);
            var actual = CurveOffset.OffsetLmsSubdivisions(curve, _ => 0d, _ => 0d, options);
            Assert.NotNull(actual);

            var resultRow = Assert.Single(rows.Where(row => row[0] == "result" && row[1] == item.Name));
            Assert.Equal(int.Parse(resultRow[2], CultureInfo.InvariantCulture), actual!.Count);
            var expected = rows.Where(row => row[0] == "curve" && row[1] == item.Name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(actual.Count, expected.Length);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
                var points = new[]
                {
                    actual[index].StartPoint.X, actual[index].StartPoint.Y,
                    actual[index].ControlPoints.Control1.X, actual[index].ControlPoints.Control1.Y,
                    actual[index].ControlPoints.Control2.X, actual[index].ControlPoints.Control2.Y,
                    actual[index].EndPoint.X, actual[index].EndPoint.Y
                };
                for (var coordinate = 0; coordinate < points.Length; coordinate++)
                {
                    var rust = Parse(expected[index][coordinate + 3]);
                    Assert.True(Math.Abs(rust - points[coordinate]) <= 1e-10d,
                        $"{item.Name}, curve {index}, coordinate {coordinate}: Rust={rust:R}, C#={points[coordinate]:R}");
                }
            }
        }
    }

    [Fact]
    public void InitialSubdivisionCountsMatchPinnedRustOutputs()
    {
        var rows = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-subdivision-initial-samples-0.8.0.csv"))
            .Select(line => line.Split(',')).ToArray();
        var curve = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d));

        for (nuint initialSubdivisions = 0; initialSubdivisions <= 4; initialSubdivisions++)
        {
            var name = $"initial-{initialSubdivisions}";
            var options = new SubdivisionOffsetOptions()
                .WithInitialSubdivisions(initialSubdivisions)
                .WithMinDistance(1000d)
                .WithMaxDistance(1000d)
                .WithMaxError(1000d);
            var actual = CurveOffset.OffsetLmsSubdivisions(curve, t => 2d * t, _ => 0d, options);
            Assert.NotNull(actual);

            var resultRow = Assert.Single(rows.Where(row => row[0] == "result" && row[1] == name));
            Assert.Equal(int.Parse(resultRow[2], CultureInfo.InvariantCulture), actual!.Count);
            var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(actual.Count, expected.Length);
            for (var index = 0; index < actual.Count; index++)
            {
                Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
                var points = new[]
                {
                    actual[index].StartPoint.X, actual[index].StartPoint.Y,
                    actual[index].ControlPoints.Control1.X, actual[index].ControlPoints.Control1.Y,
                    actual[index].ControlPoints.Control2.X, actual[index].ControlPoints.Control2.Y,
                    actual[index].EndPoint.X, actual[index].EndPoint.Y
                };
                for (var coordinate = 0; coordinate < points.Length; coordinate++)
                {
                    var rust = Parse(expected[index][coordinate + 3]);
                    Assert.True(Math.Abs(rust - points[coordinate]) <= 1e-10d,
                        $"{name}, curve {index}, coordinate {coordinate}: Rust={rust:R}, C#={points[coordinate]:R}");
                }
            }
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
