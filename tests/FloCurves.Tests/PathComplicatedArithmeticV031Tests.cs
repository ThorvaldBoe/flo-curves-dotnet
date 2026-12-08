using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class PathComplicatedArithmeticV031Tests
{
    [Fact]
    public void FlowBetweenWithoutFailingSectionMatchesPinnedV031RustOutput()
    {
        var builder = BezierPathBuilder<Coord2>.Start(new Coord2(562.0692138671875, 669.944580078125));
        for (var index = 0; index < PathComplicatedArithmeticV080Tests.FlowBetweenSegments.Length; index++)
        {
            if (index == 41) continue;
            var segment = PathComplicatedArithmeticV080Tests.FlowBetweenSegments[index];
            builder = builder.CurveTo((segment.Control1, segment.Control2), segment.End);
        }

        var path = builder.Build();
        Assert.Equal(55, path.Segments.Count);
        var actual = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([path], 0.01d);

        var fixture = OperatingSystem.IsWindows()
            ? "flowbetween-without-failing-section-0.3.1-windows.csv"
            : "flowbetween-without-failing-section-0.3.1-linux.csv";
        var fixtureLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(fixtureLines, "removed");
        Assert.Equal(3, expected.Count);
        Assert.Equal(46, expected.Sum(resultPath => resultPath.Count));
        AssertPathSetMatches(actual, expected);

        var newerFixture = OperatingSystem.IsWindows()
            ? "flowbetween-without-failing-section-0.8.0-windows.csv"
            : "flowbetween-without-failing-section-0.8.0-linux.csv";
        var newerLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", newerFixture));
        var newerExpected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(newerLines, "removed");
        Assert.Equal(5, newerExpected.Count);
        Assert.Equal(49, newerExpected.Sum(resultPath => resultPath.Count));
    }

    [Fact]
    public void RemoveInteriorPointsThreeMatchesPinnedV031CleanupGeometry()
    {
        var inputFixture = OperatingSystem.IsWindows()
            ? "remove-interior-points-3-0.8.0-windows.csv"
            : "remove-interior-points-3-0.8.0-linux.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var actual = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([builder.Build()], 0.01d);
        var fixture = OperatingSystem.IsWindows()
            ? "remove-interior-points-3-0.3.1-windows.csv"
            : "remove-interior-points-3-0.3.1-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(lines, "removed");
        Assert.Equal(3, expected.Count);
        Assert.Equal(42, expected.Sum(resultPath => resultPath.Count));
        AssertPathSetMatches(actual, expected);
    }
    [Fact]
    public void ComplexTwoCleanupMatchesPinnedV031AndPreservesVersionDifference()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var inputFixture = $"remove-interior-points-complex-2-0.8.0-{host}.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var actual = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([builder.Build()], 0.01d);
        var fixture = $"remove-interior-points-complex-2-0.3.1-{host}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(lines, "removed");
        Assert.Single(expected);
        Assert.Equal(43, expected[0].Count);
        AssertPathSetMatches(actual, expected);

        var newerFixture = $"remove-interior-points-complex-2-0.8.0-{host}.csv";
        var newerLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", newerFixture));
        var newerExpected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(newerLines, "removed");
        Assert.Single(newerExpected);
        Assert.Equal(43, newerExpected[0].Count);
        var maxVersionDifference = expected[0].SelectMany((curve, curveIndex) =>
            curve.Select((coordinate, coordinateIndex) =>
                Math.Abs(coordinate - newerExpected[0][curveIndex][coordinateIndex]))).Max();
        Assert.True(maxVersionDifference > 1d, $"Expected a distinct 0.3.1/0.8.0 output, max difference was {maxVersionDifference:R}.");
    }
    [Fact]
    public void ComplexTwoWithoutHealingMatchesPinnedV031ExteriorGeometry()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var inputFixture = $"remove-interior-points-complex-2-0.8.0-{host}.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var graph = GraphPath<Coord2, PathLabel>.FromPath(
            builder.Build(), new PathLabel(0u, PathDirection.Clockwise));
        graph.SelfCollide(0.01d);
        graph.SetExteriorByRemovingInteriorPoints();
        var actual = graph.ExteriorPaths();
        var fixture = $"remove-interior-points-complex-2-without-healing-0.3.1-{host}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(lines, "exterior");
        Assert.Single(actual);
        Assert.Single(expected);
        Assert.Equal(43, expected[0].Count);
        AssertPathSetMatches(actual, expected);

        foreach (var edge in graph.AllEdges().Where(edge => edge.Kind == GraphPathEdgeKind.Exterior))
            Assert.Contains(graph.EdgesForPoint(edge.EndPointIndex), following => following.Kind == GraphPathEdgeKind.Exterior);
    }

    [Fact]
    public void ComplexTwoWithoutHealingMatchesPinnedV031FullGraphTopology()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var inputFixture = $"remove-interior-points-complex-2-0.8.0-{host}.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(Parse(startFields[1]), Parse(startFields[2]));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(Parse).ToArray();
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])),
                new Coord2(values[6], values[7]));
        }

        var graph = GraphPath<Coord2, PathLabel>.FromPath(
            builder.Build(), new PathLabel(0u, PathDirection.Clockwise));
        graph.SelfCollide(0.01d);
        graph.SetExteriorByRemovingInteriorPoints();

        var fixture = $"remove-interior-points-complex-2-graph-0.3.1-{host}.csv";
        var expectedLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expectedPoints = expectedLines.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)expectedPoints.Length);
        for (var index = 0; index < expectedPoints.Length; index++)
        {
            Assert.Equal(index, int.Parse(expectedPoints[index][1], System.Globalization.CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)index);
            AssertNear(Parse(expectedPoints[index][2]), point.X, $"point {index} x");
            AssertNear(Parse(expectedPoints[index][3]), point.Y, $"point {index} y");
        }

        var actualEdges = graph.AllEdges().ToArray();
        var expectedEdges = expectedLines.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(actualEdges.Length, expectedEdges.Length);
        for (var index = 0; index < expectedEdges.Length; index++)
        {
            var fields = expectedEdges[index];
            var edge = actualEdges[index];
            Assert.Equal(index, int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal((nuint)int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture), edge.StartPointIndex);
            Assert.Equal((nuint)int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture), edge.EndPointIndex);
            AssertNear(Parse(fields[4]), edge.ControlPoints.Control1.X, $"edge {index} control1 x");
            AssertNear(Parse(fields[5]), edge.ControlPoints.Control1.Y, $"edge {index} control1 y");
            AssertNear(Parse(fields[6]), edge.ControlPoints.Control2.X, $"edge {index} control2 x");
            AssertNear(Parse(fields[7]), edge.ControlPoints.Control2.Y, $"edge {index} control2 y");
            Assert.Equal(uint.Parse(fields[8], System.Globalization.CultureInfo.InvariantCulture), edge.Label.Number);
            Assert.Equal(fields[9], edge.Label.Direction.ToString());
            Assert.Equal(fields[10], edge.Kind.ToString());

            var following = graph.GetEdge(graph.FollowingEdgeRef(edge.EdgeRef));
            Assert.Equal((nuint)int.Parse(fields[11], System.Globalization.CultureInfo.InvariantCulture), following.StartPointIndex);
            Assert.Equal((nuint)int.Parse(fields[12], System.Globalization.CultureInfo.InvariantCulture), following.EndPointIndex);
            AssertNear(Parse(fields[13]), following.ControlPoints.Control1.X, $"edge {index} following control1 x");
            AssertNear(Parse(fields[14]), following.ControlPoints.Control1.Y, $"edge {index} following control1 y");
            AssertNear(Parse(fields[15]), following.ControlPoints.Control2.X, $"edge {index} following control2 x");
            AssertNear(Parse(fields[16]), following.ControlPoints.Control2.Y, $"edge {index} following control2 y");
        }

        static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        static void AssertNear(double expected, double actual, string context)
            => Assert.True(Math.Abs(expected - actual) <= 1e-6d, $"{context}: expected {expected:R}, got {actual:R}.");
    }

    [Fact]
    public void RemoveInteriorPointsFourMatchesPinnedV031AndKeepsVersionSpecificCurveCount()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var inputFixture = $"remove-interior-points-4-0.8.0-{host}.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var actual = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([builder.Build()], 0.01d);
        var fixture = $"remove-interior-points-4-0.3.1-{host}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(lines, "removed");
        Assert.Single(expected);
        Assert.Equal(42, expected[0].Count);
        AssertPathSetMatches(actual, expected);

        var newerFixture = $"remove-interior-points-4-0.8.0-{host}.csv";
        var newerLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", newerFixture));
        var newerExpected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(newerLines, "result");
        Assert.Single(newerExpected);
        Assert.Equal(43, newerExpected[0].Count);
    }
    [Fact]
    public void RemoveInteriorPointsThreeMatchesPinnedV031ExteriorPaths()
    {
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var inputFixture = $"remove-interior-points-3-0.8.0-{host}.csv";
        var inputLines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", inputFixture));
        var startFields = Assert.Single(inputLines.Where(line => line.StartsWith("input_start,", StringComparison.Ordinal))).Split(',');
        var currentPoint = new Coord2(
            double.Parse(startFields[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(startFields[2], System.Globalization.CultureInfo.InvariantCulture));
        var builder = BezierPathBuilder<Coord2>.Start(currentPoint);
        foreach (var line in inputLines.Where(line => line.StartsWith("input,", StringComparison.Ordinal)))
        {
            var fields = line.Split(',');
            var values = fields.Skip(2).Select(value =>
                double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var end = new Coord2(values[6], values[7]);
            builder = builder.CurveTo((new Coord2(values[2], values[3]), new Coord2(values[4], values[5])), end);
            currentPoint = end;
        }

        var graph = GraphPath<Coord2, PathLabel>.FromPath(
            builder.Build(), new PathLabel(0u, PathDirection.Clockwise));
        graph.SelfCollide(0.01d);
        graph.SetExteriorByRemovingInteriorPoints();
        var actual = graph.ExteriorPaths();
        var fixture = $"remove-interior-points-3-graph-0.3.1-{host}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
        var expected = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(lines, "exterior");
        Assert.Equal(3, expected.Count);
        Assert.Equal(42, expected.Sum(path => path.Count));
        AssertPathSetMatches(actual, expected);

        foreach (var edge in graph.AllEdges().Where(edge => edge.Kind == GraphPathEdgeKind.Exterior))
            Assert.Contains(graph.EdgesForPoint(edge.EndPointIndex), following => following.Kind == GraphPathEdgeKind.Exterior);
    }
    [Fact]
    public void FullFlowBetweenMatchesBothPinnedBaselinesAndPreservesVersionDifference()
    {
        var start = new Coord2(562.0692138671875, 669.944580078125);
        var builder031 = BezierPathBuilder<Coord2>.Start(start);
        var builder080 = global::FloCurves.V0_8_0.Bezier.Path.BezierPathBuilder<Coord2>.Start(start);
        foreach (var segment in PathComplicatedArithmeticV080Tests.FlowBetweenSegments)
        {
            builder031 = builder031.CurveTo((segment.Control1, segment.Control2), segment.End);
            builder080 = builder080.CurveTo((segment.Control1, segment.Control2), segment.End);
        }

        var result031 = PathBooleanOperations.PathRemoveInteriorPoints<Coord2>([builder031.Build()], 0.01d);
        var result080 = global::FloCurves.V0_8_0.Bezier.Path.PathBooleanOperations
            .PathRemoveInteriorPoints<Coord2>([builder080.Build()], 0.01d);
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixture031 = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", $"flowbetween-full-0.3.1-{host}.csv"));
        var fixture080 = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", $"flowbetween-full-0.8.0-{host}.csv"));
        var expected031 = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(fixture031, "removed");
        var expected080 = PathComplicatedArithmeticV080Tests.ReadExpectedPathSet(fixture080, "removed");
        Assert.Single(expected031);
        Assert.Equal(40, expected031[0].Count);
        Assert.Equal(2, expected080.Count);
        Assert.Equal(42, expected080.Sum(path => path.Count));
        AssertPathSetMatches(result031, expected031);
        AssertPathSetMatchesV080(result080, expected080);
    }

    private static void AssertPathSetMatchesV080(
        IReadOnlyList<global::FloCurves.V0_8_0.Bezier.Path.BezierPath<Coord2>> actual,
        IReadOnlyList<List<double[]>> expected)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var pathIndex = 0; pathIndex < actual.Count; pathIndex++)
        {
            var curves = actual[pathIndex].ToCurves().ToArray();
            Assert.Equal(expected[pathIndex].Count, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var curve = curves[curveIndex];
                var coordinates = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    Assert.InRange(Math.Abs(coordinates[coordinate] - expected[pathIndex][curveIndex][coordinate]), 0d, 1e-6d);
            }
        }
    }
    private static void AssertPathSetMatches(IReadOnlyList<BezierPath<Coord2>> actual,
        IReadOnlyList<List<double[]>> expected)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var pathIndex = 0; pathIndex < actual.Count; pathIndex++)
        {
            var curves = actual[pathIndex].ToCurves().ToArray();
            Assert.Equal(expected[pathIndex].Count, curves.Length);
            for (var curveIndex = 0; curveIndex < curves.Length; curveIndex++)
            {
                var curve = curves[curveIndex];
                var coordinates = new[]
                {
                    curve.StartPoint.X, curve.StartPoint.Y,
                    curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                    curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                    curve.EndPoint.X, curve.EndPoint.Y
                };
                Assert.Equal(8, expected[pathIndex][curveIndex].Length);
                for (var coordinate = 0; coordinate < coordinates.Length; coordinate++)
                    Assert.InRange(Math.Abs(coordinates[coordinate] - expected[pathIndex][curveIndex][coordinate]), 0d, 1e-6d);
            }
        }
    }
}
