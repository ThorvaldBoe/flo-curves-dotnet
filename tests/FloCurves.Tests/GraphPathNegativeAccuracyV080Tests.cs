using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathNegativeAccuracyV080Tests
{
    [Theory]
    [InlineData("collide_positive", 0.01d)]
    [InlineData("collide_negative", -0.01d)]
    [InlineData("collide_zero", 0d)]
    [InlineData("collide_nan", double.NaN)]
    [InlineData("collide_positive_infinity", double.PositiveInfinity)]
    [InlineData("collide_negative_infinity", double.NegativeInfinity)]
    [InlineData("self_positive", 0.01d)]
    [InlineData("self_negative", -0.01d)]
    [InlineData("self_zero", 0d)]
    [InlineData("self_nan", double.NaN)]
    [InlineData("self_positive_infinity", double.PositiveInfinity)]
    [InlineData("self_negative_infinity", double.NegativeInfinity)]
    public void CollisionMethodsMatchPinnedAccuracyEdgeCases(string caseName, double accuracy)
    {
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graphpath-negative-accuracy-0.8.0.csv"));
        var caseIndex = Array.FindIndex(lines, line => line == $"case,{caseName}");
        Assert.True(caseIndex >= 0, $"Missing oracle case {caseName}.");
        var nextCase = Array.FindIndex(lines, caseIndex + 1, line => line.StartsWith("case,", StringComparison.Ordinal));
        var endIndex = nextCase < 0 ? lines.Length : nextCase;
        var body = lines.Skip(caseIndex + 1).Take(endIndex - caseIndex - 1).ToArray();

        GraphPath<Coord2, int> graph;
        if (caseName.StartsWith("collide_", StringComparison.Ordinal))
        {
            var first = GraphPath<Coord2, int>.FromPath(Line(new(0d, 0d), new(4d, 4d)), 11);
            var second = GraphPath<Coord2, int>.FromPath(Line(new(0d, 4d), new(4d, 0d)), 22);
            graph = first.Collide(second, accuracy);
        }
        else
        {
            var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
                .LineTo(new(4d, 4d))
                .LineTo(new(0d, 4d))
                .LineTo(new(4d, 0d))
                .Build();
            graph = GraphPath<Coord2, int>.FromPath(path, 33);
            graph.SelfCollide(accuracy);
        }

        AssertGraphMatchesOracle(graph, body);
    }

    private static BezierPath<Coord2> Line(Coord2 start, Coord2 end)
        => BezierPathBuilder<Coord2>.Start(start).LineTo(end).Build();

    private static void AssertGraphMatchesOracle(GraphPath<Coord2, int> graph, string[] rows)
    {
        var counts = rows.Single(row => row.StartsWith("counts,", StringComparison.Ordinal)).Split(',');
        Assert.Equal(3, counts.Length);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        var edgeRefs = graph.AllEdgeRefs().ToArray();
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), edgeRefs.Length);

        var expectedPoints = rows.Where(row => row.StartsWith("point,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)expectedPoints.Length);
        for (var pointIndex = 0; pointIndex < expectedPoints.Length; pointIndex++)
        {
            var fields = expectedPoints[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1], CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(fields[2]), point.X);
            AssertNear(Number(fields[3]), point.Y);

            var expectedEdges = rows.Where(row => row.StartsWith($"edge,{pointIndex},", StringComparison.Ordinal))
                .Select(row => row.Split(',')).ToArray();
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            Assert.Equal(expectedEdges.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < expectedEdges.Length; edgeIndex++)
            {
                var edgeFields = expectedEdges[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(edgeFields[1], CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(edgeFields[2], CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(edgeFields[3], CultureInfo.InvariantCulture), edge.Label);
                var controls = edge.ControlPoints;
                AssertNear(Number(edgeFields[4]), controls.Control1.X);
                AssertNear(Number(edgeFields[5]), controls.Control1.Y);
                AssertNear(Number(edgeFields[6]), controls.Control2.X);
                AssertNear(Number(edgeFields[7]), controls.Control2.Y);
                var followingIndex = int.Parse(edgeFields[8], CultureInfo.InvariantCulture);
                var actualFollowingIndex = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef((GraphEdgeRef)edge));
                Assert.Equal(followingIndex, actualFollowingIndex);
            }
        }
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void AssertNear(double expected, double actual)
        => Assert.InRange(Math.Abs(expected - actual), 0d, 1e-12d);
}