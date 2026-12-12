using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathAccuracyV031Tests
{
    [Fact]
    public void AccuracyEdgeMatrixMatchesPinnedRustGraphs()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graphpath-accuracy-edges-0.3.1-windows.csv");
        var cases = ReadCases(File.ReadAllLines(fixturePath));
        Assert.Equal(30, cases.Count);

        foreach (var expected in cases)
        {
            var accuracy = Accuracy(expected.Name);
            GraphPath<Coord2, int> graph;
            bool? changed = null;

            if (expected.Name.StartsWith("combine_near_", StringComparison.Ordinal))
            {
                graph = Rectangle(1.25d, 2.25d, 3.25d, 4.25d, 1)
                    .Merge(Rectangle(3.29d, 4.29d, 5.29d, 6.29d, 2));
                changed = graph.CombineOverlappingPoints(accuracy);
            }
            else if (expected.Name.StartsWith("combine_", StringComparison.Ordinal))
            {
                graph = Rectangle(1.25d, 2.25d, 3.25d, 4.25d, 1)
                    .Merge(Rectangle(10.25d, 12.25d, 12.25d, 14.25d, 2));
                changed = graph.CombineOverlappingPoints(accuracy);
            }
            else if (expected.Name.StartsWith("collide_cross_", StringComparison.Ordinal))
            {
                graph = Rectangle(1d, 1d, 5d, 5d, 1)
                    .Collide(Rectangle(4d, 4d, 9d, 9d, 2), accuracy);
            }
            else if (expected.Name.StartsWith("collide_", StringComparison.Ordinal))
            {
                graph = Rectangle(1.25d, 2.25d, 3.25d, 4.25d, 1)
                    .Collide(Rectangle(10.25d, 12.25d, 12.25d, 14.25d, 2), accuracy);
            }
            else
            {
                graph = Rectangle(1.25d, 2.25d, 3.25d, 4.25d, 1);
                graph.SelfCollide(accuracy);
            }

            if (expected.Changed is not null)
                Assert.Equal(bool.Parse(expected.Changed), changed);
            AssertGraph(expected.Name, graph, expected.Rows);
        }
    }

    private static GraphPath<Coord2, int> Rectangle(double left, double top, double right, double bottom, int label)
    {
        var path = BezierPathBuilder<Coord2>.Start(new Coord2(left, top))
            .LineTo(new Coord2(left, bottom))
            .LineTo(new Coord2(right, bottom))
            .LineTo(new Coord2(right, top))
            .Build();
        return GraphPath<Coord2, int>.FromPath(path, label);
    }

    private static double Accuracy(string caseName)
    {
        var suffix = caseName[(caseName.LastIndexOf('_') + 1)..];
        return suffix switch
        {
            "positive" => 0.1d,
            "negative" => -0.1d,
            "zero" => 0d,
            "nan" => double.NaN,
            "infinity" when caseName.EndsWith("positive_infinity", StringComparison.Ordinal) => double.PositiveInfinity,
            "infinity" => double.NegativeInfinity,
            _ => throw new InvalidDataException($"Unknown accuracy case: {caseName}")
        };
    }

    private static List<ExpectedCase> ReadCases(string[] lines)
    {
        var result = new List<ExpectedCase>();
        for (var index = 0; index < lines.Length;)
        {
            var header = lines[index++].Split(',');
            Assert.Equal("case", header[0]);
            var body = new List<string>();
            while (index < lines.Length && !lines[index].StartsWith("case,", StringComparison.Ordinal))
                body.Add(lines[index++]);
            result.Add(new ExpectedCase(header[1], header[2] == "-" ? null : header[2], body.ToArray()));
        }
        return result;
    }

    private static void AssertGraph(string caseName, GraphPath<Coord2, int> graph, string[] rows)
    {
        var counts = rows[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count);

        var expectedPoints = rows.Where(row => row.StartsWith("point,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal((nuint)expectedPoints.Length, graph.NumPoints);
        for (var pointIndex = 0; pointIndex < expectedPoints.Length; pointIndex++)
        {
            var fields = expectedPoints[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1], CultureInfo.InvariantCulture));
            var actual = graph.PointPosition((nuint)pointIndex);
            AssertNumber(caseName, $"point {pointIndex} x", Number(fields[2]), actual.X);
            AssertNumber(caseName, $"point {pointIndex} y", Number(fields[3]), actual.Y);
        }

        var expectedEdges = rows.Where(row => row.StartsWith("edge,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        var actualEdges = graph.AllEdges().ToArray();
        Assert.Equal(expectedEdges.Length, actualEdges.Length);
        var allRefs = graph.AllEdgeRefs().ToArray();
        for (var edgeIndex = 0; edgeIndex < expectedEdges.Length; edgeIndex++)
        {
            var fields = expectedEdges[edgeIndex];
            var edge = actualEdges[edgeIndex];
            Assert.Equal((nuint)int.Parse(fields[1], CultureInfo.InvariantCulture), edge.StartPointIndex);
            Assert.Equal((nuint)int.Parse(fields[2], CultureInfo.InvariantCulture), edge.EndPointIndex);
            Assert.Equal(int.Parse(fields[3], CultureInfo.InvariantCulture), edge.Label);
            var controls = edge.ControlPoints;
            AssertNumber(caseName, $"edge {edgeIndex} cp1.x", Number(fields[4]), controls.Control1.X);
            AssertNumber(caseName, $"edge {edgeIndex} cp1.y", Number(fields[5]), controls.Control1.Y);
            AssertNumber(caseName, $"edge {edgeIndex} cp2.x", Number(fields[6]), controls.Control2.X);
            AssertNumber(caseName, $"edge {edgeIndex} cp2.y", Number(fields[7]), controls.Control2.Y);
            Assert.Equal(fields[8], edge.Kind.ToString());
            var expectedFollowingIndex = int.Parse(fields[9], CultureInfo.InvariantCulture);
            Assert.Equal(allRefs[expectedFollowingIndex], graph.FollowingEdgeRef((GraphEdgeRef)edge));
        }
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static void AssertNumber(string caseName, string field, double expected, double actual)
    {
        if (double.IsNaN(expected))
        {
            Assert.True(double.IsNaN(actual), $"{caseName} {field}: expected NaN, got {actual:R}.");
            return;
        }
        if (double.IsInfinity(expected))
        {
            Assert.Equal(expected, actual);
            return;
        }
        Assert.True(Math.Abs(expected - actual) <= 1e-8d,
            $"{caseName} {field}: expected {expected:R}, got {actual:R}.");
    }

    private sealed record ExpectedCase(string Name, string? Changed, string[] Rows);
}
