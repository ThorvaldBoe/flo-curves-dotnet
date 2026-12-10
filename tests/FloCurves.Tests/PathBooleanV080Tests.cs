using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathBooleanV080Tests
{
    [Fact]
    public void EmptyPathBooleanInputsMatchPinnedV080ShortCircuitBehavior()
    {
        IBezierPath<Coord2> square = Rectangle(0d, 0d, 4d, 4d);
        IBezierPath<Coord2>[] empty = [];
        IBezierPath<Coord2>[] one = [square];

        void AssertCopied(IReadOnlyList<BezierPath<Coord2>> result)
        {
            var copied = Assert.Single(result);
            Assert.Equal(square.StartPoint, copied.StartPoint);
            Assert.Equal(square.Segments, copied.Segments);
        }

        Assert.Empty(PathBooleanOperations.PathAdd<Coord2>(empty, empty, 0.01d));
        Assert.Empty(PathBooleanOperations.PathIntersect<Coord2>(empty, empty, 0.01d));
        Assert.Empty(PathBooleanOperations.PathSubtract<Coord2>(empty, empty, 0.01d));

        // The pinned 0.8.0 add/intersect/subtract functions return the nonempty
        // operand whenever either input collection is empty.
        AssertCopied(PathBooleanOperations.PathAdd<Coord2>(empty, one, 0.01d));
        AssertCopied(PathBooleanOperations.PathAdd<Coord2>(one, empty, 0.01d));
        AssertCopied(PathBooleanOperations.PathIntersect<Coord2>(empty, one, 0.01d));
        AssertCopied(PathBooleanOperations.PathIntersect<Coord2>(one, empty, 0.01d));
        AssertCopied(PathBooleanOperations.PathSubtract<Coord2>(empty, one, 0.01d));
        AssertCopied(PathBooleanOperations.PathSubtract<Coord2>(one, empty, 0.01d));

        var noSubjectCut = PathBooleanOperations.PathCut<Coord2>(empty, one, 0.01d);
        Assert.Empty(noSubjectCut.InteriorPath);
        Assert.Empty(noSubjectCut.ExteriorPath);
        var noCutterCut = PathBooleanOperations.PathCut<Coord2>(one, empty, 0.01d);
        Assert.Empty(noCutterCut.InteriorPath);
        AssertCopied(noCutterCut.ExteriorPath);

        var noSubjectIntersection = PathBooleanOperations.PathFullIntersect<Coord2>(empty, one, 0.01d);
        Assert.Empty(noSubjectIntersection.IntersectingPath);
        Assert.Empty(noSubjectIntersection.ExteriorPath1);
        AssertCopied(noSubjectIntersection.ExteriorPath2);
        var noCutterIntersection = PathBooleanOperations.PathFullIntersect<Coord2>(one, empty, 0.01d);
        Assert.Empty(noCutterIntersection.IntersectingPath);
        AssertCopied(noCutterIntersection.ExteriorPath1);
        Assert.Empty(noCutterIntersection.ExteriorPath2);
    }

    private static void AssertPathsMatchPinnedOracle(IReadOnlyList<BezierPath<Coord2>> paths, string fixture)
    {
        const double coordinateTolerance = 1e-6d;
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var counts = lines[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal(paths.Count, int.Parse(counts[1], System.Globalization.CultureInfo.InvariantCulture));
        var pathRows = lines.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToDictionary(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
        var segmentRows = lines.Where(line => line.StartsWith("segment,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.OrderBy(fields => int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var path = paths[pathIndex];
            var pathFields = pathRows[pathIndex];
            Assert.Equal(5, pathFields.Length);
            Assert.InRange(path.StartPoint.DistanceTo(new Coord2(Number(pathFields[2]), Number(pathFields[3]))), 0d, 1e-6d);
            var expectedSegments = segmentRows[pathIndex];
            Assert.Equal(int.Parse(pathFields[4], System.Globalization.CultureInfo.InvariantCulture), path.Segments.Count);
            Assert.Equal(path.Segments.Count, expectedSegments.Length);
            var currentStart = path.StartPoint;
            for (var segmentIndex = 0; segmentIndex < path.Segments.Count; segmentIndex++)
            {
                var fields = expectedSegments[segmentIndex];
                Assert.Equal(11, fields.Length);
                var expected = fields.Skip(3).Select(Number).ToArray();
                var segment = path.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(expected.Length, actual.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.True(Math.Abs(actual[coordinate] - expected[coordinate]) <= coordinateTolerance,
                        $"Path {pathIndex}, segment {segmentIndex}, coordinate {coordinate}: expected {expected[coordinate]:R}, actual {actual[coordinate]:R}, tolerance {coordinateTolerance:R}.");
                currentStart = segment.EndPoint;
            }
        }
    }

    private static void AssertRingCrossbarMatchesPinnedOracle(
        IReadOnlyList<BezierPath<Coord2>> paths, string operation, string variant, string group)
    {
        const double coordinateTolerance = 1e-6d;
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "path-ring-crossbar-boolean-0.8.0-windows.csv"));
        static double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        var countRow = Assert.Single(lines.Where(line => line.StartsWith($"paths,{operation},{variant},{group},", StringComparison.Ordinal)))
            .Split(',');
        Assert.Equal(paths.Count, int.Parse(countRow[4], System.Globalization.CultureInfo.InvariantCulture));
        var pathRows = lines.Where(line => line.StartsWith($"path,{operation},{variant},{group},", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .ToDictionary(fields => int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture));
        var segmentRows = lines.Where(line => line.StartsWith($"segment,{operation},{variant},{group},", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => int.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture))
            .ToDictionary(groupRows => groupRows.Key, groupRows => groupRows
                .OrderBy(fields => int.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture)).ToArray());

        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            var path = paths[pathIndex];
            var pathFields = pathRows[pathIndex];
            Assert.InRange(path.StartPoint.DistanceTo(new Coord2(Number(pathFields[5]), Number(pathFields[6]))), 0d, coordinateTolerance);
            Assert.Equal(int.Parse(pathFields[7], System.Globalization.CultureInfo.InvariantCulture), path.Segments.Count);
            var expectedSegments = segmentRows[pathIndex];
            Assert.Equal(path.Segments.Count, expectedSegments.Length);
            var currentStart = path.StartPoint;
            for (var segmentIndex = 0; segmentIndex < path.Segments.Count; segmentIndex++)
            {
                var expected = expectedSegments[segmentIndex].Skip(6).Select(Number).ToArray();
                var segment = path.Segments[segmentIndex];
                var actual = new[] { currentStart.X, currentStart.Y, segment.Control1.X, segment.Control1.Y,
                    segment.Control2.X, segment.Control2.Y, segment.EndPoint.X, segment.EndPoint.Y };
                Assert.Equal(8, expected.Length);
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, coordinateTolerance);
                currentStart = segment.EndPoint;
            }
        }
    }

    private static BezierPath<Coord2> Rectangle(double left, double top, double right, double bottom)
        => BezierPathBuilder<Coord2>.Start(new(left, top))
            .LineTo(new(right, top)).LineTo(new(right, bottom)).LineTo(new(left, bottom)).LineTo(new(left, top)).Build();

    private static BezierPath<Coord2> Polygon(params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(points[0]);
        foreach (var point in points.Skip(1)) builder.LineTo(point);
        return builder.Build();
    }

    private static BezierPath<Coord2> RoundTripThroughSinglePrecision(BezierPath<Coord2> path)
    {
        static Coord2 ConvertPoint(Coord2 point)
            => new((double)(float)point.X, (double)(float)point.Y);
        var segments = path.Segments.Select(segment => new PathSegment<Coord2>(ConvertPoint(segment.Control1),
            ConvertPoint(segment.Control2), ConvertPoint(segment.EndPoint))).ToArray();
        return BezierPath<Coord2>.FromPoints(ConvertPoint(path.StartPoint), segments);
    }

    private static BezierPath<Coord2> PermutePath(IReadOnlyList<Coord2> points, bool forward, int startOffset = 0)
    {
        var builder = BezierPathBuilder<Coord2>.Start(points[startOffset]);
        for (var index = 1; index < points.Count; index++)
        {
            var sourceIndex = forward ? (startOffset + index) % points.Count : (startOffset + points.Count - index) % points.Count;
            builder.LineTo(points[sourceIndex]);
        }
        return builder.LineTo(points[startOffset]).Build();
    }

    [Fact]
    public void PathPermutationsPreserveClosedPolygonPointsInOrder()
    {
        Coord2[] points =
        [
            new(206d, 391d), new(206d, 63d), new(281d, 66d), new(281d, 320d),
            new(649d, 320d), new(649d, 63d), new(734d, 63d), new(734d, 391d)
        ];
        var expected = PermutePath(points, forward: true).Segments.ToArray();

        foreach (var forward in new[] { true, false })
        for (var startOffset = 0; startOffset < points.Length; startOffset++)
        {
            var permuted = PermutePath(points, forward, startOffset);
            var actual = permuted.Segments.ToArray();
            Assert.Equal(expected.Length, actual.Length);

            Assert.True(actual[^1].EndPoint.DistanceTo(permuted.StartPoint) <= 0.1d,
                $"Forward={forward}, startOffset={startOffset}: path must remain closed.");
            var firstIndex = Array.FindIndex(actual,
                segment => segment.EndPoint.DistanceTo(expected[0].EndPoint) <= 0.1d);
            Assert.True(firstIndex >= 0,
                $"Forward={forward}, startOffset={startOffset}: expected first endpoint {expected[0].EndPoint} was absent.");

            var matchesForward = Enumerable.Range(0, expected.Length).All(offset =>
            {
                var actualSegment = actual[(firstIndex + offset) % actual.Length];
                var expectedSegment = expected[offset];
                return actualSegment.Control1.DistanceTo(expectedSegment.Control1) <= 0.1d
                    && actualSegment.Control2.DistanceTo(expectedSegment.Control2) <= 0.1d
                    && actualSegment.EndPoint.DistanceTo(expectedSegment.EndPoint) <= 0.1d;
            });
            var matchesBackward = Enumerable.Range(0, expected.Length).All(offset =>
            {
                var actualSegment = actual[(firstIndex - offset + actual.Length) % actual.Length];
                var expectedSegment = expected[offset];
                var nextExpectedSegment = expected[(offset + 1) % expected.Length];
                return actualSegment.Control1.DistanceTo(nextExpectedSegment.Control2) <= 0.1d
                    && actualSegment.Control2.DistanceTo(nextExpectedSegment.Control1) <= 0.1d
                    && actualSegment.EndPoint.DistanceTo(expectedSegment.EndPoint) <= 0.1d;
            });
            Assert.True(matchesForward || matchesBackward,
                $"Forward={forward}, startOffset={startOffset}: segment control points and endpoints must match in cyclic forward or reversed order.");
        }
    }

    private static BezierPath<Coord2> CircleSlice(double centerX, double centerY, double innerRadius,
        double outerRadius, double startAngle, double endAngle, bool reverseDirection)
    {
        var innerStart = new Coord2(centerX + Math.Sin(startAngle) * innerRadius, centerY + Math.Cos(startAngle) * innerRadius);
        var outerStart = new Coord2(centerX + Math.Sin(startAngle) * outerRadius, centerY + Math.Cos(startAngle) * outerRadius);
        var outerEnd = new Coord2(centerX + Math.Sin(endAngle) * outerRadius, centerY + Math.Cos(endAngle) * outerRadius);
        var innerEnd = new Coord2(centerX + Math.Sin(endAngle) * innerRadius, centerY + Math.Cos(endAngle) * innerRadius);
        return reverseDirection
            ? Polygon(innerStart, innerEnd, outerEnd, outerStart, innerStart)
            : Polygon(innerStart, outerStart, outerEnd, innerEnd, innerStart);
    }

    private static BezierPath<Coord2> NarrowJitteredSpike(int numPoints, double xBand)
    {
        ulong state = 0x2545_F491_4F6C_DD1D;
        double NextJitter()
        {
            var value = state;
            value ^= value << 13;
            value ^= value >> 7;
            value ^= value << 17;
            state = value;
            return (value >> 11) / (double)(1UL << 53);
        }

        var builder = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d));
        for (var index = 0; index < numPoints; index++)
            builder.LineTo(new Coord2(NextJitter() * xBand, index * 0.5d + 1d));

        return builder.LineTo(new Coord2(xBand + 5d, numPoints * 0.5d + 1d))
            .LineTo(new Coord2(xBand + 5d, 0d))
            .LineTo(new Coord2(0d, 0d))
            .Build();
    }

    [Fact]
    public void PathAdditionHandlesManyNearAlignedJitteredPoints()
    {
        var spike = NarrowJitteredSpike(120, 0.05d);
        var other = Polygon(new Coord2(-1d, -1d), new Coord2(2d, -1d), new Coord2(2d, 70d),
            new Coord2(-1d, 70d), new Coord2(-1d, -1d));

        var combined = PathBooleanOperations.PathAdd<Coord2>([spike], [other], 0.01d);

        Assert.NotEmpty(combined);
    }

    [Fact]
    public void PathSubtractionHandlesManyNearAlignedJitteredPoints()
    {
        var spike = NarrowJitteredSpike(120, 0.05d);
        var other = Polygon(new Coord2(-1d, 10d), new Coord2(2d, 10d), new Coord2(2d, 40d),
            new Coord2(-1d, 40d), new Coord2(-1d, 10d));

        var combined = PathBooleanOperations.PathSubtract<Coord2>([spike], [other], 0.01d);

        Assert.NotEmpty(combined);
    }

    private static void AssertPathStarts(BezierPath<Coord2> path, Coord2[] expected)
    {
        var actual = path.ToCurves().Select(curve => curve.StartPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        var matches = Enumerable.Range(0, actual.Length).Any(offset =>
            Enumerable.Range(0, actual.Length).All(index => actual[(offset + index) % actual.Length].DistanceTo(expected[index]) <= 1e-9d)
            || Enumerable.Range(0, actual.Length).All(index =>
                actual[(offset - index + actual.Length) % actual.Length].DistanceTo(expected[index]) <= 1e-9d));
        Assert.True(matches, $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }

    private static BezierPath<Coord2> Circle(double centerX, double centerY, double radius)
        => new FloCurves.V0_8_0.Arc.Circle<Coord2>(new(centerX, centerY), radius).ToPath();

    private static GraphPath<Coord2, PathLabel> BuildOffsetCrossbarGraph(double right = 3.8d)
    {
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.7d);
        var crossbar = BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
            .LineTo(new(0.2d, 1.1d)).LineTo(new(right, 1.1d))
            .LineTo(new(right, 0.9d)).LineTo(new(0.2d, 0.9d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
        [
            (outer, new PathLabel(0)),
            (inner, new PathLabel(0)),
            (crossbar, new PathLabel(0))
        ]);
        graph.SelfCollide(0.01d);
        return graph;
    }

    [Theory]
    [InlineData(64d, 877d, false, true, 3)]
    [InlineData(64d, 877d, false, false, 3)]
    [InlineData(240d, 700d, false, true, 1)]
    [InlineData(240d, 700d, true, false, 1)]
    [InlineData(240d, 877d, false, true, 2)]
    [InlineData(240d, 877d, false, false, 2)]
    public void PathSubtractMatchesPinnedAlternatingRectangleCutCases(double left, double right,
        bool subjectForward, bool cutterForward, int expectedLoops)
    {
        Coord2[] subjectPoints = [new(left, 263d), new(right, 263d), new(right, 168d), new(left, 168d)];
        Coord2[] cutterPoints =
        [
            new(206d, 391d), new(206d, 63d), new(281d, 66d), new(281d, 320d),
            new(649d, 320d), new(649d, 63d), new(734d, 63d), new(734d, 391d)
        ];
        IBezierPath<Coord2>[] subject = [PermutePath(subjectPoints, subjectForward)];
        IBezierPath<Coord2>[] cutter = [PermutePath(cutterPoints, cutterForward)];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.1d);

        Assert.Equal(expectedLoops, result.Count);
    }


    [Fact]
    public void PathSubtractMatchesAllPinnedRectanglePermutationTwoCases()
    {
        Coord2[] subjectPoints =
        [
            new(64d, 263d), new(400d, 263d), new(877d, 263d), new(877d, 168d), new(64d, 168d)
        ];
        Coord2[] cutterPoints =
        [
            new(206d, 391d), new(206d, 63d), new(281d, 66d), new(281d, 320d),
            new(649d, 320d), new(649d, 63d), new(734d, 63d), new(734d, 391d)
        ];

        foreach (var subjectForward in new[] { true, false })
        foreach (var cutterForward in new[] { true, false })
        for (var subjectStart = 0; subjectStart < subjectPoints.Length; subjectStart++)
        for (var cutterStart = 0; cutterStart < cutterPoints.Length; cutterStart++)
        {
            IBezierPath<Coord2>[] subject = [PermutePath(subjectPoints, subjectForward, subjectStart)];
            IBezierPath<Coord2>[] cutter = [PermutePath(cutterPoints, cutterForward, cutterStart)];

            Assert.Equal(3, PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.1d).Count);
        }
    }


    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(false, 3)]
    public void PathSubtractMatchesPinnedCheckerboardRayCounts(bool forward, int startOffset)
    {
        Coord2[] outerPoints = [new(0d, 0d), new(10d, 0d), new(10d, 10d), new(0d, 10d)];
        IReadOnlyList<IBezierPath<Coord2>> board = [PermutePath(outerPoints, forward, startOffset)];

        for (var y = 0; y < 10; y++)
        for (var x = 0; x < 5; x++)
        {
            var left = (y % 2 == 0 ? 2 * x + 1 : 2 * x) * 1d;
            var square = Rectangle(left, y, left + 1d, y + 1d);
            board = PathBooleanOperations.PathSubtract<Coord2>(board, [square], 0.01d)
                .Cast<IBezierPath<Coord2>>().ToArray();
        }

        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
            board.Select(path => (path, new PathLabel(0))));
        var rowCrossings = Enumerable.Range(0, 10)
            .Select(y => graph.RayCollisions(new Coord2(0d, y + 0.5d), new Coord2(1d, y + 0.5d)).Count)
            .ToArray();
        var columnCrossings = Enumerable.Range(0, 10)
            .Select(x => graph.RayCollisions(new Coord2(x + 0.5d, 0d), new Coord2(x + 0.5d, 1d)).Count)
            .ToArray();

        Assert.Equal(Enumerable.Repeat(10, 10), rowCrossings);
        Assert.Equal(Enumerable.Repeat(10, 10), columnCrossings);
    }


    [Fact]
    public void PathSubtractMatchesAllPinnedCenterOverlapPermutations()
    {
        Coord2[] plusPoints =
        [
            new(0d, 10d), new(0d, 20d), new(10d, 20d), new(10d, 30d),
            new(20d, 30d), new(20d, 20d), new(30d, 20d), new(30d, 10d),
            new(20d, 10d), new(20d, 0d), new(10d, 0d), new(10d, 10d)
        ];
        Coord2[] centerPoints =
        [new(10d, 10d), new(10d, 20d), new(20d, 20d), new(20d, 10d)];

        foreach (var plusForward in new[] { true, false })
        foreach (var centerForward in new[] { true, false })
        for (var plusStart = 0; plusStart < plusPoints.Length; plusStart++)
        for (var centerStart = 0; centerStart < centerPoints.Length; centerStart++)
        {
            IBezierPath<Coord2>[] subject = [PermutePath(plusPoints, plusForward, plusStart)];
            IBezierPath<Coord2>[] cutter = [PermutePath(centerPoints, centerForward, centerStart)];
            var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.1d);

            Assert.True(result.Count is 2 or 4,
                $"Expected 2 or 4 loops for permutation {plusStart}/{centerStart}, directions {plusForward}/{centerForward}; got {result.Count}.");
        }
    }


    [Fact]
    public void PathSubtractMatchesAllPinnedRectanglePermutationOneCases()
    {
        Coord2[] subjectPoints = [new(64d, 263d), new(877d, 263d), new(877d, 168d), new(64d, 168d)];
        Coord2[] cutterPoints =
        [
            new(206d, 391d), new(206d, 63d), new(281d, 66d), new(281d, 320d),
            new(649d, 320d), new(649d, 63d), new(734d, 63d), new(734d, 391d)
        ];

        foreach (var subjectForward in new[] { true, false })
        foreach (var cutterForward in new[] { false, true })
        for (var subjectStart = 0; subjectStart < subjectPoints.Length; subjectStart++)
        for (var cutterStart = 0; cutterStart < cutterPoints.Length; cutterStart++)
        {
            IBezierPath<Coord2>[] subject = [PermutePath(subjectPoints, subjectForward, subjectStart)];
            IBezierPath<Coord2>[] cutter = [PermutePath(cutterPoints, cutterForward, cutterStart)];
            var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.1d);

            Assert.Equal(3, result.Count);
            Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
        }
    }


    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PathSubtractErasesCoincidentRectanglesAcrossAllWindingCombinations(bool reverseSubject, bool reverseCutter)
    {
        var subjectPath = Rectangle(1d, 1d, 5d, 5d);
        var cutterPath = Rectangle(1d, 1d, 5d, 5d);
        if (reverseSubject) subjectPath = subjectPath.Reversed();
        if (reverseCutter) cutterPath = cutterPath.Reversed();

        IBezierPath<Coord2>[] subject = [subjectPath];
        IBezierPath<Coord2>[] cutter = [cutterPath];
        Assert.Empty(PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PathSubtractErasesIdenticalMultiContourRectangularRegions(bool reverseCutterOrder)
    {
        var outer = Rectangle(1d, 1d, 5d, 5d);
        var inner = Polygon(new Coord2(1d, 1d), new Coord2(4d, 2d), new Coord2(4d, 4d),
            new Coord2(2d, 4d), new Coord2(2d, 2d));
        IBezierPath<Coord2>[] subject = [outer, inner];
        IBezierPath<Coord2>[] cutter = reverseCutterOrder ? [inner, outer] : [outer, inner];

        Assert.Empty(PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d));
    }

    [Fact]
    public void PathCutSplitsOverlappingRectanglesIntoInteriorAndExteriorLoops()
    {
        var cut = PathBooleanOperations.PathCut<Coord2>(
            new IBezierPath<Coord2>[] { Rectangle(5d, 5d, 10d, 10d) },
            new IBezierPath<Coord2>[] { Rectangle(7.5d, 7.5d, 15d, 15d) }, 0.01d);

        Assert.Single(cut.InteriorPath);
        Assert.Single(cut.ExteriorPath);
        Assert.Equal(4, cut.InteriorPath[0].Segments.Count);
        Assert.Equal(6, cut.ExteriorPath[0].Segments.Count);
    }

    [Fact]
    public void PathAddReturnsSingleUnionLoopForOverlappingRectangles()
    {
        var result = PathBooleanOperations.PathAdd<Coord2>(
            new IBezierPath<Coord2>[] { Rectangle(5d, 5d, 10d, 10d) },
            new IBezierPath<Coord2>[] { Rectangle(7.5d, 7.5d, 15d, 15d) }, 0.01d);

        Assert.Single(result);
        Assert.Equal(8, result[0].Segments.Count);
    }

    [Fact]
    public void PathAddMatchesPinnedOverlappingRectangleBoundaryOrder()
    {
        // Port of arithmetic_add.rs::rectangle_add.
        var first = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var second = Polygon(new(3d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 3d));
        var expected = new[]
        {
            new Coord2(5d, 1d), new(5d, 3d), new(7d, 3d), new(7d, 7d),
            new(3d, 7d), new(3d, 5d), new(1d, 5d), new(1d, 1d)
        };

        var result = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.01d);

        AssertPathStarts(Assert.Single(result), expected);
    }

    [Fact]
    public void PathIntersectAndSubtractRespectOverlappingRectangleBoundaries()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] second = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var subtraction = PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d);

        Assert.Single(intersection);
        Assert.Equal(4, intersection[0].Segments.Count);
        Assert.Single(subtraction);
        Assert.Equal(6, subtraction[0].Segments.Count);
    }

    [Fact]
    public void PathIntersectMatchesPinnedTwoDoughnutIntersectionOutput()
    {
        // Port of arithmetic_intersect.rs::intersect_two_doughnuts.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-intersect-doughnuts-0.8.0-windows.csv"
            : "path-intersect-doughnuts-0.8.0-linux.csv";

        AssertPathsMatchPinnedOracle(result, fixture);
    }
    [Fact]
    public void PathIntersectReturnsPinnedIdenticalCircle()
    {
        // Port of arithmetic_intersect.rs::fintersect_two_fully_overlapping_circles.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-intersect-identical-circles-0.8.0-windows.csv"
            : "path-intersect-identical-circles-0.8.0-linux.csv";

        AssertPathsMatchPinnedOracle(result, fixture);
    }
    [Fact]
    public void PathArithmeticHandlesCoincidentRectangles()
    {
        IBezierPath<Coord2>[] first = [Rectangle(1d, 1d, 5d, 5d)];
        IBezierPath<Coord2>[] second = [Rectangle(1d, 1d, 5d, 5d)];

        var union = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);
        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var subtraction = PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d);

        Assert.Single(union);
        Assert.Equal(4, union[0].Segments.Count);
        Assert.Single(intersection);
        Assert.Equal(4, intersection[0].Segments.Count);
        Assert.Empty(subtraction);
    }

    [Fact]
    public void SharedBoundaryCrossbarBooleansMatchPinnedRustGeometry()
    {
        IBezierPath<Coord2>[] outer = [Rectangle(0d, 0d, 4d, 4d)];
        IBezierPath<Coord2>[] attachedBar = [Rectangle(1d, 2d, 3d, 4d)];

        AssertPathsMatchPinnedOracle(PathBooleanOperations.PathAdd<Coord2>(outer, attachedBar, 0.01d),
            "path-shared-edge-add-0.8.0.csv");
        AssertPathsMatchPinnedOracle(PathBooleanOperations.PathIntersect<Coord2>(outer, attachedBar, 0.01d),
            "path-shared-edge-intersect-0.8.0.csv");
        AssertPathsMatchPinnedOracle(PathBooleanOperations.PathSubtract<Coord2>(outer, attachedBar, 0.01d),
            "path-shared-edge-subtract-0.8.0.csv");
    }

    [Fact]
    public void SharedBoundaryCrossbarBooleansMatchAcrossOperandAndWindingPermutations()
    {
        foreach (var swapOperands in new[] { false, true })
        foreach (var reverseOuter in new[] { false, true })
        foreach (var reverseBar in new[] { false, true })
        {
            var outerPath = Rectangle(0d, 0d, 4d, 4d);
            var barPath = Rectangle(1d, 2d, 3d, 4d);
            if (reverseOuter) outerPath = outerPath.Reversed();
            if (reverseBar) barPath = barPath.Reversed();

            IBezierPath<Coord2>[] first = [swapOperands ? barPath : outerPath];
            IBezierPath<Coord2>[] second = [swapOperands ? outerPath : barPath];

            AssertPathsMatchPinnedOracle(PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d),
                swapOperands ? "path-shared-edge-add-reversed-order-0.8.0.csv" : "path-shared-edge-add-0.8.0.csv");
            AssertPathsMatchPinnedOracle(PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d),
                swapOperands ? "path-shared-edge-intersect-reversed-order-0.8.0.csv" : "path-shared-edge-intersect-0.8.0.csv");
            AssertPathsMatchPinnedOracle(PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d),
                swapOperands ? "path-shared-edge-subtract-reversed-order-0.8.0.csv" : "path-shared-edge-subtract-0.8.0.csv");
        }
    }

    [Fact]
    public void RingCrossbarBooleansAndFullIntersectionMatchPinnedRustAcrossOrderAndWinding()
    {
        foreach (var (variant, swapOperands, reverseWinding) in new[]
        {
            ("forward", false, false),
            ("swapped", true, false),
            ("reversed", false, true),
            ("reversed_swapped", true, true)
        })
        {
            var outer = Rectangle(0d, 0d, 10d, 10d);
            var inner = Rectangle(3d, 3d, 7d, 7d).Reversed();
            var crossbar = Rectangle(-1d, 4d, 11d, 6d);
            if (reverseWinding)
            {
                outer = outer.Reversed();
                inner = inner.Reversed();
                crossbar = crossbar.Reversed();
            }

            IBezierPath<Coord2>[] ring = [outer, inner];
            IBezierPath<Coord2>[] bar = [crossbar];
            var first = swapOperands ? bar : ring;
            var second = swapOperands ? ring : bar;

            AssertRingCrossbarMatchesPinnedOracle(
                PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d), "add", variant, "R");
            AssertRingCrossbarMatchesPinnedOracle(
                PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d), "intersect", variant, "R");
            AssertRingCrossbarMatchesPinnedOracle(
                PathBooleanOperations.PathSubtract<Coord2>(first, second, 0.01d), "subtract", variant, "R");

            var full = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.01d);
            AssertRingCrossbarMatchesPinnedOracle(full.IntersectingPath, "full_intersect", variant, "I");
            AssertRingCrossbarMatchesPinnedOracle(full.ExteriorPath1, "full_intersect", variant, "A");
            AssertRingCrossbarMatchesPinnedOracle(full.ExteriorPath2, "full_intersect", variant, "B");
        }
    }

    [Fact]
    public void PathFullIntersectReturnsOverlapAndBothRemainders()
    {
        IBezierPath<Coord2>[] first = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] second = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.01d);

        Assert.Single(result.IntersectingPath);
        Assert.Equal(4, result.IntersectingPath[0].Segments.Count);
        Assert.Single(result.ExteriorPath1);
        Assert.Equal(6, result.ExteriorPath1[0].Segments.Count);
        Assert.Single(result.ExteriorPath2);
        Assert.Equal(6, result.ExteriorPath2[0].Segments.Count);
    }

    [Fact]
    public void PathAddChainCombinesThreePathSets()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Rectangle(0d, 0d, 4d, 4d) },
            new IBezierPath<Coord2>[] { Rectangle(3d, 0d, 7d, 4d) },
            new IBezierPath<Coord2>[] { Rectangle(6d, 0d, 10d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(12, result[0].Segments.Count);
    }

    [Fact]
    public void PathCombinationEvaluatesNestedAddAndSubtractExpressions()
    {
        var first = new PathCombinePaths<Coord2>([Rectangle(5d, 5d, 10d, 10d)]);
        var second = new PathCombinePaths<Coord2>([Rectangle(7.5d, 7.5d, 15d, 15d)]);
        var third = new PathCombinePaths<Coord2>([Rectangle(8d, 8d, 9d, 9d)]);
        var expression = new PathCombineSubtract<Coord2>([new PathCombineAdd<Coord2>([first, second]), third]);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.Equal(8, result[0].Segments.Count);
        Assert.Equal(4, result[1].Segments.Count);
    }

    [Fact]
    public void PathCombinationAddsTwoOverlappingCirclesWithPinnedBoundaryCounts()
    {
        // Port of arithmetic_add.rs::add_two_overlapping_circles_via_combination_chain.
        var first = new PathCombinePaths<Coord2>([Circle(5d, 5d, 4d)]);
        var second = new PathCombinePaths<Coord2>([Circle(7d, 5d, 4d)]);
        var expression = new PathCombineAdd<Coord2>([first, second]);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-overlapping-circles-0.8.0-windows.csv"
            : "path-add-combination-overlap-0.8.0-linux.csv");
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected combination-chain union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathCombinationAddsFourOverlappingCirclesIntoOneLoop()
    {
        // Port of arithmetic_add.rs::add_series_of_circles_via_combination_chain.
        var operands = Enumerable.Range(0, 4)
            .Select(index => (PathCombine<Coord2>)new PathCombinePaths<Coord2>([Circle(5d + index * 2d, 4d, 4d)]))
            .ToArray();
        var expression = new PathCombineAdd<Coord2>(operands);

        var result = PathCombination.CombinePaths(expression, 0.01d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-combination-series-0.8.0-windows.csv"
            : "path-add-combination-series-0.8.0-linux.csv");
    }

    [Fact]
    public void RemoveInteriorPointsFillsTheCenterOfNestedLoops()
    {
        IBezierPath<Coord2>[] rings = [Circle(2d, 2d, 2d), Circle(2d, 2d, 1.5d)];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(rings, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        var expectedSegments = rings[0].Segments
            .Select(segment => (segment.Control1, segment.Control2, segment.EndPoint)).ToArray();
        PathCheckHelpersV080Tests.AssertPointsInOrder(result[0], expectedSegments, 0.01d);
    }

    [Fact]
    public void RemoveInteriorPointsLeavesASingleCircleUnchanged()
    {
        // Port of arithmetic_add.rs::remove_interior_from_circle_removes_nothing.
        IBezierPath<Coord2>[] source = [Circle(2d, 2d, 2d)];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(source, 0.1d);

        var output = Assert.Single(result);
        Assert.Equal(source[0].Segments.Count, output.Segments.Count);
        AssertPathStarts(output, source[0].Segments.Select(segment => segment.EndPoint).ToArray());
    }

    [Fact]
    public void RemoveOverlappedPointsPreservesEvenOddNestedLoops()
    {
        // Port of arithmetic_add.rs::remove_overlapped_for_ring_does_not_remove_center.
        IBezierPath<Coord2>[] rings = [Circle(2d, 2d, 2d), Circle(2d, 2d, 1.5d)];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(rings, 0.01d);

        Assert.Equal(2, result.Count);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-remove-nested-rings-0.8.0-windows.csv"
            : "path-remove-nested-rings-0.8.0-linux.csv");
        for (var index = 0; index < rings.Length; index++)
        {
            Assert.Equal(4, result[index].Segments.Count);
            AssertPathStarts(result[index], rings[index].Segments.Select(segment => segment.EndPoint).ToArray());
        }
    }

    [Fact]
    public void RemoveInteriorPointsCleansASelfIntersectingPolygon()
    {
        // Port of arithmetic_add.rs::remove_interior_points_basic.
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.1d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-remove-interior-spike-0.8.0-windows.csv"
            : "path-remove-interior-spike-0.8.0-linux.csv");
        Assert.Equal(5, result[0].Segments.Count);
        var expected = new[]
        {
            new Coord2(1d, 1d), new(1d, 5d), new(5d, 5d), new(5d, 1d), new(3d, 3d)
        };
        var outputPoints = result[0].Segments.Select(segment => segment.EndPoint).ToArray();
        foreach (var point in outputPoints)
            Assert.Contains(expected, source => source.DistanceTo(point) < 0.1d);
        foreach (var source in expected)
            Assert.Contains(outputPoints, point => source.DistanceTo(point) < 0.1d);
    }

    [Fact]
    public void RemoveInteriorPointsHealsTheRingAroundAnOverlappingCrossbar()
    {
        var outer = Circle(2d, 2d, 2d);
        IBezierPath<Coord2>[] shapes =
        [
            outer,
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 1.9d))
                .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d))
                .LineTo(new(3.8d, 1.9d)).LineTo(new(0.2d, 1.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-remove-overlapping-crossbar-0.8.0-windows.csv"
            : "path-remove-overlapping-crossbar-0.8.0-linux.csv");
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.Contains(outer.Segments, segment => segment.EndPoint.DistanceTo(point) < 0.01d);
    }

    [Fact]
    public void RemoveInteriorPointsIsStableWhenCrossbarWindingIsReversed()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(3.8d, 1.9d))
                .LineTo(new(3.8d, 2.1d)).LineTo(new(0.2d, 2.1d))
                .LineTo(new(0.2d, 1.9d)).LineTo(new(3.8d, 1.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-remove-overlapping-crossbar-0.8.0-windows.csv"
            : "path-remove-overlapping-crossbar-0.8.0-linux.csv");
        Assert.Equal(4, result[0].Segments.Count);
    }
    [Fact]
    public void RemoveInteriorPointsKeepsTheOuterRingAcrossCrossingCrossbars()
    {
        // Port of arithmetic_add.rs::remove_interior_for_ring_with_cross_removes_center.
        var outer = Circle(2d, 2d, 2d);
        var inner = Circle(2d, 2d, 1.5d);
        var horizontal = BezierPathBuilder<Coord2>.Start(new(0.2d, 1.9d))
            .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d)).LineTo(new(3.8d, 1.9d))
            .Build();
        var vertical = BezierPathBuilder<Coord2>.Start(new(1.9d, 0.2d))
            .LineTo(new(2.1d, 0.2d)).LineTo(new(2.1d, 3.8d)).LineTo(new(1.9d, 3.8d))
            .Build();

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(
            [outer, inner, horizontal, vertical], 0.01d);

        Assert.Single(result);
        var actual = result[0].Segments.Select(segment => segment.EndPoint).ToArray();
        var expected = outer.Segments.Select(segment => segment.EndPoint).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        foreach (var point in expected)
            Assert.Contains(actual, resultPoint => resultPoint.DistanceTo(point) < 0.01d);
    }

    [Fact]
    public void RemoveOverlappedPointsSplitsRingAndCrossbarIntoFiveLoops()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 1.9d))
                .LineTo(new(0.2d, 2.1d)).LineTo(new(3.8d, 2.1d))
                .LineTo(new(3.8d, 1.9d)).LineTo(new(0.2d, 1.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(shapes, 0.01d);

        var fixture = OperatingSystem.IsWindows()
            ? "path-crossbar-overlap-0.8.0-windows.csv"
            : "path-crossbar-overlap-0.8.0-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        Assert.Equal("count,5", lines[0]);
        Assert.Equal(5, result.Count);
        var pathRows = lines.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToDictionary(fields => int.Parse(fields[1]), fields => fields);
        var segmentRows = lines.Where(line => line.StartsWith("segment,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1]))
            .ToDictionary(group => group.Key, group => group.OrderBy(fields => int.Parse(fields[2])).ToArray());
        for (var pathIndex = 0; pathIndex < result.Count; pathIndex++)
        {
            var expectedPath = pathRows[pathIndex];
            var expectedStart = new Coord2(double.Parse(expectedPath[2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(expectedPath[3], System.Globalization.CultureInfo.InvariantCulture));
            var actualPath = result[pathIndex];
            Assert.InRange(actualPath.StartPoint.DistanceTo(expectedStart), 0d, 1e-6d);
            Assert.Equal(int.Parse(expectedPath[4]), actualPath.Segments.Count);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < actualPath.Segments.Count; segmentIndex++)
            {
                var fields = segmentRows[pathIndex][segmentIndex];
                Assert.Equal(11, fields.Length);
                var expected = fields.Skip(3).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart, segment.Control1, segment.Control2, segment.EndPoint }
                    .SelectMany(point => new[] { point.X, point.Y }).ToArray();
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }

    [Fact]
    public void RemoveOverlappedPointsKeepsAFloatingCrossbarAsThreeLoops()
    {
        // Port of arithmetic_add.rs::remove_overlapped_for_ring_with_crossbar_in_space.
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.5d),
            BezierPathBuilder<Coord2>.Start(new(1.6d, 0.9d))
                .LineTo(new(1.6d, 1.1d)).LineTo(new(2.4d, 1.1d))
                .LineTo(new(2.4d, 0.9d)).LineTo(new(1.6d, 0.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveOverlappedPoints<Coord2>(shapes, 0.01d);

        Assert.Equal(3, result.Count);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-remove-floating-crossbar-0.8.0-windows.csv"
            : "path-remove-floating-crossbar-0.8.0-linux.csv");
    }

    [Fact]
    public void RemoveInteriorPointsHandlesAnOffsetCrossbarWithoutDuplicateIntersections()
    {
        var graph = BuildOffsetCrossbarGraph();
        graph.Round(0.01d);

        var allPoints = Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.PointPosition((nuint)index)).ToArray();
        for (var pointIndex = 0; pointIndex < allPoints.Length; pointIndex++)
            for (var compareIndex = 0; compareIndex < allPoints.Length; compareIndex++)
                if (compareIndex != pointIndex)
                    Assert.True(allPoints[pointIndex].DistanceTo(allPoints[compareIndex]) >= 0.01d,
                        $"Graph points {pointIndex} and {compareIndex} are closer than the 0.01 tolerance.");

        graph.SetExteriorByRemovingInteriorPoints();
        Assert.Single(graph.ExteriorPaths());

        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.7d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
                .LineTo(new(0.2d, 1.1d)).LineTo(new(3.8d, 1.1d))
                .LineTo(new(3.8d, 0.9d)).LineTo(new(0.2d, 0.9d)).Build()
        ];
        var removed = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d);
        Assert.Single(removed);
        AssertPathsMatchPinnedOracle(removed, OperatingSystem.IsWindows()
            ? "path-remove-offset-crossbar-0.8.0-windows.csv"
            : "path-remove-offset-crossbar-0.8.0-linux.csv");
    }

    [Fact]
    public void RemoveInteriorPointsHandlesOffsetCrossbarTouchingOuterBoundary()
    {
        // Port of arithmetic_add.rs::remove_interior_for_ring_with_offset_crossbar_removes_center_2.
        var outer = Circle(2d, 2d, 2d);
        IBezierPath<Coord2>[] shapes =
        [
            outer,
            Circle(2d, 2d, 1.7d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
                .LineTo(new(0.2d, 1.1d)).LineTo(new(4d, 1.1d))
                .LineTo(new(4d, 0.9d)).LineTo(new(0.2d, 0.9d)).Build()
        ];

        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d);

        var output = Assert.Single(result);
        var fixture = OperatingSystem.IsWindows()
            ? "path-crossbar-boundary-0.8.0-windows.csv"
            : "path-crossbar-boundary-0.8.0-linux.csv";
        var expectedLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        Assert.Equal("count,12", expectedLines[0]);
        Assert.Equal(expectedLines.Length - 1, output.Segments.Count);
        var currentStart = output.StartPoint;
        for (var index = 0; index < output.Segments.Count; index++)
        {
            var fields = expectedLines[index + 1].Split(',');
            Assert.Equal(9, fields.Length);
            var expected = fields.Skip(1).Select(value => double.Parse(value,
                System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var segment = output.Segments[index];
            var actual = new[] { currentStart, segment.Control1, segment.Control2, segment.EndPoint }
                .SelectMany(point => new[] { point.X, point.Y }).ToArray();
            for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
            currentStart = segment.EndPoint;
        }
    }

    [Fact]
    public void OffsetCrossbarGraphRoundMatchesPinnedNoOpBehavior()
    {
        var graph = BuildOffsetCrossbarGraph();
        var pointsBefore = Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.PointPosition((nuint)index)).ToArray();
        var controlsBefore = graph.AllEdges().Select(edge => edge.ControlPoints).ToArray();

        graph.Round(0.01d);

        Assert.Equal(pointsBefore, Enumerable.Range(0, checked((int)graph.NumPoints)).Select(index => graph.PointPosition((nuint)index)));
        Assert.Equal(controlsBefore, graph.AllEdges().Select(edge => edge.ControlPoints));
    }

    [Fact]
    public void OffsetCrossbarRayCaseKeepsSixIntersectionsAfterGraphRounding()
    {
        var graph = BuildOffsetCrossbarGraph();
        graph.Round(0.01d);

        var hits = graph.RayCollisions(
            new(0.3853378796624052d, 0.7560017173290998d),
            new(0.385337879662404d, 1.0999999999999999d));

        Assert.Equal(6, hits.Count);
    }

    [Fact]
    public void RemoveInteriorPointsHandlesLongerOffsetCrossbar()
    {
        IBezierPath<Coord2>[] shapes =
        [
            Circle(2d, 2d, 2d),
            Circle(2d, 2d, 1.7d),
            BezierPathBuilder<Coord2>.Start(new(0.2d, 0.9d))
                .LineTo(new(0.2d, 1.1d)).LineTo(new(4d, 1.1d))
                .LineTo(new(4d, 0.9d)).LineTo(new(0.2d, 0.9d)).Build()
        ];

        Assert.Single(PathBooleanOperations.PathRemoveInteriorPoints<Coord2>(shapes, 0.01d));
    }

    [Fact]
    public void PathFullIntersectSplitsPartiallyOverlappingCircles()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-circles-0.8.0-windows.csv"
            : "path-full-intersect-circles-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void PathFullIntersectReturnsNestedCircleRemainderAsTwoLoops()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 3.5d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-nested-forward-0.8.0-windows.csv"
            : "path-full-intersect-nested-forward-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void PathFullIntersectSeparatesDisjointCirclesIntoTheirSourceRemainders()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(15d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-disjoint-0.8.0-windows.csv"
            : "path-full-intersect-disjoint-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void PathFullIntersectAssignsNestedCircleRemainderToSecondInput()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 3.5d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-nested-reverse-0.8.0-windows.csv"
            : "path-full-intersect-nested-reverse-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void PathFullIntersectReturnsIdenticalCircleAsOnlyTheSharedPath()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-identical-0.8.0-windows.csv"
            : "path-full-intersect-identical-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void PathFullIntersectKeepsSixteenSlicesAfterSinglePrecisionRemainderRoundTrips()
    {
        const double centerX = 500d;
        const double centerY = 500d;
        IReadOnlyList<BezierPath<Coord2>> remaining = [new FloCurves.V0_8_0.Arc.Circle<Coord2>(new(centerX, centerY), 116d).ToPath()];
        var slices = new List<BezierPath<Coord2>>();

        for (var sliceIndex = 0; sliceIndex < 16; sliceIndex++)
        {
            var middleAngle = Math.PI * 2d / 16d * sliceIndex;
            var startAngle = middleAngle - Math.PI * 2d / 32d;
            var endAngle = middleAngle + Math.PI * 2d / 32d;
            var fragment = CircleSlice(centerX, centerY, 16d, 300d, startAngle, endAngle, reverseDirection: true);

            // Match the pinned Rust fixture's direct line-vs-remainder collision checks
            // before running the full path boolean operation.
            var innerStart = fragment.StartPoint;
            var innerEnd = fragment.Segments[0].EndPoint;
            var outerEnd = fragment.Segments[1].EndPoint;
            var outerStart = fragment.Segments[2].EndPoint;
            var expectedRadialEdges = new[] { (innerStart, outerStart), (outerEnd, innerEnd) };
            foreach (var radialEdge in expectedRadialEdges)
            {
                var lineCurve = new FloCurves.V0_8_0.Line.Line<Coord2>(radialEdge.Item1, radialEdge.Item2).ToBezierCurve();
                var remainingCurves = remaining[0].ToCurves().ToArray();
                var hitsByEdge = remainingCurves.Select(remainEdge =>
                    FloCurves.V0_8_0.Bezier.BezierAlgorithms.CurveIntersectsCurveClip(lineCurve, remainEdge, 0.01d)).ToArray();
                var intersectionsByEdge = hitsByEdge.Select((hits, edgeIndex) =>
                {
                    return $"edge {edgeIndex}: {hits.Count} [{string.Join(",", hits.Select(hit => $"({hit.FirstT:R},{hit.SecondT:R})"))}]";
                }).ToArray();
                var intersections = hitsByEdge.Sum(hits => hits.Count);
                var remainderSummary = $"start={remaining[0].StartPoint}; segments={string.Join(";", remaining[0].Segments.Select(segment => $"({segment.Control1},{segment.Control2},{segment.EndPoint})"))}";
                Assert.True(intersections is 1 or 4,
                    $"slice {sliceIndex} radial edge {radialEdge.Item1}->{radialEdge.Item2} had {intersections} direct intersections with the remainder: {string.Join("; ", intersectionsByEdge)}. Remainder: {remainderSummary}");
            }

            var result = PathBooleanOperations.PathFullIntersect<Coord2>([fragment], remaining, 0.01d);

            slices.Add(Assert.Single(result.IntersectingPath));
            var fragmentExteriorSummary = string.Join(" ; ", result.ExteriorPath1.Select(path =>
                $"start={path.StartPoint}; ends={string.Join(",", path.Segments.Select(segment => segment.EndPoint))}"));
            var fragmentEdgeSummary = string.Empty;
            var collisionGraphSummary = string.Empty;
            if (result.ExteriorPath1.Count != 1)
            {
                var fragmentGraph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
                    new IBezierPath<Coord2>[] { fragment }.Select(path => (Path: path, Label: new PathLabel(0))));
                var remainingGraph = GraphPath<Coord2, PathLabel>.FromMergedPaths(
                    remaining.Select(path => (Path: (IBezierPath<Coord2>)path, Label: new PathLabel(1))));
                var debugGraph = fragmentGraph.Collide(remainingGraph, 0.01d);
                debugGraph.Round(0.01d);
                collisionGraphSummary = $"merged edges={debugGraph.AllEdgeRefs().Count}, points={debugGraph.NumPoints}";
                debugGraph.SetExteriorBySubtracting();
                var artifactPath = result.ExteriorPath1[0];
                var artifactStart = artifactPath.StartPoint;
                var artifactEnd = artifactPath.Segments[0].EndPoint;
                var duplicateEdges = debugGraph.AllEdgeRefs()
                    .Where(edge =>
                    {
                        var graphEdge = debugGraph.GetEdge(edge);
                        return graphEdge.StartPoint == artifactStart && graphEdge.EndPoint == artifactEnd;
                    }).ToArray();
                var targetEdgeRef = duplicateEdges.First(edge => debugGraph.EdgeLabel(edge).Number == 0);
                var targetEdge = debugGraph.GetEdge(targetEdgeRef);
                var target = targetEdge.PointAtPos(0.5d);
                var tangent = targetEdge.ToCurve().TangentAtPos(0.5d);
                var normal = new Coord2(-tangent.Y, tangent.X);
                fragmentEdgeSummary = string.Join(" ; ", debugGraph.RayCollisions(target - normal, target)
                    .Select(hit =>
                    {
                        var hitEdge = debugGraph.GetEdge(hit.Collision.Edge);
                        return $"L{hitEdge.Label.Number} {hit.Position} t={hit.CurveT:R} intersection={hit.Collision.IsIntersection}";
                    }));
            }
            Assert.True(result.ExteriorPath1.Count == 1,
                $"slice {sliceIndex} produced {result.ExteriorPath1.Count} fragment exterior contours: {fragmentExteriorSummary}. {collisionGraphSummary}. {fragmentEdgeSummary}");
            Assert.True(result.ExteriorPath2.Count == 1,
                $"slice {sliceIndex} produced {result.ExteriorPath2.Count} remaining contours.");
            remaining = [RoundTripThroughSinglePrecision(result.ExteriorPath2[0])];
        }

        foreach (var slice in slices)
        foreach (var point in new[] { slice.StartPoint }.Concat(slice.Segments.Select(segment => segment.EndPoint)))
        {
            var radius = point.DistanceTo(new Coord2(centerX, centerY));
            Assert.True(Math.Abs(radius - 16d) < 0.1d || Math.Abs(radius - 116d) < 1d);
        }

        var finalRemainder = Assert.Single(remaining);
        foreach (var point in new[] { finalRemainder.StartPoint }.Concat(finalRemainder.Segments.Select(segment => segment.EndPoint)))
        {
            var radius = point.DistanceTo(new Coord2(centerX, centerY));
            Assert.True(Math.Abs(radius) < 0.1d || Math.Abs(radius - 16d) < 1d);
        }
    }


    [Fact]
    public void PathFullIntersectRepeatedlyCutsSixteenCircleSlices()
    {
        const double centerX = 500d;
        const double centerY = 500d;
        IBezierPath<Coord2>[] remaining = [Circle(centerX, centerY, 116d)];
        var slices = new List<BezierPath<Coord2>>();

        for (var sliceIndex = 0; sliceIndex < 16; sliceIndex++)
        {
            var middleAngle = Math.PI * 2d / 16d * sliceIndex;
            var startAngle = middleAngle - Math.PI * 2d / 32d;
            var endAngle = middleAngle + Math.PI * 2d / 32d;
            var fragment = CircleSlice(centerX, centerY, 16d, 300d, startAngle, endAngle, reverseDirection: false);

            var result = PathBooleanOperations.PathFullIntersect<Coord2>([fragment], remaining, 0.01d);

            slices.Add(Assert.Single(result.IntersectingPath));
            Assert.Single(result.ExteriorPath1);
            var remainderSummary = string.Join(" ; ", result.ExteriorPath2.Select(path => $"start={path.StartPoint}; end={path.Segments[^1].EndPoint}; segments={path.Segments.Count}"));
            Assert.True(result.ExteriorPath2.Count == 1, $"slice {sliceIndex} produced {result.ExteriorPath2.Count} exterior paths: {remainderSummary}");
            remaining = [result.ExteriorPath2[0]];
        }

        foreach (var slice in slices)
        foreach (var point in new[] { slice.StartPoint }.Concat(slice.Segments.Select(segment => segment.EndPoint)))
        {
            var radius = point.DistanceTo(new Coord2(centerX, centerY));
            Assert.True(Math.Abs(radius - 16d) < 0.1d || Math.Abs(radius - 116d) < 1d,
                $"slice vertex {point} was at radius {radius:R}");
        }

        var finalRemainder = Assert.Single(remaining);
        foreach (var point in new[] { finalRemainder.StartPoint }.Concat(finalRemainder.Segments.Select(segment => segment.EndPoint)))
        {
            var radius = point.DistanceTo(new Coord2(centerX, centerY));
            Assert.True(Math.Abs(radius) < 0.1d || Math.Abs(radius - 16d) < 1d,
                $"final remainder vertex {point} was at radius {radius:R}");
        }
    }

    [Fact]
    public void PathFullIntersectRepeatedlyCutsSixteenCircleSlicesInReverseDirection()
    {
        const double centerX = 500d;
        const double centerY = 500d;
        IBezierPath<Coord2>[] remaining = [Circle(centerX, centerY, 116d)];
        var slices = new List<BezierPath<Coord2>>();

        for (var sliceIndex = 0; sliceIndex < 16; sliceIndex++)
        {
            var middleAngle = Math.PI * 2d / 16d * sliceIndex;
            var startAngle = middleAngle - Math.PI * 2d / 32d;
            var endAngle = middleAngle + Math.PI * 2d / 32d;
            var fragment = CircleSlice(centerX, centerY, 16d, 300d, startAngle, endAngle, reverseDirection: true);
            var result = PathBooleanOperations.PathFullIntersect<Coord2>([fragment], remaining, 0.01d);

            slices.Add(Assert.Single(result.IntersectingPath));
            Assert.Single(result.ExteriorPath1);
            var remainderSummary = string.Join(" ; ", result.ExteriorPath2.Select(path => $"start={path.StartPoint}; end={path.Segments[^1].EndPoint}; segments={path.Segments.Count}"));
            Assert.True(result.ExteriorPath2.Count == 1, $"slice {sliceIndex} produced {result.ExteriorPath2.Count} exterior paths: {remainderSummary}");
            remaining = [result.ExteriorPath2[0]];
        }

        foreach (var slice in slices)
        {
            var points = new[] { slice.StartPoint }.Concat(slice.Segments.Select(segment => segment.EndPoint));
            Assert.All(points, point =>
            {
                var radius = point.DistanceTo(new Coord2(centerX, centerY));
                Assert.True(Math.Abs(radius - 16d) < 0.1d || Math.Abs(radius - 116d) < 1d);
            });
        }

        var remainingPath = Assert.Single(remaining);
        var remainingPoints = new[] { remainingPath.StartPoint }
            .Concat(remainingPath.Segments.Select(segment => segment.EndPoint));
        Assert.All(remainingPoints, point =>
        {
            var radius = point.DistanceTo(new Coord2(centerX, centerY));
            Assert.True(Math.Abs(radius) < 0.1d || Math.Abs(radius - 16d) < 1d);
        });
    }

    [Fact]
    public void PathAddKeepsOnlyTheOuterArcsOfOverlappingCircles()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-overlapping-circles-0.8.0-windows.csv"
            : "path-add-overlapping-circles-0.8.0-linux.csv");
        Assert.Equal(6, result[0].Segments.Count);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddMatchesPinnedWiderNearTangentCircleOverlap()
    {
        // Port of arithmetic_add.rs::add_two_overlapping_circles_further_apart.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(12.9d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-near-0.8.0-windows.csv"
            : "path-add-near-0.8.0-linux.csv");
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(12.9d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }

        Assert.Equal(4, pointsOnFirst);
        Assert.Equal(4, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddHandlesOneReversedOverlappingCircle()
    {
        // Port of arithmetic_add.rs::add_two_overlapping_circles_with_one_reversed.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(7d, 5d, 4d).Reversed()];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-overlapping-circles-0.8.0-windows.csv"
            : "path-add-combination-overlap-0.8.0-linux.csv");
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected reversed-winding union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(2, pointsOnFirst);
        Assert.Equal(2, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddOfNestedCirclesKeepsOnlyTheOuterBoundary()
    {
        // Port of arithmetic_add.rs::add_circle_inside_circle.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-nested-0.8.0-windows.csv"
            : "path-add-nested-0.8.0-linux.csv");
        Assert.Equal(4, union.Segments.Count);
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d), 0d, 0.01d);
    }

    [Fact]
    public void PathAddKeepsDisjointCirclesAsSeparateLoops()
    {
        // Port of arithmetic_add.rs::add_two_non_overlapping_circles.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(20d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.1d);

        Assert.Equal(2, result.Count);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-disjoint-0.8.0-windows.csv"
            : "path-add-disjoint-0.8.0-linux.csv");
    }

    [Fact]
    public void PathAddKeepsOneLoopForThePinnedCloseLargeCircles()
    {
        // Port of arithmetic_add.rs::add_two_close_circles.
        IBezierPath<Coord2>[] first = [Circle(496.9997044935593d, 5d, 300d)];
        IBezierPath<Coord2>[] second = [Circle(503.0002955064407d, 5d, 300d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-close-large-0.8.0-windows.csv"
            : "path-add-close-large-0.8.0-linux.csv");
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(500d, 5d)) - 300d), 0d, 10d);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PathSubtractCreatesADoughnutForAllPinnedCircleWindingCombinations(bool reverseSubject, bool reverseCutter)
    {
        var subjectPath = Circle(5d, 5d, 4d);
        var cutterPath = Circle(5d, 5d, 3.9d);
        if (reverseSubject) subjectPath = subjectPath.Reversed();
        if (reverseCutter) cutterPath = cutterPath.Reversed();

        IBezierPath<Coord2>[] subject = [subjectPath];
        IBezierPath<Coord2>[] cutter = [cutterPath];
        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void PathSubtractErasesTheSmallerSubjectCircleInsideTheCutter()
    {
        IBezierPath<Coord2>[] subject = [Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] cutter = [Circle(5d, 5d, 4d)];

        Assert.Empty(PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d));
    }

    [Fact]
    public void PathSubtractReturnsEmptyForIdenticalCircles()
    {
        IBezierPath<Coord2>[] subject = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] cutter = [Circle(5d, 5d, 4d)];

        Assert.Empty(PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d));
    }


    [Fact]
    public void PathSubtractKeepsOneLoopForNearCoincidentPartialCircleAndTriangle()
    {
        var remaining = BezierPath<Coord2>.FromPoints(new(477.3671569824219d, 613.7830200195313d),
        [
            new(new(483.87042236328125d, 581.0888671875d), new(490.3741455078125d, 548.3924560546875d), new(496.8785400390625d, 515.6925659179688d)),
            new(new(498.9593200683594d, 515.6925659179688d), new(501.0400695800781d, 515.6925659179688d), new(503.1199951171875d, 515.6900024414063d)),
            new(new(505.0438232421875d, 514.8963012695313d), new(506.9661865234375d, 514.1000366210938d), new(508.8900146484375d, 513.2999877929688d)),
            new(new(510.3604431152344d, 511.8321838378906d), new(511.8317565917969d, 510.3608703613281d), new(513.2999877929688d, 508.8900146484375d)),
            new(new(514.0997924804688d, 506.9667663574219d), new(514.8960571289063d, 505.0444030761719d), new(515.6900024414063d, 503.1199951171875d)),
            new(new(515.6925659179688d, 501.0406799316406d), new(515.6925659179688d, 498.9599304199219d), new(515.6900024414063d, 496.8800048828125d)),
            new(new(514.8963012695313d, 494.9561767578125d), new(514.1000366210938d, 493.0338134765625d), new(513.2999877929688d, 491.1099853515625d)),
            new(new(511.8321838378906d, 489.6395568847656d), new(510.3608703613281d, 488.1682434082031d), new(508.8900146484375d, 486.70001220703125d)),
            new(new(506.9667663574219d, 485.90020751953125d), new(505.0444030761719d, 485.10394287109375d), new(503.1199951171875d, 484.30999755859375d)),
            new(new(501.0406799316406d, 484.30743408203125d), new(498.9599304199219d, 484.30743408203125d), new(496.8800048828125d, 484.30999755859375d)),
            new(new(494.9561767578125d, 485.10369873046875d), new(493.0338134765625d, 485.89996337890625d), new(491.1099853515625d, 486.70001220703125d)),
            new(new(489.6395568847656d, 488.1678161621094d), new(488.1682434082031d, 489.6391296386719d), new(486.70001220703125d, 491.1099853515625d)),
            new(new(485.90020751953125d, 493.0332336425781d), new(485.10394287109375d, 494.9555969238281d), new(484.30999755859375d, 496.8800048828125d)),
            new(new(484.30743408203125d, 498.9593200683594d), new(484.30743408203125d, 501.0400695800781d), new(484.30999755859375d, 503.1199951171875d)),
            new(new(485.10369873046875d, 505.0438232421875d), new(485.89996337890625d, 506.9661865234375d), new(486.70001220703125d, 508.8900146484375d)),
            new(new(488.1678161621094d, 510.3604431152344d), new(489.6391296386719d, 511.8317565917969d), new(491.1108703613281d, 513.3035278320313d)),
            new(new(472.5879821777344d, 541.0249633789063d), new(454.0650939941406d, 568.7463989257813d), new(435.5415344238281d, 596.4689331054688d)),
            new(new(448.4329833984375d, 605.102783203125d), new(462.67291259765625d, 610.8741455078125d), new(477.3671569824219d, 613.7830200195313d))
        ]);
        var fragment = BezierPath<Coord2>.FromPoints(new(491.1108762716864d, 513.3035137968407d),
        [
            new(new(438.50637541608546d, 592.0317129194746d), new(385.91765275510227d, 670.736298305119d), new(333.3289300941191d, 749.4408836907635d)),
            new(new(369.38413079268656d, 764.375436814194d), new(405.428517093924d, 779.3055104675816d), new(441.4729033951614d, 794.2355841209692d)),
            new(new(459.9451475894517d, 701.369341374821d), new(478.41185121859684d, 608.5309529306364d), new(496.87855484774195d, 515.6925644864517d)),
            new(new(494.95561081048504d, 514.8960549865354d), new(493.0332435410857d, 514.099784391688d), new(491.1108762716864d, 513.3035137968407d))
        ]);
        IBezierPath<Coord2>[] subject = [remaining];
        IBezierPath<Coord2>[] cutter = [fragment];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result);

        var graph = GraphPath<Coord2, PathLabel>.FromMergedPaths([(remaining, new PathLabel(0))])
            .Collide(GraphPath<Coord2, PathLabel>.FromMergedPaths([(fragment, new PathLabel(1))]), 0.01d);
        var rayHits = graph.RayCollisions(new Coord2(0d, 570d), new Coord2(1d, 570d));
        graph.SetExteriorBySubtracting();
        graph.HealExteriorGaps();
        Assert.All(rayHits, hit => Assert.Equal(GraphPathEdgeKind.Interior, graph.EdgeKind(hit.Collision.Edge)));
        Assert.Single(graph.ExteriorPaths());
    }


    [Fact]
    public void PathSubtractKeepsPinnedOverlappingCircleArcCounts()
    {
        IBezierPath<Coord2>[] subject = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] cutter = [Circle(7d, 5d, 4d)];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        var path = Assert.Single(result);
        // Port of arithmetic_sub.rs::subtract_circles; compare all controls and endpoints to native Rust output.
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-subtract-circles-0.8.0-windows.csv"
            : "path-subtract-circles-0.8.0-linux.csv");
        var pointsOnSubject = 0;
        var pointsOnCutter = 0;
        var pointsOnBoth = 0;
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
        {
            var onSubject = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onCutter = Math.Abs(point.DistanceTo(new Coord2(7d, 5d)) - 4d) < 0.01d;
            Assert.True(onSubject || onCutter, $"Unexpected difference vertex {point}.");
            if (onSubject && onCutter) pointsOnBoth++;
            else if (onSubject) pointsOnSubject++;
            else pointsOnCutter++;
        }

        Assert.Equal(2, pointsOnSubject);
        Assert.Equal(2, pointsOnCutter);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddCollapsesIdenticalCirclesToOneFourSegmentBoundary()
    {
        // Port of arithmetic_add.rs::add_two_identical_circles.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-nested-0.8.0-windows.csv"
            : "path-add-nested-0.8.0-linux.csv");
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d);
    }

    [Fact]
    public void PathAddMatchesPinnedVeryCloseCircleUnion()
    {
        // Port of arithmetic_add.rs::add_two_very_close_circles.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d)];
        IBezierPath<Coord2>[] second = [Circle(5.01d, 5d, 4d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        var union = Assert.Single(result);
        AssertPathsMatchPinnedOracle(result, OperatingSystem.IsWindows()
            ? "path-add-very-close-0.8.0-windows.csv"
            : "path-add-very-close-0.8.0-linux.csv");
        foreach (var point in union.Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d), 0d, 0.1d);
    }

    [Fact]
    public void BooleanOperationsKeepDisjointRectanglesSeparate()
    {
        IBezierPath<Coord2>[] first = [Rectangle(0d, 0d, 2d, 2d)];
        IBezierPath<Coord2>[] second = [Rectangle(5d, 0d, 7d, 2d)];

        var union = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);
        var intersection = PathBooleanOperations.PathIntersect<Coord2>(first, second, 0.01d);
        var fullIntersection = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.01d);

        Assert.Equal(2, union.Count);
        Assert.Empty(intersection);
        Assert.Empty(fullIntersection.IntersectingPath);
        Assert.Single(fullIntersection.ExteriorPath1);
        Assert.Single(fullIntersection.ExteriorPath2);
    }

    [Fact]
    public void SubtractingAnInteriorRectangleProducesAnOuterLoopAndHole()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(0d, 0d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(3d, 3d, 7d, 7d)];

        var result = PathBooleanOperations.PathSubtract<Coord2>(subject, cutter, 0.01d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void CuttingWithAContainingRectangleReturnsOnlyInteriorPath()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(3d, 3d, 7d, 7d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(0d, 0d, 10d, 10d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result.InteriorPath);
        Assert.Empty(result.ExteriorPath);
        Assert.Equal(4, result.InteriorPath[0].Segments.Count);
    }

    [Fact]
    public void CuttingWithADisjointRectangleKeepsTheSubjectAsExterior()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(15d, 15d, 20d, 20d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Empty(result.InteriorPath);
        Assert.Single(result.ExteriorPath);
        Assert.Equal(4, result.ExteriorPath[0].Segments.Count);
    }

    [Fact]
    public void CenteredCutProducesAnInteriorLoopAndTwoExteriorLoops()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(6d, 6d, 9d, 9d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result.InteriorPath);
        Assert.Equal(2, result.ExteriorPath.Count);
        Assert.Equal(4, result.InteriorPath[0].Segments.Count);
        Assert.All(result.ExteriorPath, path => Assert.Equal(4, path.Segments.Count));
    }

    [Fact]
    public void SharedPointRectangleUnionsMatchAllPinnedWindingVariants()
    {
        var firstA = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 3d), new(5d, 5d), new(1d, 5d), new(1d, 1d));
        var secondA = Polygon(new(3d, 3d), new(5d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 3d));
        var firstB = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(3d, 5d), new(1d, 5d), new(1d, 1d));
        var secondB = Polygon(new(3d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 5d), new(3d, 3d));
        var firstC = Polygon(new(1d, 1d), new(5d, 1d), new(5d, 3d), new(5d, 5d), new(3d, 5d), new(1d, 5d), new(1d, 1d));
        var secondC = Polygon(new(3d, 3d), new(5d, 3d), new(7d, 3d), new(7d, 7d), new(3d, 7d), new(3d, 5d), new(3d, 3d));
        var expectedA = new[]
        {
            new Coord2(5d, 1d), new(5d, 3d), new(7d, 3d), new(7d, 7d),
            new(3d, 7d), new(3d, 5d), new(1d, 5d), new(1d, 1d)
        };
        var expectedB = new[]
        {
            new Coord2(1d, 5d), new(3d, 5d), new(3d, 7d), new(7d, 7d),
            new(7d, 3d), new(5d, 3d), new(5d, 1d), new(1d, 1d)
        };
        var cases = new (IBezierPath<Coord2> First, IBezierPath<Coord2> Second, Coord2[] Expected)[]
        {
            (firstA, secondA, expectedA),
            (firstB, secondB, expectedA),
            (firstC, secondC, expectedA),
            (firstC, secondC.Reversed(), expectedA),
            (firstC.Reversed(), secondC, expectedB),
            (firstC.Reversed(), Rectangle(3d, 3d, 7d, 7d), expectedB)
        };

        foreach (var (first, second, expected) in cases)
        {
            var result = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.01d);
            Assert.Single(result);
            AssertPathStarts(result[0], expected);

            IEnumerable<IBezierPath<Coord2>>[] pathSets = [new[] { first }, new[] { second }];
            var chainResult = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);
            Assert.Single(chainResult);
            AssertPathStarts(chainResult[0], expected);
        }
    }

    [Fact]
    public void IntersectingTwoDoughnutsMatchesPinnedRustFullIntersectionOutput()
    {
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathFullIntersect<Coord2>(first, second, 0.1d);
        var fixture = OperatingSystem.IsWindows()
            ? "path-full-intersect-doughnuts-0.8.0-windows.csv"
            : "path-full-intersect-doughnuts-0.8.0-linux.csv";

        AssertFullIntersectionMatchesPinnedRust(result, fixture);
    }

    [Fact]
    public void ChainAddingTwoDoughnutsProducesFourBoundaryLoops()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d) },
            new IBezierPath<Coord2>[] { Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.09d);

        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void PathAddOfTwoDoughnutsMatchesPinnedRustTopologyAndCoordinates()
    {
        // Port of arithmetic_add.rs::add_two_doughnuts.
        IBezierPath<Coord2>[] first = [Circle(5d, 5d, 4d), Circle(5d, 5d, 3.9d)];
        IBezierPath<Coord2>[] second = [Circle(9d, 5d, 4d), Circle(9d, 5d, 3.9d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.09d);

        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory,
            "Fixtures", OperatingSystem.IsWindows()
                ? "path-doughnuts-0.8.0-windows.csv"
                : "path-doughnuts-0.8.0-linux.csv"));
        Assert.Equal("count,4", lines[0]);
        Assert.Equal(4, result.Count);
        var pathRows = lines.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToDictionary(fields => int.Parse(fields[1]), fields => fields);
        var segmentRows = lines.Where(line => line.StartsWith("segment,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1]))
            .ToDictionary(group => group.Key, group => group.OrderBy(fields => int.Parse(fields[2])).ToArray());
        for (var pathIndex = 0; pathIndex < result.Count; pathIndex++)
        {
            var expectedPath = pathRows[pathIndex];
            var expectedStart = new Coord2(double.Parse(expectedPath[2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(expectedPath[3], System.Globalization.CultureInfo.InvariantCulture));
            var actualPath = result[pathIndex];
            Assert.InRange(actualPath.StartPoint.DistanceTo(expectedStart), 0d, 1e-6d);
            Assert.Equal(int.Parse(expectedPath[4]), actualPath.Segments.Count);
            var currentStart = actualPath.StartPoint;
            for (var segmentIndex = 0; segmentIndex < actualPath.Segments.Count; segmentIndex++)
            {
                var fields = segmentRows[pathIndex][segmentIndex];
                Assert.Equal(11, fields.Length);
                var expected = fields.Skip(3).Select(value => double.Parse(value,
                    System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var segment = actualPath.Segments[segmentIndex];
                var actual = new[] { currentStart, segment.Control1, segment.Control2, segment.EndPoint }
                    .SelectMany(point => new[] { point.X, point.Y }).ToArray();
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                currentStart = segment.EndPoint;
            }
        }
    }

    [Fact]
    public void ChainAddOfNestedCirclesKeepsTheOuterBoundary()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 3.9d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(4, result[0].Segments.Count);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d), 0d, 0.01d);
    }

    [Fact]
    public void ChainAddKeepsSeparatedCirclesAsTwoComponents()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(20d, 5d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.1d);

        Assert.Equal(2, result.Count);
        Assert.All(result, path => Assert.Equal(4, path.Segments.Count));
        foreach (var path in result)
        foreach (var point in path.Segments.Select(segment => segment.EndPoint))
            Assert.True(Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.1d
                || Math.Abs(point.DistanceTo(new Coord2(20d, 5d)) - 4d) < 0.1d);
    }

    [Fact]
    public void ChainAddNormalizesAnInputWithReversedWinding()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(7d, 5d, 4d).Reversed() }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        Assert.Equal(6, result[0].Segments.Count);
    }

    [Fact]
    public void ChainAddPreservesBothBoundariesAtANearTangentCircleOverlap()
    {
        IEnumerable<IBezierPath<Coord2>>[] pathSets =
        [
            new IBezierPath<Coord2>[] { Circle(5d, 5d, 4d) },
            new IBezierPath<Coord2>[] { Circle(12.9d, 5d, 4d) }
        ];

        var result = PathBooleanOperations.PathAddChain<Coord2>(pathSets, 0.01d);

        Assert.Single(result);
        var pointsOnFirst = 0;
        var pointsOnSecond = 0;
        var pointsOnBoth = 0;
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
        {
            var onFirst = Math.Abs(point.DistanceTo(new Coord2(5d, 5d)) - 4d) < 0.01d;
            var onSecond = Math.Abs(point.DistanceTo(new Coord2(12.9d, 5d)) - 4d) < 0.01d;
            Assert.True(onFirst || onSecond, $"Unexpected near-tangent union vertex {point}.");
            if (onFirst && onSecond) pointsOnBoth++;
            else if (onFirst) pointsOnFirst++;
            else pointsOnSecond++;
        }
        Assert.Equal(4, pointsOnFirst);
        Assert.Equal(4, pointsOnSecond);
        Assert.Equal(2, pointsOnBoth);
    }

    [Fact]
    public void PathAddHandlesLargeCloseCircleCoordinates()
    {
        IBezierPath<Coord2>[] first = [Circle(496.9997044935593d, 5d, 300d)];
        IBezierPath<Coord2>[] second = [Circle(503.0002955064407d, 5d, 300d)];

        var result = PathBooleanOperations.PathAdd<Coord2>(first, second, 0.01d);

        Assert.Single(result);
        foreach (var point in result[0].Segments.Select(segment => segment.EndPoint))
            Assert.InRange(Math.Abs(point.DistanceTo(new Coord2(500d, 5d)) - 300d), 0d, 10d);
    }

    [Fact]
    public void RemoveInteriorPointsDropsThePinnedConcaveInteriorVertex()
    {
        var source = Polygon(new Coord2(1d, 1d), new Coord2(5d, 1d), new Coord2(5d, 5d), new Coord2(2d, 2d),
            new Coord2(4d, 2d), new Coord2(1d, 5d), new Coord2(1d, 1d));
        var result = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([source], 0.1d);

        var path = Assert.Single(result);
        Assert.Equal(5, path.Segments.Count);
        Coord2[] expected = [new Coord2(1d, 1d), new Coord2(1d, 5d), new Coord2(5d, 5d), new Coord2(5d, 1d), new Coord2(3d, 3d)];
        Assert.Contains(expected, point => path.StartPoint.DistanceTo(point) < 0.1d);
        Assert.All(path.Segments, segment =>
            Assert.Contains(expected, point => segment.EndPoint.DistanceTo(point) < 0.1d));
    }
    private static void AssertFullIntersectionMatchesPinnedRust(
        PathFullIntersectionResult<Coord2> result, string fixtureName)
    {
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var counts = lines[0].Split(',');
        Assert.Equal(4, counts.Length);
        var actualGroups = new (string Kind, IEnumerable<IBezierPath<Coord2>> Paths)[]
        {
            ("I", result.IntersectingPath),
            ("A", result.ExteriorPath1),
            ("B", result.ExteriorPath2)
        };
        for (var groupIndex = 0; groupIndex < actualGroups.Length; groupIndex++)
            Assert.Equal(int.Parse(counts[groupIndex + 1]), actualGroups[groupIndex].Paths.Count());

        var pathRows = lines.Where(line => line.StartsWith("path,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .ToDictionary(fields => (fields[1], int.Parse(fields[2])), fields => fields);
        var segmentRows = lines.Where(line => line.StartsWith("segment,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => (fields[1], Path: int.Parse(fields[2])))
            .ToDictionary(group => group.Key, group => group.OrderBy(fields => int.Parse(fields[3])).ToArray());
        foreach (var (kind, paths) in actualGroups)
        {
            var actualPaths = paths.ToArray();
            for (var pathIndex = 0; pathIndex < actualPaths.Length; pathIndex++)
            {
                var expectedPath = pathRows[(kind, pathIndex)];
                var expectedStart = new Coord2(
                    double.Parse(expectedPath[3], System.Globalization.CultureInfo.InvariantCulture),
                    double.Parse(expectedPath[4], System.Globalization.CultureInfo.InvariantCulture));
                var actualPath = actualPaths[pathIndex];
                Assert.InRange(actualPath.StartPoint.DistanceTo(expectedStart), 0d, 1e-6d);
                Assert.Equal(int.Parse(expectedPath[5]), actualPath.Segments.Count);
                var currentStart = actualPath.StartPoint;
                for (var segmentIndex = 0; segmentIndex < actualPath.Segments.Count; segmentIndex++)
                {
                    var fields = segmentRows[(kind, pathIndex)][segmentIndex];
                    Assert.Equal(12, fields.Length);
                    var expected = fields.Skip(4).Select(value => double.Parse(value,
                        System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    var segment = actualPath.Segments[segmentIndex];
                    var actual = new[] { currentStart, segment.Control1, segment.Control2, segment.EndPoint }
                        .SelectMany(point => new[] { point.X, point.Y }).ToArray();
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - expected[coordinate]), 0d, 1e-6d);
                    currentStart = segment.EndPoint;
                }
            }
        }
    }

    [Fact]
    public void PathCutOverlappingSquaresMatchesPinnedRustGeometry()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] cutter = [Rectangle(7.5d, 7.5d, 15d, 15d)];

        var result = PathBooleanOperations.PathCut<Coord2>(subject, cutter, 0.01d);

        Assert.Single(result.InteriorPath);
        Assert.Single(result.ExteriorPath);
        AssertPathsMatchPinnedOracle(result.InteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-square-interior-0.8.0-windows.csv" : "path-cut-square-interior-0.8.0-linux.csv");
        AssertPathsMatchPinnedOracle(result.ExteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-square-exterior-0.8.0-windows.csv" : "path-cut-square-exterior-0.8.0-linux.csv");
    }

    [Fact]
    public void PathCutContainingDisjointAndCenteredSquaresMatchPinnedRustGeometry()
    {
        IBezierPath<Coord2>[] subject = [Rectangle(5d, 5d, 10d, 10d)];
        IBezierPath<Coord2>[] containing = [Rectangle(2d, 2d, 15d, 15d)];
        IBezierPath<Coord2>[] disjoint = [Polygon(new(20d, 20d), new(15d, 20d), new(15d, 15d), new(20d, 15d), new(20d, 20d))];
        IBezierPath<Coord2>[] centered = [Rectangle(6d, 6d, 9d, 9d)];

        var containingCut = PathBooleanOperations.PathCut<Coord2>(subject, containing, 0.01d);
        var disjointCut = PathBooleanOperations.PathCut<Coord2>(subject, disjoint, 0.01d);
        var centeredCut = PathBooleanOperations.PathCut<Coord2>(subject, centered, 0.01d);

        Assert.Single(containingCut.InteriorPath);
        Assert.Empty(containingCut.ExteriorPath);
        AssertPathsMatchPinnedOracle(containingCut.InteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-subject-square-0.8.0-windows.csv" : "path-cut-subject-square-0.8.0-linux.csv");
        AssertPathsMatchPinnedOracle(containingCut.ExteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-empty-0.8.0-windows.csv" : "path-cut-empty-0.8.0-linux.csv");

        Assert.Empty(disjointCut.InteriorPath);
        Assert.Single(disjointCut.ExteriorPath);
        AssertPathsMatchPinnedOracle(disjointCut.InteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-empty-0.8.0-windows.csv" : "path-cut-empty-0.8.0-linux.csv");
        AssertPathsMatchPinnedOracle(disjointCut.ExteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-subject-square-0.8.0-windows.csv" : "path-cut-subject-square-0.8.0-linux.csv");

        Assert.Single(centeredCut.InteriorPath);
        Assert.Equal(2, centeredCut.ExteriorPath.Count);
        AssertPathsMatchPinnedOracle(centeredCut.InteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-center-interior-0.8.0-windows.csv" : "path-cut-center-interior-0.8.0-linux.csv");
        AssertPathsMatchPinnedOracle(centeredCut.ExteriorPath,
            OperatingSystem.IsWindows() ? "path-cut-center-exterior-0.8.0-windows.csv" : "path-cut-center-exterior-0.8.0-linux.csv");
    }

}
