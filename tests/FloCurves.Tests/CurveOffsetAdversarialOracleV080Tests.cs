using System.Globalization;
using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveOffsetAdversarialOracleV080Tests
{
    [Fact]
    public void OffsetMatchesPinnedRustStressScaleAndTranslationCases()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "offset-adversarial-0.8.0.csv");
        var expected = new Dictionary<int, (double Initial, double Final, V080.Curve<Coord2>[] Curves)>();
        int? currentCase = null;
        var curves = new List<V080.Curve<Coord2>>();
        double initial = 0d;
        double final = 0d;
        var expectedCurveCount = 0;

        void StoreCase()
        {
            if (currentCase is not { } id) return;
            Assert.Equal(expectedCurveCount, curves.Count);
            expected.Add(id, (initial, final, curves.ToArray()));
            curves.Clear();
        }

        foreach (var line in File.ReadLines(fixturePath))
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
            {
                StoreCase();
                Assert.Equal(5, fields.Length);
                currentCase = int.Parse(fields[1], CultureInfo.InvariantCulture);
                initial = double.Parse(fields[2], CultureInfo.InvariantCulture);
                final = double.Parse(fields[3], CultureInfo.InvariantCulture);
                expectedCurveCount = int.Parse(fields[4], CultureInfo.InvariantCulture);
            }
            else
            {
                Assert.Equal("curve", fields[0]);
                Assert.Equal(11, fields.Length);
                var id = int.Parse(fields[1], CultureInfo.InvariantCulture);
                Assert.Equal(currentCase, id);
                var coordinates = fields.Skip(3).Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                curves.Add(V080.Curve<Coord2>.FromPoints(new(coordinates[0], coordinates[1]),
                    (new(coordinates[2], coordinates[3]), new(coordinates[4], coordinates[5])),
                    new(coordinates[6], coordinates[7])));
            }
        }
        StoreCase();

        Assert.Equal(6, expected.Count);
        foreach (var pair in expected.OrderBy(pair => pair.Key))
        {
            var (source, initialOffset, finalOffset, tolerance) = Input(pair.Key);
            Assert.Equal(initialOffset, pair.Value.Initial);
            Assert.Equal(finalOffset, pair.Value.Final);
            var actual = V080.CurveOffset.Offset(source, initialOffset, finalOffset);
            Assert.Equal(pair.Value.Curves.Length, actual.Count);

            for (var segment = 0; segment < actual.Count; segment++)
            {
                var (actualStart, actualControls, actualEnd) = actual[segment].AllPoints();
                var actualPoints = new[] { actualStart, actualControls.Control1, actualControls.Control2, actualEnd };
                var (expectedStart, expectedControls, expectedEnd) = pair.Value.Curves[segment].AllPoints();
                var expectedPoints = new[] { expectedStart, expectedControls.Control1, expectedControls.Control2, expectedEnd };
                Assert.Equal(4, actualPoints.Length);
                for (var point = 0; point < 4; point++)
                {
                    AssertNear(expectedPoints[point].X, actualPoints[point].X, tolerance, pair.Key, segment, point, "x");
                    AssertNear(expectedPoints[point].Y, actualPoints[point].Y, tolerance, pair.Key, segment, point, "y");
                }
            }
        }
    }

    private static (V080.Curve<Coord2> Source, double Initial, double Final, double Tolerance) Input(int id)
    {
        return id switch
        {
            0 => (C(new(0d, 0d), new(1e-8d, 4e-8d), new(-1e-8d, 3e-8d), new(2e-8d, 0d)),
                1e-9d, 5e-9d, 1e-14d),
            1 => (C(new(0d, 0d), new(1e8d, 4e8d), new(-1e8d, 3e8d), new(2e8d, 0d)),
                1e6d, 5e6d, 1e-4d),
            2 => (C(new(1e9d, -2e9d), new(1_000_001_000d, -1_999_996_000d),
                new(999_999_000d, -1_999_997_000d), new(1_000_002_000d, -2e9d)),
                10d, 30d, 1e-5d),
            3 => (C(new(0d, 0d), new(1d, 0d), new(-1d, 1e-6d), new(0d, 0d)),
                0.1d, 0.1d, 1e-7d),
            4 => (C(new(0d, 0d), new(0d, 0d), new(1d, 0d), new(2d, 0d)),
                -0.2d, 0.2d, 1e-7d),
            5 => (C(new(0d, 0d), new(1e-9d, 0d), new(4d, 2d), new(5d, 0d)),
                0.25d, 1.5d, 1e-7d),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    private static V080.Curve<Coord2> C(Coord2 start, Coord2 control1, Coord2 control2, Coord2 end) =>
        V080.Curve<Coord2>.FromPoints(start, (control1, control2), end);

    private static void AssertNear(double expected, double actual, double tolerance, int testCase, int segment, int point, string axis) =>
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"case {testCase}, segment {segment}, point {point} {axis}: C# {actual:R}, Rust {expected:R}, tolerance {tolerance:R}");
}
