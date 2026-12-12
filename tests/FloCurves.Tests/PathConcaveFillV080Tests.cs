using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public class PathConcaveFillV080Tests
{
    [Fact]
    public void CircleRayCastHelperMatchesPinnedOriginAndOffsetCases()
    {
        var cast = CircleRayCast(new Coord2(0d, 0d), 5d);
        AssertCircleRayHits(cast(new Coord2(0d, 0d), new Coord2(1d, 1d)), new Coord2(0d, 0d),
            new Coord2(3.54d, 3.54d), new Coord2(-3.54d, -3.54d));
        AssertCircleRayHits(cast(new Coord2(1d, 1d), new Coord2(2d, 2d)), new Coord2(0d, 0d),
            new Coord2(3.54d, 3.54d), new Coord2(-3.54d, -3.54d));
        AssertCircleRayHits(cast(new Coord2(1d, 1d), new Coord2(1d, 2d)), new Coord2(0d, 0d));
        AssertCircleRayHits(cast(new Coord2(1d, 1d), new Coord2(2d, 1d)), new Coord2(0d, 0d));
    }

    [Fact]
    public void CircleRayCastHelperMatchesPinnedTranslatedCenterCases()
    {
        var center = new Coord2(10d, 10d);
        var cast = CircleRayCast(center, 5d);
        AssertCircleRayHits(cast(center, new Coord2(11d, 11d)), center,
            new Coord2(13.54d, 13.54d), new Coord2(6.46d, 6.46d));
        AssertCircleRayHits(cast(new Coord2(11d, 11d), new Coord2(12d, 12d)), center,
            new Coord2(13.54d, 13.54d), new Coord2(6.46d, 6.46d));
        AssertCircleRayHits(cast(new Coord2(11d, 11d), new Coord2(12d, 11d)), center);
    }

    [Fact]
    public void ConcaveCircleFloodFillPreservesPinnedRadius()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 50d;
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center, new FillSettings(), CircleRayCast(center, radius));

        var path = Assert.Single(paths!);
        if (OperatingSystem.IsWindows()) AssertCircleFillMatchesPinnedRust("center", paths!);
        foreach (var curve in path.ToCurves())
        for (var sample = 0; sample < 100; sample++)
            Assert.True(Math.Abs(curve.PointAtPos(sample / 100d).DistanceTo(center) - radius) < 1d);
    }

    [Fact]
    public void ConcaveFillSupportsCallerPathFactoriesAndEmptyOptionalResults()
    {
        var center = new Coord2(10d, 10d);
        var custom = PathConcaveFillAlgorithms.FloodFillConcave<RecordingPath, Coord2, int>(
            center, new FillSettings(), CircleRayCast(center, 50d));

        Assert.True(custom.HasValue);
        var customPaths = custom.Value.ToArray();
        var customPath = Assert.Single(customPaths);
        Assert.NotEmpty(customPath.Segments);

        var noHits = PathConcaveFillAlgorithms.FloodFillConcave<RecordingPath, Coord2, int>(center,
            new FillSettings(), static (_, _) => Array.Empty<RayCollision<Coord2, int>>());
        Assert.False(noHits.HasValue);
        Assert.Null(PathConcaveFillAlgorithms.FloodFillConcave(center, new FillSettings(),
            static (_, _) => Array.Empty<RayCollision<Coord2, int>>()));
    }

    [Fact]
    public void ConcaveOffsetCircleFloodFillPreservesPinnedRadius()
    {
        var center = new Coord2(10d, 10d);
        const double radius = 50d;
        var offsetCenter = center + new Coord2(1d, 0d);
        var outline = PathConcaveFillAlgorithms.TraceOutlineConcave(offsetCenter,
            new FillSettings(), CircleRayCast(center, radius));
        Assert.True(outline.Count > 8);
        Assert.All(outline, hit => Assert.True(Math.Abs(hit.Position.DistanceTo(center) - radius) < 1d));
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(offsetCenter, new FillSettings(), CircleRayCast(center, radius));

        var path = Assert.Single(paths!);
        if (OperatingSystem.IsWindows()) AssertCircleFillMatchesPinnedRust("offset", paths!);
        foreach (var curve in path.ToCurves())
        for (var sample = 0; sample < 100; sample++)
            Assert.True(Math.Abs(curve.PointAtPos(sample / 100d).DistanceTo(center) - radius) < 1d);
    }

    [Fact]
    public void ConcaveDoughnutFloodFillReturnsSeparateOuterAndInnerLoops()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"concave-doughnut-annulus-seed-0.8.0-{host}.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var caseRow = Assert.Single(rows.Where(row => row[0] == "case"));
        Assert.Equal("seed-annulus", caseRow[1]);

        var center = new Coord2(10d, 10d);
        var outer = CircleRayCast(center, 100d);
        var inner = CircleRayCast(center, 50d);
        IEnumerable<RayCollision<Coord2, int>> Doughnut(Coord2 from, Coord2 to)
            => outer(from, to).Concat(inner(from, to));
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(60d, 0d),
            new FillSettings(), Doughnut);

        Assert.NotNull(paths);
        Assert.Equal(int.Parse(caseRow[2], CultureInfo.InvariantCulture), paths!.Count);
        var pathRows = rows.Where(row => row[0] == "path")
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var expectedPath = pathRows[pathIndex];
            Assert.Equal(pathIndex, int.Parse(expectedPath[2], CultureInfo.InvariantCulture));
            var curves = paths[pathIndex].ToCurves().ToArray();
            var expectedCurves = rows.Where(row => row[0] == "curve" &&
                    int.Parse(row[2], CultureInfo.InvariantCulture) == pathIndex)
                .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(int.Parse(expectedPath[3], CultureInfo.InvariantCulture), curves.Length);
            Assert.Equal(expectedCurves.Length, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var curve = curves[curveIndex];
                var control = curve.ControlPoints;
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    control.Control1.X, control.Control1.Y,
                    control.Control2.X, control.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(curveIndex, int.Parse(expectedCurves[curveIndex][3], CultureInfo.InvariantCulture));
                var expectedValues = expectedCurves[curveIndex].Skip(4)
                    .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                Assert.Equal(actual.Length, expectedValues.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expectedValues[coordinate]), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(211, 211));
        var topology = rows.Where(row => row[0] == "topology").ToArray();
        Assert.Equal(5, topology.Length);
        foreach (var row in topology)
        {
            var x = int.Parse(row[2], CultureInfo.InvariantCulture);
            var y = int.Parse(row[3], CultureInfo.InvariantCulture);
            var expectedInside = bool.Parse(row[4]);
            Assert.Equal(expectedInside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    [Fact]
    public void ConcaveDoughnutRadialBoundarySeedsMatchPinnedRust()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "concave-doughnut-radial-boundary-seeds-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var cases = rows.Where(row => row[0] == "case").ToArray();
        Assert.Equal(6, cases.Length);

        var center = new Coord2(10d, 10d);
        var outer = CircleRayCast(center, 100d);
        var inner = CircleRayCast(center, 50d);
        IEnumerable<RayCollision<Coord2, int>> Doughnut(Coord2 from, Coord2 to)
            => outer(from, to).Concat(inner(from, to));

        foreach (var caseRow in cases)
        {
            var name = caseRow[1];
            var seed = new Coord2(double.Parse(caseRow[2], CultureInfo.InvariantCulture),
                double.Parse(caseRow[3], CultureInfo.InvariantCulture));
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(seed, new FillSettings(), Doughnut);
            Assert.NotNull(paths);
            Assert.Equal(int.Parse(caseRow[4], CultureInfo.InvariantCulture), paths!.Count);

            var pathRows = rows.Where(row => row[0] == "path" && row[1] == name)
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(paths.Count, pathRows.Length);
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var curves = paths[pathIndex].ToCurves().ToArray();
                var expectedCurves = rows.Where(row => row[0] == "curve" && row[1] == name &&
                        int.Parse(row[2], CultureInfo.InvariantCulture) == pathIndex)
                    .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
                Assert.Equal(int.Parse(pathRows[pathIndex][3], CultureInfo.InvariantCulture), curves.Length);
                Assert.Equal(expectedCurves.Length, curves.Length);
                for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
                {
                    var curve = curves[curveIndex];
                    var control = curve.ControlPoints;
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        control.Control1.X, control.Control1.Y,
                        control.Control2.X, control.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    Assert.Equal(curveIndex, int.Parse(expectedCurves[curveIndex][3], CultureInfo.InvariantCulture));
                    var expectedValues = expectedCurves[curveIndex].Skip(4)
                        .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(actual.Length, expectedValues.Length);
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expectedValues[coordinate]), 0d, 1e-6d);
                }
            }

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(211, 211));
            var topology = rows.Where(row => row[0] == "topology" && row[1] == name).ToArray();
            Assert.Equal(5, topology.Length);
            foreach (var row in topology)
            {
                var x = int.Parse(row[2], CultureInfo.InvariantCulture);
                var y = int.Parse(row[3], CultureInfo.InvariantCulture);
                Assert.Equal(bool.Parse(row[4]),
                    ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
            }
        }
    }

    [Fact]
    public void ConcaveDoughnutSeedInsideHoleMatchesPinnedRustOutput()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "concave-doughnut-hole-seed-0.8.0.csv");
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var caseRow = Assert.Single(rows.Where(row => row[0] == "case"));
        Assert.Equal("seed-center", caseRow[1]);
        Assert.Equal(1, int.Parse(caseRow[2], CultureInfo.InvariantCulture));
        var pathRow = Assert.Single(rows.Where(row => row[0] == "path"));
        Assert.Equal(0, int.Parse(pathRow[2], CultureInfo.InvariantCulture));

        var center = new Coord2(10d, 10d);
        var outer = CircleRayCast(center, 100d);
        var inner = CircleRayCast(center, 50d);
        IEnumerable<RayCollision<Coord2, int>> Doughnut(Coord2 from, Coord2 to)
            => outer(from, to).Concat(inner(from, to));

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center, new FillSettings(), Doughnut);

        var path = Assert.Single(paths!);
        var curves = path.ToCurves().ToArray();
        var expectedCurves = rows.Where(row => row[0] == "curve")
            .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(int.Parse(pathRow[3], CultureInfo.InvariantCulture), curves.Length);
        Assert.Equal(expectedCurves.Length, curves.Length);
        for (var index = 0; index < curves.Length; index++)
        {
            var curve = curves[index];
            var control = curve.ControlPoints;
            var actual = new[]
            {
                curve.StartPoint.X, curve.StartPoint.Y,
                control.Control1.X, control.Control1.Y,
                control.Control2.X, control.Control2.Y,
                curve.EndPoint.X, curve.EndPoint.Y
            };
            Assert.Equal(index, int.Parse(expectedCurves[index][3], CultureInfo.InvariantCulture));
            var expectedValues = expectedCurves[index].Skip(4)
                .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(actual.Length, expectedValues.Length);
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                Assert.InRange(Math.Abs(actual[coordinate] - expectedValues[coordinate]), 0d, 1e-6d);
        }

        var contour = PathContour<Coord2>.FromPath([path], new ContourSize(211, 211));
        var topology = rows.Where(row => row[0] == "topology").ToArray();
        Assert.Equal(5, topology.Length);
        foreach (var row in topology)
        {
            var x = int.Parse(row[2], CultureInfo.InvariantCulture);
            var y = int.Parse(row[3], CultureInfo.InvariantCulture);
            var expectedInside = bool.Parse(row[4]);
            Assert.Equal(expectedInside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    [Fact]
    public void ConcaveDoughnutWithSparseRayHitsStillFindsBothLoops()
    {
        var center = new Coord2(10d, 10d);
        var inner = CircleRayCast(center, 50d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> SparseDoughnut(Coord2 from, Coord2 to)
        {
            var innerHits = inner(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.1d || ray.Y / ray.X < 0.1d
                ? innerHits
                : innerHits.Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(60d, 0d),
            new FillSettings().WithStep(1d), SparseDoughnut);

        Assert.NotNull(paths);
        Assert.Equal(2, paths!.Count);
        AssertCurveRadius(paths[0], center, 100d, 5d);
        AssertCurveRadius(paths[1], center, 50d, 2d);
        if (OperatingSystem.IsWindows())
        {
            var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
                "concave-doughnut-sparse-rays-0.8.0-windows.csv");
            var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
            var caseRow = Assert.Single(rows.Where(row => row[0] == "case"));
            Assert.Equal("sparse-doughnut", caseRow[1]);
            Assert.Equal(paths.Count, int.Parse(caseRow[2], CultureInfo.InvariantCulture));

            var pathRows = rows.Where(row => row[0] == "path")
                .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(paths.Count, pathRows.Length);
            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var curves = paths[pathIndex].ToCurves().ToArray();
                var expectedCurves = rows.Where(row => row[0] == "curve"
                        && int.Parse(row[2], CultureInfo.InvariantCulture) == pathIndex)
                    .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
                Assert.Equal(pathIndex, int.Parse(pathRows[pathIndex][2], CultureInfo.InvariantCulture));
                Assert.Equal(int.Parse(pathRows[pathIndex][3], CultureInfo.InvariantCulture), curves.Length);
                Assert.Equal(expectedCurves.Length, curves.Length);
                for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
                {
                    var curve = curves[curveIndex];
                    var control = curve.ControlPoints;
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        control.Control1.X, control.Control1.Y,
                        control.Control2.X, control.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    Assert.Equal(curveIndex, int.Parse(expectedCurves[curveIndex][3], CultureInfo.InvariantCulture));
                    var expected = expectedCurves[curveIndex].Skip(4)
                        .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(actual.Length, expected.Length);
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                }
            }

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(211, 211));
            var topology = rows.Where(row => row[0] == "topology").ToArray();
            Assert.Equal(5, topology.Length);
            foreach (var row in topology)
            {
                var x = int.Parse(row[2], CultureInfo.InvariantCulture);
                var y = int.Parse(row[3], CultureInfo.InvariantCulture);
                Assert.Equal(bool.Parse(row[4]),
                    ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
            }
        }
    }

    [Fact]
    public void NanMinimumGapDoesNotRemoveSparseConcaveOutlineGaps()
    {
        var center = new Coord2(10d, 10d);
        var inner = CircleRayCast(center, 50d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> SparseDoughnut(Coord2 from, Coord2 to)
        {
            var innerHits = inner(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.1d || ray.Y / ray.X < 0.1d
                ? innerHits
                : innerHits.Concat(outerHits);
        }

        var start = center + new Coord2(60d, 0d);
        var withoutGapRemoval = PathConcaveFillAlgorithms.TraceOutlineConcave(start,
            new FillSettings().WithStep(1d).WithMinGap(null), SparseDoughnut);
        var withNanGap = PathConcaveFillAlgorithms.TraceOutlineConcave(start,
            new FillSettings().WithStep(1d).WithMinGap(double.NaN), SparseDoughnut);

        Assert.Equal(withoutGapRemoval.Select(hit => hit.Position), withNanGap.Select(hit => hit.Position));
    }

    [Fact]
    public void ConcaveFillWithUnreachableOuterRaysKeepsOnlyTheReachableCircle()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> PartiallyOccluded(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? enclosingHits
                : enclosingHits.Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center, new FillSettings(), PartiallyOccluded);

        var path = Assert.Single(paths!);
        AssertCurveRadius(path, center, 100d, 5d);
    }

    [Fact]
    public void ConcaveFillWithUnreachableOuterRaysSupportsOffsetStart()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> PartiallyOccluded(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? enclosingHits
                : enclosingHits.Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(50d, 70d),
            new FillSettings(), PartiallyOccluded);

        var path = Assert.Single(paths!);
        AssertCurveRadius(path, center, 100d, 5d);
    }

    [Fact]
    public void FillCircleWithoutEscapingGapsMatchesPinnedSourceCallback()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> LeaveVerticalGaps(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? enclosingHits
                : enclosingHits.Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center,
            new FillSettings(), LeaveVerticalGaps);

        var path = Assert.Single(paths!);
        AssertGapOmissionFillMatchesPinnedRust("circle-center", paths!);
        AssertCurveRadius(path, center, 100d, 5d);
    }

    [Fact]
    public void FillCircleWithoutEscapingGapsOffsetMatchesPinnedSourceCallback()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        IEnumerable<RayCollision<Coord2, int>> LeaveVerticalGaps(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? enclosingHits
                : enclosingHits.Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(50d, 70d),
            new FillSettings(), LeaveVerticalGaps);

        var path = Assert.Single(paths!);
        AssertGapOmissionFillMatchesPinnedRust("circle-offset", paths!);
        AssertCurveRadius(path, center, 100d, 5d);
    }

    [Fact]
    public void FillDoughnutWithoutEscapingGapsMatchesPinnedSourceCallback()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        var inner = CircleRayCast(center, 50d);
        IEnumerable<RayCollision<Coord2, int>> LeaveVerticalGaps(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var innerHits = inner(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? innerHits.Concat(enclosingHits)
                : innerHits.Concat(enclosingHits).Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(60d, 0d),
            new FillSettings(), LeaveVerticalGaps);

        Assert.NotNull(paths);
        Assert.Equal(2, paths!.Count);
        AssertGapOmissionFillMatchesPinnedRust("doughnut", paths);
        AssertCurveRadius(paths[0], center, 100d, 5d);
        AssertCurveRadius(paths[1], center, 50d, 2d);
    }

    [Fact]
    public void ConcaveDoughnutWithUnreachableOuterRaysKeepsInnerAndOuterLoops()
    {
        var center = new Coord2(10d, 10d);
        var enclosing = CircleRayCast(center, 200d);
        var outer = CircleRayCast(center, 100d);
        var inner = CircleRayCast(center, 50d);
        IEnumerable<RayCollision<Coord2, int>> PartiallyOccluded(Coord2 from, Coord2 to)
        {
            var enclosingHits = enclosing(from, to);
            var outerHits = outer(from, to);
            var innerHits = inner(from, to);
            var ray = to - from;
            return Math.Abs(ray.X / ray.Y) < 0.01d
                ? innerHits.Concat(enclosingHits)
                : innerHits.Concat(enclosingHits).Concat(outerHits);
        }

        var paths = PathConcaveFillAlgorithms.FloodFillConcave(center + new Coord2(60d, 0d),
            new FillSettings(), PartiallyOccluded);

        Assert.NotNull(paths);
        Assert.Equal(2, paths!.Count);
        AssertCurveRadius(paths[0], center, 100d, 5d);
        AssertCurveRadius(paths[1], center, 50d, 2d);
    }

    [Fact]
    public void ConcaveLShapeFloodFillMatchesPinnedRustCurveEndpoints()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 40d),
            new(40d, 40d), new(40d, 100d), new(0d, 100d)
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(20d, 20d),
            new FillSettings(), PolygonRayCast(vertices));
        var path = Assert.Single(paths!);
        var curves = path.ToCurves().ToArray();
        var expectedEnds = new (double X, double Y)[]
        {
            (0d, 3.5864241834267645d), (0d, 78.13571523331049d), (0d, 99.84447567540084d),
            (2.0353992546295707d, 100d), (16.06985201844263d, 100d), (20d, 100d),
            (37.96460074537043d, 100d), (40d, 99.84447567540202d), (40d, 49.93211525330982d),
            (40d, 40d), (88.96679524066055d, 40d), (99.84447567540202d, 40d),
            (100d, 27.879312268573095d), (100d, 2.0353992546295707d),
            (99.84447567540202d, 0d), (78.13571523331049d, 0d),
            (3.5864241834267645d, 0d), (0d, 0d)
        };

        Assert.Equal(expectedEnds.Length, curves.Length);
        for (var index = 0; index < curves.Length; index++)
        {
            Assert.InRange(Math.Abs(curves[index].EndPoint.X - expectedEnds[index].X), 0d, 1e-9d);
            Assert.InRange(Math.Abs(curves[index].EndPoint.Y - expectedEnds[index].Y), 0d, 1e-9d);
        }
    }

    [Fact]
    public void ConcaveUShapeFloodFillMatchesPinnedRustCurveEndpoints()
    {
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 100d), new(70d, 100d),
            new(70d, 30d), new(30d, 30d), new(30d, 100d), new(0d, 100d)
        ];
        var paths = PathConcaveFillAlgorithms.FloodFillConcave(new Coord2(15d, 60d),
            new FillSettings(), PolygonRayCast(vertices));
        var path = Assert.Single(paths!);
        var curves = path.ToCurves().ToArray();
        var expectedEnds = new (double X, double Y)[]
        {
            (0d, 72.31018186242986d), (0.687771147419074d, 100d), (2.866132655706206d, 100d),
            (11.060343865713467d, 100d), (15d, 100d), (27.13386734429372d, 100d),
            (29.312228852580926d, 100d), (30d, 39.77484129769918d), (30d, 31.93697382315912d),
            (30d, 30.20011811484949d), (53.97072602225512d, 30d), (57.85631417813534d, 30d),
            (68.21232158952304d, 30d), (69.77531461366927d, 30d), (70d, 48.3597184021055d),
            (70d, 94.7059343627962d), (71.11033921850856d, 100d), (86.88916853615838d, 100d),
            (99.59799252308814d, 100d), (100d, 92.32295179603176d), (100d, 52.224690131034d),
            (100d, 0.8666935618625349d), (96.90878143305306d, 0d), (70.73148004588676d, 0d),
            (12.052389013831974d, 0d), (0d, 0.11664324344870636d)
        };

        Assert.Equal(expectedEnds.Length, curves.Length);
        for (var index = 0; index < curves.Length; index++)
        {
            Assert.InRange(Math.Abs(curves[index].EndPoint.X - expectedEnds[index].X), 0d, 1e-9d);
            Assert.InRange(Math.Abs(curves[index].EndPoint.Y - expectedEnds[index].Y), 0d, 1e-9d);
        }
    }

    private static void AssertCircleFillMatchesPinnedRust(string caseName,
        IReadOnlyList<BezierPath<Coord2>> paths)
        => AssertFillMatchesPinnedRust("concave-circle-fills-0.8.0-windows.csv", caseName, paths);

    private static void AssertGapOmissionFillMatchesPinnedRust(string caseName,
        IReadOnlyList<BezierPath<Coord2>> paths)
    {
        var host = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsLinux() ? "linux" : null;
        if (host is not null)
            AssertFillMatchesPinnedRust($"concave-gap-omission-0.8.0-{host}.csv", caseName, paths);
    }

    private static void AssertFillMatchesPinnedRust(string fixtureName, string caseName,
        IReadOnlyList<BezierPath<Coord2>> paths)
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var rows = File.ReadLines(fixturePath).Select(line => line.Split(',')).ToArray();
        var caseRow = Assert.Single(rows.Where(row => row[0] == "case" && row[1] == caseName));
        Assert.Equal(paths.Count, int.Parse(caseRow[2], CultureInfo.InvariantCulture));

        var pathRows = rows.Where(row => row[0] == "path" && row[1] == caseName)
            .OrderBy(row => int.Parse(row[2], CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(paths.Count, pathRows.Length);
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var curves = paths[pathIndex].ToCurves().ToArray();
            var expectedCurves = rows.Where(row => row[0] == "curve" && row[1] == caseName
                    && int.Parse(row[2], CultureInfo.InvariantCulture) == pathIndex)
                .OrderBy(row => int.Parse(row[3], CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(pathIndex, int.Parse(pathRows[pathIndex][2], CultureInfo.InvariantCulture));
            Assert.Equal(int.Parse(pathRows[pathIndex][3], CultureInfo.InvariantCulture), curves.Length);
            Assert.Equal(expectedCurves.Length, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var curve = curves[curveIndex];
                var control = curve.ControlPoints;
                var actual = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    control.Control1.X, control.Control1.Y,
                    control.Control2.X, control.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(curveIndex, int.Parse(expectedCurves[curveIndex][3], CultureInfo.InvariantCulture));
                var expected = expectedCurves[curveIndex].Skip(4)
                    .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                Assert.Equal(actual.Length, expected.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            }
        }

        var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(211, 211));
        var topology = rows.Where(row => row[0] == "topology" && row[1] == caseName).ToArray();
        Assert.Equal(5, topology.Length);
        foreach (var row in topology)
        {
            var x = int.Parse(row[2], CultureInfo.InvariantCulture);
            var y = int.Parse(row[3], CultureInfo.InvariantCulture);
            Assert.Equal(bool.Parse(row[4]),
                ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    private static void AssertCurveRadius(BezierPath<Coord2> path, Coord2 center, double radius, double tolerance)
    {
        foreach (var curve in path.ToCurves())
        for (var sample = 0; sample < 100; sample++)
            Assert.True(Math.Abs(curve.PointAtPos(sample / 100d).DistanceTo(center) - radius) < tolerance);
    }

    private static void AssertCircleRayHits(IEnumerable<RayCollision<Coord2, int>> collisionSequence,
        Coord2 center, Coord2? firstExpected = null, Coord2? secondExpected = null)
    {
        var hits = collisionSequence.ToArray();
        Assert.Equal(2, hits.Length);
        Assert.All(hits, hit => Assert.True(Math.Abs(hit.Position.DistanceTo(center) - 5d) < 0.1d));
        if (firstExpected is { } first) Assert.True(hits[0].Position.DistanceTo(first) < 0.1d);
        if (secondExpected is { } second) Assert.True(hits[1].Position.DistanceTo(second) < 0.1d);
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> CircleRayCast(Coord2 center, double radius)
        => (from, to) =>
        {
            from -= center;
            to -= center;
            var dx = to.X - from.X;
            var dy = to.Y - from.Y;
            var dr = Math.Sqrt(dx * dx + dy * dy);
            var d = from.X * to.Y - to.X * from.Y;
            var root = Math.Sqrt(radius * radius * dr * dr - d * d);
            var xc1 = (d * dy + Math.CopySign(1d, dy) * dx * root) / (dr * dr);
            var xc2 = (d * dy - Math.CopySign(1d, dy) * dx * root) / (dr * dr);
            var yc1 = (-d * dx + Math.Abs(dy) * root) / (dr * dr);
            var yc2 = (-d * dx - Math.Abs(dy) * root) / (dr * dr);
            return new[]
            {
                new RayCollision<Coord2, int>(new Coord2(xc1, yc1) + center, 0),
                new RayCollision<Coord2, int>(new Coord2(xc2, yc2) + center, 0)
            };
        };

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> PolygonRayCast(IReadOnlyList<Coord2> vertices)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<RayCollision<Coord2, int>>();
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

                collisions.Add(new RayCollision<Coord2, int>(from + ray * rayPosition, index));
            }

            return collisions;
        };

    private sealed class RecordingPath : IBezierPathFactory<RecordingPath, Coord2>
    {
        private readonly BezierPath<Coord2> path;

        private RecordingPath(BezierPath<Coord2> path) => this.path = path;

        public Coord2 StartPoint => path.StartPoint;
        public IReadOnlyList<PathSegment<Coord2>> Segments => path.Segments;
        public IEnumerable<PathSegment<Coord2>> GetSegments() => path.GetSegments();
        public RecordingPath Clone() => new(path.Clone());

        public static RecordingPath FromPoints(Coord2 startPoint, IEnumerable<PathSegment<Coord2>> segments)
            => new(BezierPath<Coord2>.FromPoints(startPoint, segments));
    }
}
