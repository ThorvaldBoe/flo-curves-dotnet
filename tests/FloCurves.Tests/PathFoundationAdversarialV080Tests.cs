using System.Globalization;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathFoundationAdversarialV080Tests
{
    [Fact]
    public void NonFiniteInputCoordinatesPreservePathOperationsAgainstPinnedRust()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-nonfinite-input-0.8.0.csv"));
        var rows = fixture.Select(line => line.Split(',')).ToArray();
        var nan = double.NaN;
        var inf = double.PositiveInfinity;
        var ninf = double.NegativeInfinity;
        var cases = new List<(string Name, Coord2 Start, PathSegment<Coord2>[] Segments, bool BuildWithLine, bool AddFinalLine)>
        {
            ("nan-start", new(nan, 0d), [new(new(1d, 2d), new(2d, 3d), new(3d, 4d))], false, false),
            ("nan-control", new(0d, 0d), [new(new(nan, 1d), new(2d, 3d), new(4d, 4d))], false, false),
            ("nan-end", new(0d, 0d), [new(new(1d, 2d), new(2d, 3d), new(nan, 4d))], false, false),
            ("infinite-control", new(0d, 0d), [new(new(inf, 1d), new(2d, 3d), new(4d, 4d))], false, false),
            ("mixed-infinities", new(ninf, 0d), [new(new(0d, inf), new(1d, ninf), new(1d, 0d))], false, false)
        };

        var specialValues = new[] { ("nan", nan), ("posinf", inf), ("neginf", ninf) };
        for (var slot = 0; slot < 8; slot++)
        {
            foreach (var (label, value) in specialValues)
            {
                var coordinates = new[] { 0d, 0d, 1d, 2d, 2d, 3d, 3d, 4d };
                coordinates[slot] = value;
                cases.Add((
                    $"slot-{slot}-{label}",
                    new(coordinates[0], coordinates[1]),
                    [new(
                        new(coordinates[2], coordinates[3]),
                        new(coordinates[4], coordinates[5]),
                        new(coordinates[6], coordinates[7]))],
                    false,
                    false));
            }
        }
        for (var slot = 0; slot < 14; slot++)
        {
            foreach (var (label, value) in specialValues)
            {
                var coordinates = new[] { 0d, 0d, 1d, 2d, 2d, 3d, 3d, 4d, 4d, 5d, 5d, 6d, 6d, 7d };
                coordinates[slot] = value;
                cases.Add((
                    $"multi-slot-{slot}-{label}",
                    new(coordinates[0], coordinates[1]),
                    [
                        new(
                            new(coordinates[2], coordinates[3]),
                            new(coordinates[4], coordinates[5]),
                            new(coordinates[6], coordinates[7])),
                        new(
                            new(coordinates[8], coordinates[9]),
                            new(coordinates[10], coordinates[11]),
                            new(coordinates[12], coordinates[13]))
                    ],
                    false,
                    false));
            }
        }
        for (var slot = 0; slot < 10; slot++)
        {
            foreach (var (label, value) in specialValues)
            {
                var coordinates = new[] { 0d, 0d, 1d, 2d, 2d, 3d, 4d, 5d, 6d, 7d };
                coordinates[slot] = value;
                cases.Add((
                    $"builder-line-curve-slot-{slot}-{label}",
                    new(coordinates[0], coordinates[1]),
                    [
                        new(new(coordinates[0], coordinates[1]), new(coordinates[0], coordinates[1]),
                            new(coordinates[2], coordinates[3])),
                        new(new(coordinates[4], coordinates[5]), new(coordinates[6], coordinates[7]),
                            new(coordinates[8], coordinates[9]))
                    ],
                    true,
                    false));
            }
        }
        for (var slot = 0; slot < 12; slot++)
        {
            foreach (var (label, value) in specialValues)
            {
                var coordinates = new[] { 0d, 0d, 1d, 2d, 2d, 3d, 4d, 5d, 6d, 7d, 8d, 9d };
                coordinates[slot] = value;
                cases.Add((
                    $"builder-line-curve-line-slot-{slot}-{label}",
                    new(coordinates[0], coordinates[1]),
                    [
                        new(new(coordinates[0], coordinates[1]), new(coordinates[0], coordinates[1]),
                            new(coordinates[2], coordinates[3])),
                        new(new(coordinates[4], coordinates[5]), new(coordinates[6], coordinates[7]),
                            new(coordinates[8], coordinates[9])),
                        new(new(coordinates[8], coordinates[9]), new(coordinates[8], coordinates[9]),
                            new(coordinates[10], coordinates[11]))
                    ],
                    true,
                    true));
            }
        }
        foreach (var segmentCount in new[] { 4, 5, 6 })
        {
            var coordinates = new double[2 + 6 * segmentCount];
            for (var segment = 0; segment < segmentCount; segment++)
            {
                var offset = 2 + 6 * segment;
                coordinates[offset] = 1d + 3d * segment;
                coordinates[offset + 1] = 2d + 3d * segment;
                coordinates[offset + 2] = 2d + 3d * segment;
                coordinates[offset + 3] = 3d + 3d * segment;
                coordinates[offset + 4] = 3d + 3d * segment;
                coordinates[offset + 5] = 4d + 3d * segment;
            }
            for (var slot = 0; slot < coordinates.Length; slot++)
            {
                foreach (var (label, value) in specialValues)
                {
                    var input = (double[])coordinates.Clone();
                    input[slot] = value;
                    var segments = Enumerable.Range(0, segmentCount).Select(segment =>
                    {
                        var offset = 2 + 6 * segment;
                        return new PathSegment<Coord2>(
                            new(input[offset], input[offset + 1]),
                            new(input[offset + 2], input[offset + 3]),
                            new(input[offset + 4], input[offset + 5]));
                    }).ToArray();
                    cases.Add((
                        $"long-{segmentCount}-segment-slot-{slot}-{label}",
                        new(input[0], input[1]), segments, false, false));
                }
            }
        }
        Assert.Equal(425, cases.Count);
        Assert.Equal(5214, rows.Length);


        foreach (var (name, start, segments, buildWithLine, addFinalLine) in cases)
        {
            var path = BezierPath<Coord2>.FromPoints(start, segments);
            if (buildWithLine)
            {
                var builder = BezierPathBuilder<Coord2>.Start(start)
                    .LineTo(segments[0].EndPoint)
                    .CurveTo((segments[1].Control1, segments[1].Control2), segments[1].EndPoint);
                if (addFinalLine)
                    builder.LineTo(segments[2].EndPoint);
                path = builder.Build();
            }
            AssertNonFiniteCurves(rows, name, "original", path.ToCurves());
            AssertNonFiniteCurves(rows, name, "reversed", path.Reversed().ToCurves());

            var exact = path.BoundingBox();
            AssertNonFiniteBounds(rows, name, "exact", exact.Min, exact.Max);
            var fast = path.FastBoundingBox();
            AssertNonFiniteBounds(rows, name, "fast", fast.Min, fast.Max);

            var winding = Assert.Single(rows.Where(row => row[0] == "winding" && row[1] == name));
            Assert.Equal(bool.Parse(winding[2]), PathAlgorithms.IsClockwise(path));
        }
    }

    private static void AssertNonFiniteCurves(string[][] rows, string name, string direction,
        IReadOnlyList<FloCurves.V0_8_0.Bezier.Curve<Coord2>> curves)
    {
        var expected = rows.Where(row => row[0] == "curve" && row[1] == name && row[2] == direction)
            .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(expected.Length, curves.Count);
        for (var index = 0; index < curves.Count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][3], CultureInfo.InvariantCulture));
            var curve = curves[index];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                AssertExtremeNear(ParseExtreme(expected[index][4 + coordinate]), actual[coordinate]);
        }
    }

    private static void AssertNonFiniteBounds(string[][] rows, string name, string kind, Coord2 min, Coord2 max)
    {
        var expected = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == name && row[2] == kind));
        AssertExtremeNear(ParseExtreme(expected[3]), min.X);
        AssertExtremeNear(ParseExtreme(expected[4]), min.Y);
        AssertExtremeNear(ParseExtreme(expected[5]), max.X);
        AssertExtremeNear(ParseExtreme(expected[6]), max.Y);
    }

    [Fact]
    public void RepeatedAndNearCoincidentSegmentsPreservePathOperationsAtLargeTranslation()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-near-coincident-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = new Coord2(1_000_000_000d, -2_000_000_000d);
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(new Coord2(origin.X, origin.Y + 0.00001d))
            .CurveTo((new Coord2(origin.X - 6d, origin.Y + 8d),
                new Coord2(origin.X + 12d, origin.Y + 12d)),
                new Coord2(origin.X + 8d, origin.Y + 5d))
            .LineTo(new Coord2(origin.X + 8d, origin.Y))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(5, path.ToCurves().Length);
        AssertCurveRows(rows, "original", path.ToCurves());

        var reversed = path.Reversed();
        Assert.Equal(5, reversed.Segments.Count);
        AssertCurveRows(rows, "reversed", reversed.ToCurves());

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertNear(Parse(exactRow[2]), exact.Min.X);
        AssertNear(Parse(exactRow[3]), exact.Min.Y);
        AssertNear(Parse(exactRow[4]), exact.Max.X);
        AssertNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertNear(Parse(fastRow[2]), fast.Min.X);
        AssertNear(Parse(fastRow[3]), fast.Min.Y);
        AssertNear(Parse(fastRow[4]), fast.Max.X);
        AssertNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void OneUlpSegmentPreservesPathOperationsAtExtremeFiniteTranslation()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-one-ulp-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = new Coord2(1_000_000_000_000_000d, -1_000_000_000_000_000d);
        var nextX = new Coord2(origin.X + 0.125d, origin.Y);
        Assert.Equal(Math.BitIncrement(origin.X), nextX.X);
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(nextX)
            .CurveTo((new Coord2(origin.X - 2d, origin.Y + 8d),
                new Coord2(origin.X + 8d, origin.Y + 10d)),
                new Coord2(origin.X + 6d, origin.Y + 4d))
            .LineTo(new Coord2(origin.X + 6d, origin.Y))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(nextX, path.Segments[1].EndPoint);
        AssertCurveRows(rows, "original", path.ToCurves());
        var reversed = path.Reversed();
        AssertCurveRows(rows, "reversed", reversed.ToCurves());

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertNear(Parse(exactRow[2]), exact.Min.X);
        AssertNear(Parse(exactRow[3]), exact.Min.Y);
        AssertNear(Parse(exactRow[4]), exact.Max.X);
        AssertNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertNear(Parse(fastRow[2]), fast.Min.X);
        AssertNear(Parse(fastRow[3]), fast.Min.Y);
        AssertNear(Parse(fastRow[4]), fast.Max.X);
        AssertNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void TinyScaleSegmentsPreservePathOperationsNearTheOrigin()
    {
        const double near = 1e-160d;
        const double scale = 1e-150d;
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-tiny-scale-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = Coord2.Origin;
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(new Coord2(near, 0d))
            .CurveTo((new Coord2(-2d * scale, 8d * scale),
                new Coord2(8d * scale, 10d * scale)),
                new Coord2(6d * scale, 4d * scale))
            .LineTo(new Coord2(6d * scale, 0d))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(near, path.Segments[1].EndPoint.X);
        AssertCurveRows(rows, "original", path.ToCurves(), 1e-162d);
        AssertCurveRows(rows, "reversed", path.Reversed().ToCurves(), 1e-162d);

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertTinyNear(Parse(exactRow[2]), exact.Min.X);
        AssertTinyNear(Parse(exactRow[3]), exact.Min.Y);
        AssertTinyNear(Parse(exactRow[4]), exact.Max.X);
        AssertTinyNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertTinyNear(Parse(fastRow[2]), fast.Min.X);
        AssertTinyNear(Parse(fastRow[3]), fast.Min.Y);
        AssertTinyNear(Parse(fastRow[4]), fast.Max.X);
        AssertTinyNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void MixedAxisScalesPreservePathOperationsAcrossHundredsOfOrders()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-mixed-axis-scale-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = Coord2.Origin;
        const double tinyX = 1e-200d;
        const double largeX = 1e150d;
        const double tinyY = 1e-150d;
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(new Coord2(tinyX, 0d))
            .CurveTo((new Coord2(tinyX, tinyY), new Coord2(largeX, 2d * tinyY)),
                new Coord2(largeX, tinyY))
            .LineTo(new Coord2(largeX, 0d))
            .LineTo(origin)
            .Build();

        Assert.Equal(4, path.Segments.Count);
        AssertHugeCurveRows(rows, "original", path.ToCurves(), expectedCount: 4);
        AssertHugeCurveRows(rows, "reversed", path.Reversed().ToCurves(), expectedCount: 4);

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertHugeNear(Parse(exactRow[2]), exact.Min.X);
        AssertHugeNear(Parse(exactRow[3]), exact.Min.Y);
        AssertHugeNear(Parse(exactRow[4]), exact.Max.X);
        AssertHugeNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertHugeNear(Parse(fastRow[2]), fast.Min.X);
        AssertHugeNear(Parse(fastRow[3]), fast.Min.Y);
        AssertHugeNear(Parse(fastRow[4]), fast.Max.X);
        AssertHugeNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void OneUlpSegmentPreservesPathOperationsAtHugeFiniteTranslation()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-huge-translation-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = new Coord2(1e150d, -1e150d);
        var ulpX = Math.BitIncrement(origin.X) - origin.X;
        var ulpY = origin.Y - Math.BitDecrement(origin.Y);
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(new Coord2(origin.X + ulpX, origin.Y))
            .CurveTo((new Coord2(origin.X - 8d * ulpX, origin.Y + 12d * ulpY),
                new Coord2(origin.X + 32d * ulpX, origin.Y + 24d * ulpY)),
                new Coord2(origin.X + 40d * ulpX, origin.Y + 4d * ulpY))
            .LineTo(new Coord2(origin.X + 32d * ulpX, origin.Y - 12d * ulpY))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(Math.BitIncrement(origin.X), path.Segments[1].EndPoint.X);
        AssertHugeCurveRows(rows, "original", path.ToCurves());
        AssertHugeCurveRows(rows, "reversed", path.Reversed().ToCurves());

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertHugeNear(Parse(exactRow[2]), exact.Min.X);
        AssertHugeNear(Parse(exactRow[3]), exact.Min.Y);
        AssertHugeNear(Parse(exactRow[4]), exact.Max.X);
        AssertHugeNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertHugeNear(Parse(fastRow[2]), fast.Min.X);
        AssertHugeNear(Parse(fastRow[3]), fast.Min.Y);
        AssertHugeNear(Parse(fastRow[4]), fast.Max.X);
        AssertHugeNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void OneUlpSegmentPreservesPathOperationsNearMaximumFiniteCoordinates()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-near-max-finite-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var origin = new Coord2(1e308d, -1e308d);
        var ulpX = Math.BitIncrement(origin.X) - origin.X;
        var ulpY = origin.Y - Math.BitDecrement(origin.Y);
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(new Coord2(origin.X + ulpX, origin.Y))
            .CurveTo((new Coord2(origin.X - 8d * ulpX, origin.Y + 12d * ulpY),
                new Coord2(origin.X + 32d * ulpX, origin.Y + 24d * ulpY)),
                new Coord2(origin.X + 40d * ulpX, origin.Y + 4d * ulpY))
            .LineTo(new Coord2(origin.X + 32d * ulpX, origin.Y - 12d * ulpY))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(Math.BitIncrement(origin.X), path.Segments[1].EndPoint.X);
        AssertHugeCurveRows(rows, "original", path.ToCurves());
        AssertHugeCurveRows(rows, "reversed", path.Reversed().ToCurves());

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertHugeNear(Parse(exactRow[2]), exact.Min.X);
        AssertHugeNear(Parse(exactRow[3]), exact.Min.Y);
        AssertHugeNear(Parse(exactRow[4]), exact.Max.X);
        AssertHugeNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertHugeNear(Parse(fastRow[2]), fast.Min.X);
        AssertHugeNear(Parse(fastRow[3]), fast.Min.Y);
        AssertHugeNear(Parse(fastRow[4]), fast.Max.X);
        AssertHugeNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void OneUlpSegmentPreservesPathOperationsEightUlpsBelowDoubleMaxValue()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-eight-ulps-below-max-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var originX = double.MaxValue;
        for (var step = 0; step < 8; step++) originX = Math.BitDecrement(originX);
        var ulp = double.MaxValue - Math.BitDecrement(double.MaxValue);
        var origin = new Coord2(originX, 0d);
        var path = BezierPathBuilder<Coord2>.Start(origin)
            .LineTo(origin)
            .LineTo(new Coord2(origin.X - ulp, 1e-16d))
            .CurveTo((new Coord2(origin.X - 2d * ulp, 2e-16d),
                new Coord2(origin.X - 4d * ulp, 4e-16d)),
                new Coord2(origin.X - 5d * ulp, 2e-16d))
            .LineTo(new Coord2(origin.X - 6d * ulp, 1e-16d))
            .LineTo(origin)
            .Build();

        Assert.Equal(5, path.Segments.Count);
        Assert.Equal(Math.BitDecrement(origin.X), path.Segments[1].EndPoint.X);
        AssertHugeCurveRows(rows, "original", path.ToCurves());
        AssertHugeCurveRows(rows, "reversed", path.Reversed().ToCurves());

        var exact = path.BoundingBox();
        var exactRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "exact"));
        AssertHugeNear(Parse(exactRow[2]), exact.Min.X);
        AssertHugeNear(Parse(exactRow[3]), exact.Min.Y);
        AssertHugeNear(Parse(exactRow[4]), exact.Max.X);
        AssertHugeNear(Parse(exactRow[5]), exact.Max.Y);

        var fast = path.FastBoundingBox();
        var fastRow = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == "fast"));
        AssertHugeNear(Parse(fastRow[2]), fast.Min.X);
        AssertHugeNear(Parse(fastRow[3]), fast.Min.Y);
        AssertHugeNear(Parse(fastRow[4]), fast.Max.X);
        AssertHugeNear(Parse(fastRow[5]), fast.Max.Y);

        var windingRow = Assert.Single(rows.Where(row => row[0] == "winding"));
        Assert.Equal(bool.Parse(windingRow[1]), PathAlgorithms.IsClockwise(path));
    }

    [Fact]
    public void ExactMaximumFiniteCoordinatesPreservePathOperations()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "path-foundation-double-max-0.8.0.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var max = double.MaxValue;
        var ulp = max - Math.BitDecrement(max);

        Verify("positive_max_adjacent", AdjacentPath(max, -ulp));
        Verify("negative_max_adjacent", AdjacentPath(-max, ulp));

        var oppositeSigns = BezierPathBuilder<Coord2>.Start(new Coord2(max, 0d))
            .LineTo(new Coord2(max, 0d))
            .LineTo(new Coord2(-max, 1d))
            .LineTo(new Coord2(-max, -1d))
            .LineTo(new Coord2(max, 0d))
            .Build();
        Verify("opposite_extreme_signs", oppositeSigns);

        void Verify(string name, BezierPath<Coord2> path)
        {
            AssertExtremeCurves(rows, $"{name}_original", path.ToCurves());
            AssertExtremeCurves(rows, $"{name}_reversed", path.Reversed().ToCurves());

            foreach (var label in new[] { "exact", "fast" })
            {
                var expected = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == name && row[2] == label));
                var bounds = label == "exact" ? path.BoundingBox() : path.FastBoundingBox();
                AssertExtremeNear(ParseExtreme(expected[3]), bounds.Min.X);
                AssertExtremeNear(ParseExtreme(expected[4]), bounds.Min.Y);
                AssertExtremeNear(ParseExtreme(expected[5]), bounds.Max.X);
                AssertExtremeNear(ParseExtreme(expected[6]), bounds.Max.Y);
            }

            var winding = Assert.Single(rows.Where(row => row[0] == "winding" && row[1] == name));
            Assert.Equal(bool.Parse(winding[2]), PathAlgorithms.IsClockwise(path));
        }

        static BezierPath<Coord2> AdjacentPath(double originX, double step)
        {
            var origin = new Coord2(originX, 0d);
            return BezierPathBuilder<Coord2>.Start(origin)
                .LineTo(origin)
                .LineTo(new Coord2(originX + step, 1e-16d))
                .CurveTo((new Coord2(originX + 2d * step, 2e-16d),
                    new Coord2(originX + 4d * step, 4e-16d)),
                    new Coord2(originX + 5d * step, 2e-16d))
                .LineTo(new Coord2(originX + 6d * step, 1e-16d))
                .LineTo(origin)
                .Build();
        }
    }

    [WindowsLinuxFact]
    public void SubnormalAndMinimumNormalScalesPreservePathOperationsExactly()
    {
        var host = OperatingSystem.IsLinux() ? "linux" : "windows";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"path-foundation-subnormal-0.8.0-{host}.csv");
        var rows = File.ReadAllLines(fixturePath).Select(line => line.Split(',')).ToArray();

        Verify("min_subnormal", double.Epsilon);
        Verify("sixteen_subnormal_steps", 16d * double.Epsilon);
        Verify("min_normal", Math.ScaleB(1d, -1022));
        Verify("min_subnormal_mirror_x", double.Epsilon, -1d, 1d);
        Verify("min_subnormal_mirror_y", double.Epsilon, 1d, -1d);
        Verify("min_subnormal_rotate_180", double.Epsilon, -1d, -1d);

        void Verify(string name, double scale, double signX = 1d, double signY = 1d)
        {
            var origin = new Coord2(signX * 0d, signY * 0d);
            var path = BezierPathBuilder<Coord2>.Start(origin)
                .LineTo(origin)
                .LineTo(new Coord2(signX * scale, signY * 0d))
                .CurveTo((new Coord2(signX * scale, signY * scale),
                    new Coord2(signX * 3d * scale, signY * 2d * scale)),
                    new Coord2(signX * 4d * scale, signY * scale))
                .LineTo(new Coord2(signX * 4d * scale, signY * 0d))
                .LineTo(origin)
                .Build();

            Assert.Equal(5, path.Segments.Count);
            AssertExactCurveRows(rows, $"{name}_original", path.ToCurves());
            AssertExactCurveRows(rows, $"{name}_reversed", path.Reversed().ToCurves());

            foreach (var label in new[] { "exact", "fast" })
            {
                var expected = Assert.Single(rows.Where(row => row[0] == "bounds" && row[1] == name && row[2] == label));
                var bounds = label == "exact" ? path.BoundingBox() : path.FastBoundingBox();
                AssertExactBits(Parse(expected[3]), bounds.Min.X);
                AssertExactBits(Parse(expected[4]), bounds.Min.Y);
                AssertExactBits(Parse(expected[5]), bounds.Max.X);
                AssertExactBits(Parse(expected[6]), bounds.Max.Y);
            }

            var winding = Assert.Single(rows.Where(row => row[0] == "winding" && row[1] == name));
            Assert.Equal(bool.Parse(winding[2]), PathAlgorithms.IsClockwise(path));
        }
    }

    private static void AssertExactCurveRows(string[][] rows, string name,
        IReadOnlyList<FloCurves.V0_8_0.Bezier.Curve<Coord2>> curves)
    {
        var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(5, expected.Length);
        Assert.Equal(expected.Length, curves.Count);
        for (var index = 0; index < curves.Count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
            var curve = curves[index];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                AssertExactBits(Parse(expected[index][coordinate + 3]), actual[coordinate]);
        }
    }

    private static void AssertExactBits(double expected, double actual) =>
        Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(actual));
    private static void AssertCurveRows(string[][] rows, string name,
        IReadOnlyList<FloCurves.V0_8_0.Bezier.Curve<Coord2>> curves, double tolerance = 1e-6d)
    {
        var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(5, expected.Length);
        Assert.Equal(expected.Length, curves.Count);
        for (var index = 0; index < curves.Count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
            var curve = curves[index];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                Assert.InRange(Math.Abs(Parse(expected[index][coordinate + 3]) - actual[coordinate]), 0d, tolerance);
        }
    }

    private static void AssertHugeCurveRows(string[][] rows, string name,
        IReadOnlyList<FloCurves.V0_8_0.Bezier.Curve<Coord2>> curves, int expectedCount = 5)
    {
        var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(expectedCount, expected.Length);
        Assert.Equal(expected.Length, curves.Count);
        for (var index = 0; index < curves.Count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
            var curve = curves[index];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                AssertExtremeNear(ParseExtreme(expected[index][coordinate + 3]), actual[coordinate]);
        }
    }

    private static void AssertExtremeNear(double expected, double actual)
    {
        if (double.IsNaN(expected))
        {
            Assert.True(double.IsNaN(actual), $"Expected NaN, actual {actual:R}");
            return;
        }
        if (double.IsInfinity(expected))
        {
            Assert.Equal(expected, actual);
            return;
        }
        Assert.False(double.IsNaN(actual) || double.IsInfinity(actual),
            $"Expected finite {expected:R}, actual {actual:R}");
        var expectedMagnitude = Math.Abs(expected);
        var actualMagnitude = Math.Abs(actual);
        var expectedUlp = expectedMagnitude == 0d
            ? double.Epsilon
            : expectedMagnitude - Math.BitDecrement(expectedMagnitude);
        var actualUlp = actualMagnitude == 0d
            ? double.Epsilon
            : actualMagnitude - Math.BitDecrement(actualMagnitude);
        var tolerance = 8d * Math.Max(expectedUlp, actualUlp);
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"Expected {expected:R}, actual {actual:R}, tolerance {tolerance:R}");
    }

    private static double ParseExtreme(string value) => value switch
    {
        "inf" => double.PositiveInfinity,
        "-inf" => double.NegativeInfinity,
        _ => Parse(value)
    };

    private static void AssertHugeNear(double expected, double actual)
    {
        var expectedUlp = Math.BitIncrement(Math.Abs(expected)) - Math.Abs(expected);
        var actualUlp = Math.BitIncrement(Math.Abs(actual)) - Math.Abs(actual);
        var tolerance = 8d * Math.Max(expectedUlp, actualUlp);
        Assert.True(Math.Abs(expected - actual) <= tolerance,
            $"Expected {expected:R}, actual {actual:R}, tolerance {tolerance:R}");
    }

    private static void AssertExtremeCurves(string[][] rows, string name,
        IReadOnlyList<FloCurves.V0_8_0.Bezier.Curve<Coord2>> curves)
    {
        var expected = rows.Where(row => row[0] == "curve" && row[1] == name)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(expected.Length, curves.Count);
        for (var index = 0; index < curves.Count; index++)
        {
            Assert.Equal(index, int.Parse(expected[index][2], CultureInfo.InvariantCulture));
            var curve = curves[index];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                AssertExtremeNear(ParseExtreme(expected[index][coordinate + 3]), actual[coordinate]);
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual) =>
        Assert.InRange(Math.Abs(expected - actual), 0d, 1e-6d);

    private static void AssertTinyNear(double expected, double actual) =>
        Assert.InRange(Math.Abs(expected - actual), 0d, 1e-162d);
}
