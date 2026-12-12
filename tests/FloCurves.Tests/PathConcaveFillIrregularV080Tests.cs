using FloCurves;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathConcaveFillIrregularV080Tests
{
    public static IEnumerable<object[]> NearEqualHoleSeedCases =>
        from order in new[] { "ab", "ba" }
        from seed in new[] { "filled-left", "hole-a", "hole-b", "between-holes", "hole-a-vertex", "hole-b-vertex", "above-holes" }
        select new object[] { order, seed };

    [Fact]
    public void FloodFillOfAsymmetricCShapePreservesItsInteriorTopology()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
            new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];
        var fill = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(12d, 50d),
            new FillSettings(), PolygonRayCast(vertices));
        Assert.NotNull(fill);
        var tracedPath = Assert.Single(fill!);
        var contour = PathContour<Coord2>.FromPath([tracedPath], new ContourSize(101, 101));

        for (var y = 3; y < 100; y += 5)
        for (var x = 3; x < 100; x += 5)
        {
            var insideOriginalShape = x < 25 || y < 20 || y > 80;
            var insideTracedShape = ContourQueries.PointIsInside(contour, new ContourPosition(x, y));
            Assert.True(insideOriginalShape == insideTracedShape,
                $"Interior mismatch at ({x}, {y}); expected {insideOriginalShape}, got {insideTracedShape}.");
        }
    }

    [Fact]
    public void FloodFillOfAsymmetricSShapePreservesItsInteriorTopology()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(20d, 20d),
            new(20d, 40d), new(80d, 40d), new(80d, 60d), new(30d, 60d),
            new(30d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];
        var fill = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(10d, 50d),
            new FillSettings(), PolygonRayCast(vertices));
        Assert.NotNull(fill);
        var tracedPath = Assert.Single(fill!);
        var contour = PathContour<Coord2>.FromPath([tracedPath], new ContourSize(101, 101));

        foreach (var y in new[] { 5, 15, 25, 35, 45, 55, 65, 75, 85, 95 })
        foreach (var x in new[] { 5, 15, 25, 35, 50, 70, 85, 95 })
        {
            var insideOriginalShape = y < 20 || y > 80 || x < 20 || (y > 40 && y < 60 && x < 80) || (y > 60 && y < 80 && x < 30);
            var insideTracedShape = ContourQueries.PointIsInside(contour, new ContourPosition(x, y));
            Assert.True(insideOriginalShape == insideTracedShape,
                $"Interior mismatch at ({x}, {y}); expected {insideOriginalShape}, got {insideTracedShape}.");
        }
    }
    [Fact]
    public void FloodFillOfDiagonalNotchMatchesPolygonInteriorAwayFromBoundary()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 30d), new(45d, 38d),
            new(100d, 48d), new(100d, 100d), new(0d, 100d)
        ];
        var fill = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(20d, 60d),
            new FillSettings(), PolygonRayCast(vertices));
        Assert.NotNull(fill);
        var tracedPath = Assert.Single(fill!);
        var contour = PathContour<Coord2>.FromPath([tracedPath], new ContourSize(101, 101));

        for (var y = 5; y < 100; y += 5)
        for (var x = 5; x < 100; x += 5)
        {
            var point = new Coord2(x, y);
            if (DistanceToPolygonBoundary(point, vertices) < 4d) continue;
            var expected = PointIsInsidePolygon(point, vertices);
            var actual = ContourQueries.PointIsInside(contour, new ContourPosition(x, y));
            Assert.True(expected == actual,
                $"Interior mismatch at ({x}, {y}); expected {expected}, got {actual}.");
        }
    }

    [Fact]
    public void NarrowConcaveChannelFillGraphMatchesPinnedRustOracle()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(120d, 0d), new(120d, 120d), new(65d, 120d),
            new(65d, 5d), new(55d, 5d), new(55d, 120d), new(0d, 120d)
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(30d, 60d),
            new FillSettings(), PolygonRayCast(vertices));
        Assert.NotNull(paths);
        Assert.Single(paths!);

        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths!.Select((path, index) =>
            (Path: (IBezierPath<Coord2>)path, Label: index)));
        var fixtureName = OperatingSystem.IsWindows()
            ? "concave-narrow-channel-graphpath-0.8.0-windows.csv"
            : "concave-narrow-channel-graphpath-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var expectedFillPathCount = int.Parse(
            Assert.Single(fixture.Where(line => line.StartsWith("fill_paths,", StringComparison.Ordinal))).Split(',')[1],
            System.Globalization.CultureInfo.InvariantCulture);
        var countFields = Assert.Single(fixture.Where(line => line.StartsWith("counts,", StringComparison.Ordinal))).Split(',');
        var expectedPointCount = int.Parse(countFields[1], System.Globalization.CultureInfo.InvariantCulture);
        var expectedEdgeCount = int.Parse(countFields[2], System.Globalization.CultureInfo.InvariantCulture);
        var expectedPoints = fixture.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',').Skip(1)
                .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray())
            .ToArray();
        var expectedEdges = fixture.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',').Skip(1).ToArray()).ToArray();

        Assert.Equal(14, expectedPointCount);
        Assert.Equal(14, expectedEdgeCount);
        Assert.Equal(expectedFillPathCount, paths.Count);
        Assert.Equal(expectedPointCount, (int)graph.NumPoints);
        Assert.Equal(expectedEdgeCount, graph.AllEdgeRefs().Count);
        for (var pointIndex = 0; pointIndex < expectedPointCount; pointIndex++)
        {
            var point = graph.PointPosition((nuint)pointIndex);
            Assert.InRange(Math.Abs(point.X - expectedPoints[pointIndex][1]), 0d, 1e-6d);
            Assert.InRange(Math.Abs(point.Y - expectedPoints[pointIndex][2]), 0d, 1e-6d);
        }

        var actualEdges = graph.AllEdges().ToArray();
        Assert.Equal(expectedEdges.Length, actualEdges.Length);
        for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
        {
            var expected = expectedEdges[edgeIndex];
            var actual = actualEdges[edgeIndex];
            Assert.Equal(int.Parse(expected[0], System.Globalization.CultureInfo.InvariantCulture), (int)actual.StartPointIndex);
            Assert.Equal(int.Parse(expected[1], System.Globalization.CultureInfo.InvariantCulture), (int)actual.EndPointIndex);
            Assert.Equal(expected[2], actual.Kind.ToString());
            Assert.Equal(int.Parse(expected[3], System.Globalization.CultureInfo.InvariantCulture), actual.Label);
            var controls = actual.ControlPoints;
            var values = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
            for (var valueIndex = 0; valueIndex < values.Length; valueIndex++)
            {
                var expectedValue = double.Parse(expected[valueIndex + 4], System.Globalization.CultureInfo.InvariantCulture);
                Assert.InRange(Math.Abs(values[valueIndex] - expectedValue), 0d, 1e-6d);
            }
        }
    }

    [Fact]
    public void OpposedNearContactNotchesFillMatchesPinnedRustOracle()
    {
        var isWindows = OperatingSystem.IsWindows();
        Coord2[] vertices =
        [
            new(0d, 0d), new(200d, 0d), new(200d, 38d), new(104d, 38d),
            new(104d, 76d), new(200d, 76d), new(200d, 120d), new(0d, 120d),
            new(0d, 80d), new(96d, 80d), new(96d, 44d), new(0d, 44d)
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(100d, 20d),
            new FillSettings(), PolygonRayCast(vertices));
        Assert.NotNull(paths);
        var path = Assert.Single(paths!);
        var curves = path.ToCurves().ToArray();
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            isWindows ? "concave-opposed-notches-0.8.0.csv" : "concave-opposed-notches-0.8.0-linux.csv"));
        var pathRow = Assert.Single(fixture.Where(line => line.StartsWith("path,", StringComparison.Ordinal))).Split(',');
        var expectedCurveCount = int.Parse(pathRow[2], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(expectedCurveCount, curves.Length);

        var expectedCurves = fixture.Where(line => line.StartsWith("curve,", StringComparison.Ordinal))
            .Select(line => line.Split(',').Skip(3).Select(value => double.Parse(value,
                System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
        Assert.Equal(curves.Length, expectedCurves.Length);
        for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
        {
            var curve = curves[curveIndex];
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                Assert.InRange(Math.Abs(actual[coordinate] - expectedCurves[curveIndex][coordinate]), 0d, 1e-6d);
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(201, 121));
        var topology = fixture.Where(line => line.StartsWith("topology,", StringComparison.Ordinal));
        Assert.Equal(6, topology.Count());
        foreach (var line in topology)
        {
            var fields = line.Split(',');
            var x = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            var expectedInside = bool.Parse(fields[3]);
            Assert.Equal(expectedInside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    [Fact]
    public void IrregularConcaveFillCurvesMatchPinnedRustOracle()
    {
        var isWindows = OperatingSystem.IsWindows();
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var fixture = File.ReadAllLines(System.IO.Path.Combine(fixturePath,
            isWindows ? "concave-irregular-0.8.0-windows.csv" : "concave-irregular-0.8.0-linux.csv")).ToList();
        if (!isWindows)
            fixture.AddRange(File.ReadAllLines(System.IO.Path.Combine(fixturePath,
                isWindows ? "concave-irregular-addendum-0.8.0-windows.csv" : "concave-irregular-addendum-0.8.0-linux.csv")));
        var expectedPaths = new List<List<int>>();
        var expectedCurves = new List<List<(int PathIndex, int CurveIndex, double[] Values)>>();
        var expectedTopology = new List<List<(int X, int Y, bool Inside)>>();
        foreach (var line in fixture)
        {
            var fields = line.Split(',');
            if (fields[0] == "case")
            {
                expectedPaths.Add([]);
                expectedCurves.Add([]);
                expectedTopology.Add([]);
            }
            else
            {
                Assert.NotEmpty(expectedPaths);
                if (fields[0] == "path")
                    expectedPaths[^1].Add(int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
                else if (fields[0] == "curve")
                    expectedCurves[^1].Add((int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                        int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                        fields.Skip(3).Select(value => double.Parse(value,
                            System.Globalization.CultureInfo.InvariantCulture)).ToArray()));
                else if (fields[0] == "topology")
                    expectedTopology[^1].Add((int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                        int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                        bool.Parse(fields[3])));
            }
        }

        Assert.Equal(13, expectedPaths.Count);
        // Cases 2 and 10 are the same diagonal-notch polygon in opposite winding orders.
        var windingSamples = new (int X, int Y, bool Inside)[]
        {
            (20, 60, true),
            (80, 40, false)
        };
        Assert.Equal(windingSamples, expectedTopology[2]);
        Assert.Equal(windingSamples, expectedTopology[10]);
        Assert.Equal(expectedTopology[2], expectedTopology[10]);
        var repeatedYVertexSamples = new (int X, int Y, bool Inside)[]
        {
            (10, 20, true), (50, 20, false), (90, 20, false),
            (10, 80, true), (50, 80, true), (90, 80, false)
        };
        Assert.Equal(repeatedYVertexSamples, expectedTopology[0]);
        var inputs = new (Coord2 Center, Coord2[] Vertices)[]
        {
            (new(12d, 50d),
            [new(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
             new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)]),
            (new(10d, 50d),
            [new(0d, 0d), new(100d, 0d), new(100d, 20d), new(20d, 20d),
             new(20d, 40d), new(80d, 40d), new(80d, 60d), new(30d, 60d),
             new(30d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)]),
            (new(20d, 60d),
            [new(0d, 0d), new(100d, 0d), new(100d, 30d), new(45d, 38d),
             new(100d, 48d), new(100d, 100d), new(0d, 100d)]),
            (new(20d, 60d),
            [new(0d, 0d), new(120d, 0d), new(120d, 120d), new(80d, 120d),
             new(80d, 30d), new(40d, 30d), new(40d, 120d), new(0d, 120d)]),
            (new(15d, 50d),
            [new(0d, 0d), new(140d, 0d), new(140d, 100d), new(110d, 100d),
             new(110d, 30d), new(85d, 30d), new(85d, 80d), new(60d, 80d),
             new(60d, 20d), new(30d, 20d), new(30d, 100d), new(0d, 100d)]),
            (new(20d, 80d),
            [new(0d, 0d), new(0d, 120d), new(50d, 120d), new(50d, 40d),
             new(90d, 40d), new(90d, 120d), new(140d, 120d), new(140d, 0d)]),
            (new(262d, 225d),
            [new(250d, 175d), new(390d, 175d), new(390d, 193d), new(278d, 193d),
             new(278d, 213d), new(365d, 213d), new(365d, 233d), new(295d, 233d),
             new(295d, 253d), new(380d, 253d), new(380d, 275d), new(250d, 275d)]),
            (new(10d, 40d),
            [new(0d, 0d), new(140d, 0d), new(140d, 100d), new(125d, 100d),
             new(125d, 25d), new(105d, 25d), new(105d, 85d), new(90d, 85d),
             new(90d, 15d), new(70d, 15d), new(70d, 70d), new(52d, 70d),
             new(52d, 35d), new(34d, 35d), new(34d, 100d), new(0d, 100d)]),
            (new(80d, 80d),
            [new(80d, 15d), new(98d, 50d), new(136d, 35d), new(118d, 70d),
             new(145d, 80d), new(118d, 92d), new(136d, 125d), new(98d, 110d),
             new(80d, 145d), new(62d, 110d), new(24d, 125d), new(42d, 92d),
             new(15d, 80d), new(42d, 68d), new(24d, 35d), new(62d, 50d)]),
            (new(10d, 30d),
            [new(0d, 0d), new(160d, 0d), new(160d, 120d), new(145d, 120d),
             new(145d, 30d), new(125d, 30d), new(125d, 100d), new(105d, 100d),
             new(105d, 15d), new(85d, 15d), new(85d, 85d), new(65d, 85d),
             new(65d, 45d), new(45d, 45d), new(45d, 110d), new(25d, 110d),
             new(25d, 60d), new(0d, 60d)]),
            (new(20d, 60d),
            [new(0d, 0d), new(0d, 100d), new(100d, 100d), new(100d, 48d),
             new(45d, 38d), new(100d, 30d), new(100d, 0d)]),
            (new(12d, 52d),
            [new(0d, 0d), new(175d, 0d), new(175d, 14d), new(52d, 21d),
             new(153d, 29d), new(151d, 35d), new(37d, 32d), new(34d, 68d),
             new(164d, 76d), new(162d, 89d), new(0d, 104d)]),
            (new(12d, 55d),
            [new(0d, 0d), new(190d, 0d), new(190d, 16d), new(43d, 22d),
             new(164d, 28d), new(161d, 36d), new(31d, 33d), new(29d, 61d),
             new(154d, 66d), new(151d, 73d), new(45d, 70d), new(41d, 90d),
             new(190d, 100d), new(188d, 116d), new(0d, 108d)])
        };

        for (var caseIndex = 0; caseIndex < inputs.Length; caseIndex++)
        {
            var (center, vertices) = inputs[caseIndex];
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(center, new FillSettings(), PolygonRayCast(vertices));
            Assert.NotNull(paths);
            Assert.Equal(expectedPaths[caseIndex].Count, paths!.Count);
            var expectedPathIndex = 0;
            foreach (var expectedCurveCount in expectedPaths[caseIndex])
            {
                var path = paths[expectedPathIndex];
                var curves = path.ToCurves().ToArray();
                Assert.Equal(expectedCurveCount, curves.Length);
                for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
                {
                    var expected = Assert.Single(expectedCurves[caseIndex]
                        .Where(curve => curve.PathIndex == expectedPathIndex && curve.CurveIndex == curveIndex)).Values;
                    var curve = curves[curveIndex];
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                        curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                }

                if (caseIndex == 6 || caseIndex == 8)
                    AssertInputPolygonTopology(caseIndex, vertices, paths);

                if (expectedTopology[caseIndex].Count > 0)
                {
                    if (caseIndex != 0)
                        Assert.Equal(2, expectedTopology[caseIndex].Count);
                    Assert.Contains(expectedTopology[caseIndex], sample => sample.Inside);
                    Assert.Contains(expectedTopology[caseIndex], sample => !sample.Inside);
                    var width = (int)vertices.Max(point => point.X) + 1;
                    var height = (int)vertices.Max(point => point.Y) + 1;
                    var contour = PathContour<Coord2>.FromPath(paths!, new ContourSize(width, height));
                    foreach (var sample in expectedTopology[caseIndex])
                    {
                        var point = new Coord2(sample.X, sample.Y);
                        if (caseIndex != 0)
                        {
                            Assert.True(DistanceToPolygonBoundary(point, vertices) >= 3d,
                                $"Case {caseIndex} Rust topology sample ({sample.X}, {sample.Y}) is too close to the source polygon boundary.");
                            Assert.True(DistanceToCurves(point, paths.SelectMany(path => path.ToCurves())) >= 3d,
                                $"Case {caseIndex} Rust topology sample ({sample.X}, {sample.Y}) is too close to the traced curve boundary.");
                        }
                        var actualInside = ContourQueries.PointIsInside(contour, new ContourPosition(sample.X, sample.Y));
                        Assert.Equal(sample.Inside, actualInside);
                    }
                }
            expectedPathIndex++;
            }
        }
    }

    [Fact]
    public void ConcaveOuterWithTwoIrregularHolesMatchesPinnedRustOracle()
    {
        Coord2[][] loops =
        [
            [new(0d, 0d), new(190d, 0d), new(190d, 145d), new(155d, 142d),
             new(152d, 90d), new(129d, 88d), new(126d, 143d), new(82d, 146d),
             new(79d, 78d), new(52d, 75d), new(49d, 147d), new(0d, 150d)],
            [new(89d, 23d), new(104d, 25d), new(108d, 35d), new(99d, 42d), new(88d, 37d)],
            [new(151d, 35d), new(168d, 29d), new(177d, 39d), new(172d, 53d), new(158d, 55d), new(148d, 46d)]
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(25d, 50d),
            new FillSettings(), MultiLoopRayCast(loops));
        Assert.NotNull(paths);

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            OperatingSystem.IsWindows() ? "concave-multi-hole-0.8.0-windows.csv" : "concave-multi-hole-0.8.0-linux.csv"));
        var caseRow = Assert.Single(fixture.Where(line => line.StartsWith("case,", StringComparison.Ordinal))).Split(',');
        var expectedPathCount = int.Parse(caseRow[2], System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(expectedPathCount == paths!.Count,
            $"Rust path count {expectedPathCount} ({string.Join(',', fixture.Where(line => line.StartsWith("path,", StringComparison.Ordinal)).Select(line => line.Split(',')[2]))}); " +
            $"C# path count {paths.Count} ({string.Join(',', paths.Select(path => path.ToCurves().Count()))}).");
        var pathRows = fixture.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        var curveRows = fixture.Where(line => line.StartsWith("curve,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        var expectedCurves = curveRows.Select(row => (PathIndex: int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture),
            CurveIndex: int.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture),
            Values: row.Skip(3).Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray())).ToArray();

        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var expectedCount = int.Parse(pathRows[pathIndex][2], System.Globalization.CultureInfo.InvariantCulture);
            var curves = paths[pathIndex].ToCurves().ToArray();
            Assert.Equal(expectedCount, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var expected = Assert.Single(expectedCurves.Where(curve =>
                    curve.PathIndex == pathIndex && curve.CurveIndex == curveIndex)).Values;
                var curve = curves[curveIndex];
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(191, 151));
        var topology = fixture.Where(line => line.StartsWith("topology,", StringComparison.Ordinal));
        Assert.Equal(8, topology.Count());
        foreach (var line in topology)
        {
            var fields = line.Split(',');
            var x = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(bool.Parse(fields[3]), ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    [Fact]
    public void ConcaveCShapeWithThreeLobeHolesMatchesPinnedRustPathsAndGraph()
    {
        Coord2[][] loops =
        [
            [new(0d, 0d), new(220d, 0d), new(220d, 42d), new(48d, 42d),
             new(48d, 128d), new(220d, 128d), new(220d, 170d), new(0d, 170d)],
            [new(155d, 10d), new(173d, 8d), new(184d, 17d), new(180d, 31d), new(162d, 35d), new(149d, 24d)],
            [new(119d, 137d), new(132d, 134d), new(143d, 143d), new(138d, 157d), new(122d, 162d), new(109d, 151d)],
            [new(12d, 70d), new(27d, 67d), new(36d, 78d), new(32d, 94d), new(18d, 99d), new(9d, 85d)]
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(22d, 55d),
            new FillSettings(), MultiLoopRayCast(loops));
        Assert.NotNull(paths);

        var fixtureName = OperatingSystem.IsWindows()
            ? "concave-three-lobe-holes-0.8.0-windows.csv"
            : "concave-three-lobe-holes-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var caseFields = Assert.Single(fixture.Where(line => line.StartsWith("case,", StringComparison.Ordinal)))
            .Split(',');
        Assert.Equal(paths!.Count, int.Parse(caseFields[2], System.Globalization.CultureInfo.InvariantCulture));

        var pathRows = fixture.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        var curveRows = fixture.Where(line => line.StartsWith("curve,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var expectedCurves = int.Parse(pathRows[pathIndex][2], System.Globalization.CultureInfo.InvariantCulture);
            var curves = paths[pathIndex].ToCurves().ToArray();
            Assert.Equal(expectedCurves, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var fields = Assert.Single(curveRows.Where(row =>
                    int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture) == pathIndex
                    && int.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture) == curveIndex));
                var expected = fields.Skip(3).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var curve = curves[curveIndex];
                var control = curve.ControlPoints;
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    control.Control1.X, control.Control1.Y,
                    control.Control2.X, control.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }

        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths.Select((path, index) =>
            (Path: (IBezierPath<Coord2>)path, Label: index)));
        var graphCounts = Assert.Single(fixture.Where(line => line.StartsWith("graph_counts,", StringComparison.Ordinal)))
            .Split(',');
        var expectedPointCount = int.Parse(graphCounts[1], System.Globalization.CultureInfo.InvariantCulture);
        var expectedEdgeCount = int.Parse(graphCounts[2], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(expectedPointCount, (int)graph.NumPoints);
        Assert.Equal(expectedEdgeCount, graph.AllEdgeRefs().Count());
        var graphPoints = fixture.Where(line => line.StartsWith("graph_point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(expectedPointCount, graphPoints.Length);
        for (var pointIndex = 0; pointIndex < graphPoints.Length; pointIndex++)
        {
            var fields = graphPoints[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)pointIndex);
            Assert.InRange(Math.Abs(point.X - double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            Assert.InRange(Math.Abs(point.Y - double.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
        }

        var graphEdges = fixture.Where(line => line.StartsWith("graph_edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < expectedPointCount; pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            var expectedEdges = graphEdges.TryGetValue(pointIndex, out var rows) ? rows : [];
            Assert.Equal(expectedEdges.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
            {
                var fields = expectedEdges[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture), edge.Label);
                Assert.Equal(fields[8], edge.Kind.ToString());
                var controls = edge.ControlPoints;
                var actual = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - double.Parse(fields[coordinate + 4],
                        System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(231, 171));
        var topologyRows = fixture.Where(line => line.StartsWith("topology,", StringComparison.Ordinal));
        Assert.Equal(11, topologyRows.Count());
        foreach (var line in topologyRows)
        {
            var fields = line.Split(',');
            var x = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
            var y = int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(bool.Parse(fields[3]), ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    [WindowsLinuxFact]
    public void ConcaveCShapeWithThreeLobeHolesMatchesPinnedRustForSeedMatrix()
    {
        Coord2[][] loops =
        [
            [new(0d, 0d), new(220d, 0d), new(220d, 42d), new(48d, 42d),
             new(48d, 128d), new(220d, 128d), new(220d, 170d), new(0d, 170d)],
            [new(155d, 10d), new(173d, 8d), new(184d, 17d), new(180d, 31d), new(162d, 35d), new(149d, 24d)],
            [new(119d, 137d), new(132d, 134d), new(143d, 143d), new(138d, 157d), new(122d, 162d), new(109d, 151d)],
            [new(12d, 70d), new(27d, 67d), new(36d, 78d), new(32d, 94d), new(18d, 99d), new(9d, 85d)]
        ];
        Coord2[] seeds =
        [
            new(22d, 55d), new(22d, 115d), new(47d, 120d), new(5d, 85d),
            new(60d, 20d), new(100d, 20d), new(210d, 20d), new(160d, 39d),
            new(120d, 130d), new(200d, 150d), new(20d, 150d), new(40d, 68d),
            new(48d, 42d), new(48d, 128d), new(220d, 42d), new(220d, 128d),
            new(0d, 0d), new(155d, 10d), new(100d, 80d), new(230d, 80d),
            new(167d, 21d), new(127d, 148d), new(22d, 83d)
        ];

        var platform = OperatingSystem.IsLinux() ? "linux" : "windows";
        var fixtureName = $"concave-three-lobe-hole-seed-matrix-0.8.0-{platform}.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var caseRows = fixture.Where(line => line.StartsWith("case,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(seeds.Length, caseRows.Length);

        for (var seedIndex = 0; seedIndex < seeds.Length; seedIndex++)
        {
            var caseKey = $"seed-{seedIndex:D2}";
            var caseFields = Assert.Single(caseRows.Where(fields => fields[1] == caseKey));
            Assert.Equal(seeds[seedIndex].X, double.Parse(caseFields[3], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(seeds[seedIndex].Y, double.Parse(caseFields[4], System.Globalization.CultureInfo.InvariantCulture));

            var paths = PathConcaveFillAlgorithms.FloodFillConcave(seeds[seedIndex],
                new FillSettings(), MultiLoopRayCast(loops));
            Assert.NotNull(paths);
            AssertFillMatchesPinnedRustOutput(caseKey, paths!, fixture, new ContourSize(231, 171), 11);
        }
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ba")]
    public void DuplicateCoincidentConcaveHolesMatchPinnedRustOutput(string order)
    {
        Coord2[][] outerAndHoles =
        [
            [new(0d, 0d), new(190d, 0d), new(190d, 145d), new(155d, 142d),
             new(152d, 90d), new(129d, 88d), new(126d, 143d), new(82d, 146d),
             new(79d, 78d), new(52d, 75d), new(49d, 147d), new(0d, 150d)],
            [new(89d, 23d), new(104d, 25d), new(108d, 35d), new(99d, 42d), new(88d, 37d)],
            [new(89d, 23d), new(104d, 25d), new(108d, 35d), new(99d, 42d), new(88d, 37d)]
        ];
        var fixtureName = OperatingSystem.IsWindows()
            ? "concave-duplicate-hole-tie-0.8.0-windows.csv"
            : "concave-duplicate-hole-tie-0.8.0-linux.csv";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));

        var loops = order == "ab"
            ? outerAndHoles
            : [outerAndHoles[0], outerAndHoles[2], outerAndHoles[1]];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(25d, 50d),
            new FillSettings(), MultiLoopRayCast(loops));
        Assert.NotNull(paths);

        var caseRow = Assert.Single(fixture.Where(line => line.StartsWith($"case,{order},", StringComparison.Ordinal)))
            .Split(',');
        Assert.Equal(int.Parse(caseRow[2], System.Globalization.CultureInfo.InvariantCulture), paths!.Count);
        var pathRows = fixture.Where(line => line.StartsWith($"path,{order},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var expectedCount = int.Parse(pathRows[pathIndex][3], System.Globalization.CultureInfo.InvariantCulture);
            var curves = paths[pathIndex].ToCurves().ToArray();
            Assert.Equal(expectedCount, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var fields = Assert.Single(fixture.Where(line =>
                    line.StartsWith($"curve,{order},{pathIndex},{curveIndex},", StringComparison.Ordinal))).Split(',');
                var expected = fields.Skip(4).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var curve = curves[curveIndex];
                var control = curve.ControlPoints;
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    control.Control1.X, control.Control1.Y,
                    control.Control2.X, control.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }

        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths.Select((path, index) =>
            (Path: (IBezierPath<Coord2>)path, Label: index)));
        var counts = Assert.Single(fixture.Where(line => line.StartsWith($"graph_counts,{order},", StringComparison.Ordinal)))
            .Split(',');
        var pointCount = int.Parse(counts[2], System.Globalization.CultureInfo.InvariantCulture);
        var edgeCount = int.Parse(counts[3], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(pointCount, (int)graph.NumPoints);
        Assert.Equal(edgeCount, graph.AllEdgeRefs().Count());
        var points = fixture.Where(line => line.StartsWith($"graph_point,{order},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(pointCount, points.Length);
        for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
        {
            var fields = points[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)pointIndex);
            Assert.InRange(Math.Abs(point.X - double.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            Assert.InRange(Math.Abs(point.Y - double.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
        }

        var expectedEdges = fixture.Where(line => line.StartsWith($"graph_edge,{order},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            var expected = expectedEdges.TryGetValue(pointIndex, out var rows) ? rows : [];
            Assert.Equal(expected.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
            {
                var fields = expected[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture), edge.Label);
                Assert.Equal(fields[10], edge.Kind.ToString());
                var control = edge.ControlPoints;
                var actual = new[] { control.Control1.X, control.Control1.Y, control.Control2.X, control.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - double.Parse(fields[coordinate + 6],
                        System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(191, 151));
        var topologyRows = fixture.Where(line => line.StartsWith($"topology,{order},", StringComparison.Ordinal));
        Assert.Equal(7, topologyRows.Count());
        foreach (var line in topologyRows)
        {
            var fields = line.Split(',');
            Assert.Equal(bool.Parse(fields[4]), ContourQueries.PointIsInside(contour,
                new ContourPosition(int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture))));
        }
    }

    [Theory]
    [InlineData("gap-1e-1", "ab")]
    [InlineData("gap-1e-1", "ba")]
    [InlineData("gap-1e-3", "ab")]
    [InlineData("gap-1e-3", "ba")]
    [InlineData("gap-1e-5", "ab")]
    [InlineData("gap-1e-5", "ba")]
    public void NearEqualConcaveHolesMatchPinnedRustOutput(string variant, string order)
    {
        var gap = variant switch
        {
            "gap-1e-1" => 0.1d,
            "gap-1e-3" => 0.001d,
            "gap-1e-5" => 0.00001d,
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };
        Coord2[] outer =
        [
            new(0d, 0d), new(190d, 0d), new(190d, 145d), new(155d, 142d),
            new(152d, 90d), new(129d, 88d), new(126d, 143d), new(82d, 146d),
            new(79d, 78d), new(52d, 75d), new(49d, 147d), new(0d, 150d)
        ];
        Coord2[] holeA =
        [new(89d, 23d), new(104d, 25d), new(108d, 35d), new(99d, 42d), new(88d, 37d)];
        var holeB = holeA.Select(point => new Coord2(point.X + 20d + gap, point.Y)).ToArray();
        Coord2[][] loops = order == "ab" ? [outer, holeA, holeB] : [outer, holeB, holeA];
        var caseKey = $"{variant}-{order}";
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(25d, 50d),
            new FillSettings(), MultiLoopRayCast(loops));
        Assert.NotNull(paths);

        var platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"concave-near-equal-holes-0.8.0-{platform}.csv"));
        AssertFillMatchesPinnedRustOutput(caseKey, paths!, fixture, new ContourSize(191, 151), 6);
    }

    [WindowsLinuxTheory]
    [MemberData(nameof(NearEqualHoleSeedCases))]
    public void NearEqualConcaveHoleSeedsMatchPinnedRustOutput(string order, string seedName)
    {
        const double gap = 0.00001d;
        Coord2[] outer =
        [
            new(0d, 0d), new(190d, 0d), new(190d, 145d), new(155d, 142d),
            new(152d, 90d), new(129d, 88d), new(126d, 143d), new(82d, 146d),
            new(79d, 78d), new(52d, 75d), new(49d, 147d), new(0d, 150d)
        ];
        Coord2[] holeA =
        [new(89d, 23d), new(104d, 25d), new(108d, 35d), new(99d, 42d), new(88d, 37d)];
        var holeB = holeA.Select(point => new Coord2(point.X + 20d + gap, point.Y)).ToArray();
        Coord2[][] loops = order == "ab" ? [outer, holeA, holeB] : [outer, holeB, holeA];
        var seed = seedName switch
        {
            "filled-left" => new Coord2(25d, 50d),
            "hole-a" => new Coord2(98d, 32d),
            "hole-b" => new Coord2(118d + gap, 32d),
            "between-holes" => new Coord2(107.4d + gap / 2d, 32d),
            "hole-a-vertex" => new Coord2(108d, 35d),
            "hole-b-vertex" => new Coord2(128d + gap, 35d),
            "above-holes" => new Coord2(108d + gap / 2d, 48d),
            _ => throw new ArgumentOutOfRangeException(nameof(seedName))
        };
        var caseKey = $"gap-1e-5-{order}-{seedName}";
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(seed, new FillSettings(), MultiLoopRayCast(loops));
        Assert.NotNull(paths);

        var platform = OperatingSystem.IsLinux() ? "linux" : "windows";
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"concave-near-equal-holes-seeds-0.8.0-{platform}.csv"));
        AssertFillMatchesPinnedRustOutput(caseKey, paths!, fixture, new ContourSize(191, 151), 6);
    }

    private static void AssertFillMatchesPinnedRustOutput(string caseKey,
        IReadOnlyList<BezierPath<Coord2>> paths, string[] fixture, ContourSize contourSize, int topologyCount)
    {
        var caseRow = Assert.Single(fixture.Where(line => line.StartsWith($"case,{caseKey},", StringComparison.Ordinal)))
            .Split(',');
        Assert.Equal(int.Parse(caseRow[2], System.Globalization.CultureInfo.InvariantCulture), paths.Count);
        var pathRows = fixture.Where(line => line.StartsWith($"path,{caseKey},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var expectedCount = int.Parse(pathRows[pathIndex][3], System.Globalization.CultureInfo.InvariantCulture);
            var curves = paths[pathIndex].ToCurves().ToArray();
            Assert.Equal(expectedCount, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var fields = Assert.Single(fixture.Where(line =>
                    line.StartsWith($"curve,{caseKey},{pathIndex},{curveIndex},", StringComparison.Ordinal))).Split(',');
                var expected = fields.Skip(4).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var curve = curves[curveIndex];
                var control = curve.ControlPoints;
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    control.Control1.X, control.Control1.Y,
                    control.Control2.X, control.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }

        var graph = GraphPath<Coord2, int>.FromMergedPaths(paths.Select((path, index) =>
            (Path: (IBezierPath<Coord2>)path, Label: index)));
        var counts = Assert.Single(fixture.Where(line => line.StartsWith($"graph_counts,{caseKey},", StringComparison.Ordinal)))
            .Split(',');
        var pointCount = int.Parse(counts[2], System.Globalization.CultureInfo.InvariantCulture);
        var edgeCount = int.Parse(counts[3], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(pointCount, (int)graph.NumPoints);
        Assert.Equal(edgeCount, graph.AllEdgeRefs().Count());
        var points = fixture.Where(line => line.StartsWith($"graph_point,{caseKey},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(pointCount, points.Length);
        for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
        {
            var fields = points[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)pointIndex);
            Assert.InRange(Math.Abs(point.X - double.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            Assert.InRange(Math.Abs(point.Y - double.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
        }

        var expectedEdges = fixture.Where(line => line.StartsWith($"graph_edge,{caseKey},", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            var expected = expectedEdges.TryGetValue(pointIndex, out var rows) ? rows : [];
            Assert.Equal(expected.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
            {
                var fields = expected[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture), edge.Label);
                Assert.Equal(fields[10], edge.Kind.ToString());
                var control = edge.ControlPoints;
                var actual = new[] { control.Control1.X, control.Control1.Y, control.Control2.X, control.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - double.Parse(fields[coordinate + 6],
                        System.Globalization.CultureInfo.InvariantCulture)), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, contourSize);
        var topologyRows = fixture.Where(line => line.StartsWith($"topology,{caseKey},", StringComparison.Ordinal));
        Assert.Equal(topologyCount, topologyRows.Count());
        foreach (var line in topologyRows)
        {
            var fields = line.Split(',');
            Assert.Equal(bool.Parse(fields[4]), ContourQueries.PointIsInside(contour,
                new ContourPosition(int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture))));
        }
    }

    private static void AssertInputPolygonTopology(int caseIndex, Coord2[] vertices,
        IReadOnlyList<BezierPath<Coord2>> paths)
    {
        var width = (int)vertices.Max(point => point.X) + 1;
        var height = (int)vertices.Max(point => point.Y) + 1;
        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(width, height));
        var samples = caseIndex == 6
            ? from y in Enumerable.Range(178, 97).Where(y => (y - 178) % 4 == 0)
              from x in Enumerable.Range(252, 138).Where(x => (x - 252) % 4 == 0)
              select (X: x, Y: y)
            : from y in Enumerable.Range(2, height - 2).Where(y => (y - 2) % 3 == 0)
              from x in Enumerable.Range(2, width - 2).Where(x => (x - 2) % 3 == 0)
              select (X: x, Y: y);

        foreach (var (x, y) in samples)
        {
            var point = new Coord2(x, y);
            if (DistanceToPolygonBoundary(point, vertices) < 3d) continue;
            var expectedInside = PointIsInsidePolygon(point, vertices);
            var actualInside = ContourQueries.PointIsInside(contour, new ContourPosition(x, y));
            Assert.Equal(expectedInside, actualInside);
        }
    }

    private static double DistanceToCurves(Coord2 point, IEnumerable<Curve<Coord2>> curves)
    {
        var minimum = double.PositiveInfinity;
        foreach (var curve in curves)
        for (var sample = 0; sample <= 2000; sample++)
            minimum = Math.Min(minimum, point.DistanceTo(curve.PointAtPos(sample / 2000d)));
        return minimum;
    }
    private static bool PointIsInsidePolygon(Coord2 point, IReadOnlyList<Coord2> vertices)
    {
        var inside = false;
        var previous = vertices.Count - 1;
        for (var current = 0; current < vertices.Count; current++)
        {
            var a = vertices[current];
            var b = vertices[previous];
            if ((a.Y > point.Y) != (b.Y > point.Y)
                && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
            previous = current;
        }

        return inside;
    }

    private static double DistanceToPolygonBoundary(Coord2 point, IReadOnlyList<Coord2> vertices)
    {
        var minimum = double.PositiveInfinity;
        for (var index = 0; index < vertices.Count; index++)
        {
            var start = vertices[index];
            var edge = vertices[(index + 1) % vertices.Count] - start;
            var lengthSquared = edge.Dot(edge);
            var position = lengthSquared == 0d ? 0d : Math.Clamp((point - start).Dot(edge) / lengthSquared, 0d, 1d);
            minimum = Math.Min(minimum, point.DistanceTo(start + edge * position));
        }

        return minimum;
    }
    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> PolygonRayCast(IReadOnlyList<Coord2> vertices)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<(double Position, RayCollision<Coord2, int> Hit)>();
            for (var index = 0; index < vertices.Count; index++)
            {
                var start = vertices[index];
                var edge = vertices[(index + 1) % vertices.Count] - start;
                var delta = start - from;
                var determinant = ray.X * edge.Y - ray.Y * edge.X;
                if (Math.Abs(determinant) < 1e-12d) continue;

                var rayPosition = (delta.X * edge.Y - delta.Y * edge.X) / determinant;
                var edgePosition = (delta.X * ray.Y - delta.Y * ray.X) / determinant;
                if (edgePosition < -1e-12d || edgePosition > 1d + 1e-12d) continue;

                collisions.Add((rayPosition,
                    new RayCollision<Coord2, int>(from + ray * rayPosition, index)));
            }

            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> MultiLoopRayCast(
        IReadOnlyList<Coord2[]> loops)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<(double Position, RayCollision<Coord2, int> Hit)>();
            var edgeId = 0;
            foreach (var vertices in loops)
            {
                for (var index = 0; index < vertices.Length; index++, edgeId++)
                {
                    var start = vertices[index];
                    var edge = vertices[(index + 1) % vertices.Length] - start;
                    var delta = start - from;
                    var determinant = ray.X * edge.Y - ray.Y * edge.X;
                    if (Math.Abs(determinant) < 1e-12d) continue;

                    var rayPosition = (delta.X * edge.Y - delta.Y * edge.X) / determinant;
                    var edgePosition = (delta.X * ray.Y - delta.Y * ray.X) / determinant;
                    if (edgePosition < -1e-12d || edgePosition > 1d + 1e-12d) continue;

                    collisions.Add((rayPosition,
                        new RayCollision<Coord2, int>(from + ray * rayPosition, edgeId)));
                }
            }

            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };
}
