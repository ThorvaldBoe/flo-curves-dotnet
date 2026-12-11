using System.Globalization;
using FloCurves.Geometry;
using FloCurves.Supplemental.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class OffsetEdgeInputsRustOracleV031Tests
{
    [Fact]
    public void DegenerateAndNonFiniteOffsetInputsMatchPinnedRustOutputs()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "offset-edge-0.3.1-windows.csv"));
        var expected = fixture.Select(Parse).GroupBy(row => row.Name)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());
        var line = Curve<Coord2>.FromPoints(new(0d, 0d), (new(3d, 0d), new(7d, 0d)), new(10d, 0d));
        var point = Curve<Coord2>.FromPoints(new(1d, 2d), (new(1d, 2d), new(1d, 2d)), new(1d, 2d));
        var cases = new (string Name, Curve<Coord2> Curve, double Initial, double Final)[]
        {
            ("line_zero", line, 0d, 0d),
            ("line_negative", line, -3d, -17d),
            ("line_nan_initial", line, double.NaN, 17d),
            ("line_nan_final", line, 3d, double.NaN),
            ("line_pos_inf_initial", line, double.PositiveInfinity, 17d),
            ("line_pos_inf_final", line, 3d, double.PositiveInfinity),
            ("line_neg_inf_initial", line, double.NegativeInfinity, 17d),
            ("line_neg_inf_final", line, 3d, double.NegativeInfinity),
            ("point_zero", point, 0d, 0d)
        };

        Assert.Equal(cases.Length, expected.Count);
        foreach (var (name, source, initial, final) in cases)
        {
            Assert.True(expected.TryGetValue(name, out var rows), $"Missing Rust oracle case {name}");
            var actual = CurveOffset.Offset(source, initial, final);
            Assert.Equal(rows.Length, actual.Count);
            for (var segment = 0; segment < actual.Count; segment++)
            {
                Assert.Equal(segment, rows[segment].Segment);
                var points = actual[segment].AllPoints();
                var actualCoordinates = new[]
                {
                    points.Start.X, points.Start.Y,
                    points.Controls.Control1.X, points.Controls.Control1.Y,
                    points.Controls.Control2.X, points.Controls.Control2.Y,
                    points.End.X, points.End.Y
                };
                Assert.Equal(8, rows[segment].Coordinates.Length);
                for (var coordinate = 0; coordinate < actualCoordinates.Length; coordinate++)
                    AssertCoordinate(name, segment, coordinate, actualCoordinates[coordinate], rows[segment].Coordinates[coordinate]);
            }
        }
    }

    [Fact]
    public void NearStationaryEndpointTangentsMatchPinnedRustOutputs()
    {
        var expected = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-near-stationary-tangents-0.3.1.csv"))
            .Select(Parse).GroupBy(row => row.Name)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());
        var cases = new (string Name, Curve<Coord2> Curve, double Initial, double Final)[]
        {
            ("near_zero_start_tangent",
                Curve<Coord2>.FromPoints(new(0d, 0d), (new(1e-9d, 0d), new(4d, 2d)), new(5d, 0d)),
                0.25d, 1.5d),
            ("near_zero_end_tangent",
                Curve<Coord2>.FromPoints(new(0d, 0d), (new(1d, 2d), new(5d - 1e-9d, 0d)), new(5d, 0d)),
                1.5d, 0.25d)
        };

        Assert.Equal(cases.Length, expected.Count);
        foreach (var (name, source, initial, final) in cases)
        {
            Assert.True(expected.TryGetValue(name, out var rows), $"Missing Rust oracle case {name}");
            var actual = CurveOffset.Offset(source, initial, final);
            Assert.Equal(rows.Length, actual.Count);
            for (var segment = 0; segment < actual.Count; segment++)
            {
                Assert.Equal(segment, rows[segment].Segment);
                var points = actual[segment].AllPoints();
                var actualCoordinates = new[]
                {
                    points.Start.X, points.Start.Y,
                    points.Controls.Control1.X, points.Controls.Control1.Y,
                    points.Controls.Control2.X, points.Controls.Control2.Y,
                    points.End.X, points.End.Y
                };
                for (var coordinate = 0; coordinate < actualCoordinates.Length; coordinate++)
                    AssertCoordinate(name, segment, coordinate, actualCoordinates[coordinate], rows[segment].Coordinates[coordinate]);
            }
        }
    }

    [Fact]
    public void InteriorStationaryTangentMatchesPinnedRustOutput()
    {
        var expected = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-stationary-tangent-0.3.1.csv"))
            .Select(Parse).ToArray();
        var source = Curve<Coord2>.FromPoints(new(0d, 0d),
            (new(1d, 0d), new(0d, 0d)), new(1d, 0d));

        var actual = CurveOffset.Offset(source, 0.25d, 1.5d);
        Assert.Equal(expected.Length, actual.Count);
        for (var segment = 0; segment < actual.Count; segment++)
        {
            Assert.Equal(segment, expected[segment].Segment);
            var points = actual[segment].AllPoints();
            var coordinates = new[]
            {
                points.Start.X, points.Start.Y,
                points.Controls.Control1.X, points.Controls.Control1.Y,
                points.Controls.Control2.X, points.Controls.Control2.Y,
                points.End.X, points.End.Y
            };
            for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                AssertCoordinate("interior_stationary_tangent", segment, coordinate,
                    coordinates[coordinate], expected[segment].Coordinates[coordinate]);
        }
    }

    [Fact]
    public void NearStationaryInteriorTangentsMatchPinnedRustOutputs()
    {
        var expected = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-near-stationary-interior-0.3.1.csv"))
            .Select(Parse).GroupBy(row => row.Name)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());
        var cases = new (string Name, double Epsilon, double Initial, double Final)[]
        {
            ("near_stationary_1e-3", 1e-3d, 0.25d, 1.5d),
            ("near_stationary_1e-6", 1e-6d, 0.25d, 1.5d),
            ("near_stationary_1e-9", 1e-9d, 0.25d, 1.5d),
            ("near_stationary_1e-10", 1e-10d, 0.25d, 1.5d),
            ("near_stationary_1e-12", 1e-12d, 0.25d, 1.5d),
            ("near_stationary_1e-14", 1e-14d, 0.25d, 1.5d),
            ("near_stationary_1e-15", 1e-15d, 0.25d, 1.5d),
            ("near_stationary_2p220446049250313e-16", 2.220446049250313e-16d, 0.25d, 1.5d),
            ("signed_reverse_1e-9", 1e-9d, 1.5d, -0.25d),
            ("signed_crossing_1e-12", 1e-12d, -0.25d, 1.5d),
            ("signed_negative_ulp", 2.220446049250313e-16d, -1.5d, -0.25d)
        };

        Assert.Equal(cases.Length, expected.Count);
        foreach (var (name, epsilon, initial, finalOffset) in cases)
        {
            Assert.True(expected.TryGetValue(name, out var rows), $"Missing Rust oracle case {name}");
            var source = Curve<Coord2>.FromPoints(new(0d, 0d),
                (new(1d, 0d), new(0d, epsilon)), new(1d, 0d));
            var actual = CurveOffset.Offset(source, initial, finalOffset);
            Assert.Equal(rows.Length, actual.Count);
            for (var segment = 0; segment < actual.Count; segment++)
            {
                Assert.Equal(segment, rows[segment].Segment);
                var points = actual[segment].AllPoints();
                var coordinates = new[]
                {
                    points.Start.X, points.Start.Y,
                    points.Controls.Control1.X, points.Controls.Control1.Y,
                    points.Controls.Control2.X, points.Controls.Control2.Y,
                    points.End.X, points.End.Y
                };
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    AssertCoordinate(name, segment, coordinate, coordinates[coordinate], rows[segment].Coordinates[coordinate]);
            }
        }
    }

    [Fact]
    public void NearStationaryInteriorTangentsMatchPinnedRustAcrossScaleRange()
    {
        var expected = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "offset-near-stationary-scale-0.3.1.csv"))
            .Select(Parse).GroupBy(row => row.Name)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.Segment).ToArray());
        var cases = new (string Name, double Scale, double EpsilonRatio)[]
        {
            ("near_stationary_scale_1e-150", 1e-150d, 1e-12d),
            ("near_stationary_scale_1e150", 1e150d, 1e-12d)
        };

        Assert.Equal(cases.Length, expected.Count);
        foreach (var (name, scale, epsilonRatio) in cases)
        {
            Assert.True(expected.TryGetValue(name, out var rows), $"Missing Rust oracle case {name}");
            var epsilon = scale * epsilonRatio;
            var source = Curve<Coord2>.FromPoints(new(0d, 0d),
                (new(scale, 0d), new(0d, epsilon)), new(scale, 0d));
            var actual = CurveOffset.Offset(source, 0.25d * scale, 1.5d * scale);
            Assert.Equal(rows.Length, actual.Count);
            for (var segment = 0; segment < actual.Count; segment++)
            {
                Assert.Equal(segment, rows[segment].Segment);
                var points = actual[segment].AllPoints();
                var coordinates = new[]
                {
                    points.Start.X, points.Start.Y,
                    points.Controls.Control1.X, points.Controls.Control1.Y,
                    points.Controls.Control2.X, points.Controls.Control2.Y,
                    points.End.X, points.End.Y
                };
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    AssertScaleCoordinate(name, segment, coordinate, coordinates[coordinate],
                        rows[segment].Coordinates[coordinate], scale);
            }
        }
    }

    private static void AssertScaleCoordinate(string name, int segment, int coordinate,
        double actual, double expected, double scale)
    {
        if (double.IsNaN(expected))
            Assert.True(double.IsNaN(actual), $"{name}, segment {segment}, coordinate {coordinate}: expected NaN, got {actual:R}");
        else if (double.IsInfinity(expected))
            Assert.Equal(expected, actual);
        else
        {
            var ulp = Math.Abs(Math.BitIncrement(expected) - expected);
            var tolerance = Math.Max(16d * ulp, scale * 1e-8d);
            Assert.True(double.IsFinite(actual) && Math.Abs(actual - expected) <= tolerance,
                $"{name}, segment {segment}, coordinate {coordinate}: C# {actual:R}, Rust {expected:R}, tolerance {tolerance:R}");
        }
    }
    private static void AssertCoordinate(string name, int segment, int coordinate, double actual, double expected)
    {
        if (double.IsNaN(expected))
            Assert.True(double.IsNaN(actual), $"{name}, segment {segment}, coordinate {coordinate}: expected NaN, got {actual:R}");
        else if (double.IsInfinity(expected))
            Assert.Equal(expected, actual);
        else
            Assert.True(Math.Abs(actual - expected) <= 1e-6d,
                $"{name}, segment {segment}, coordinate {coordinate}: C# {actual:R}, Rust {expected:R}");
    }

    private static OracleRow Parse(string line)
    {
        var fields = line.Split(',');
        if (fields.Length != 10) throw new FormatException($"Invalid 0.3.1 offset edge oracle row: {line}");
        return new OracleRow(fields[0], int.Parse(fields[1], CultureInfo.InvariantCulture),
            fields.Skip(2).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray());
    }

    private sealed record OracleRow(string Name, int Segment, double[] Coordinates);
}
