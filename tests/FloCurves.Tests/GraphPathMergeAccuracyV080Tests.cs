using System.Globalization;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathMergeAccuracyV080Tests
{
    [Theory]
    [InlineData("positive", 0.1d, true)]
    [InlineData("negative", -0.1d, true)]
    [InlineData("zero", 0d, false)]
    [InlineData("nan", double.NaN, false)]
    [InlineData("positive_infinity", double.PositiveInfinity, true)]
    [InlineData("negative_infinity", double.NegativeInfinity, true)]
    public void CombineOverlappingPointsMatchesPinnedAccuracyEdgeCases(string caseName, double accuracy, bool expectedChanged)
    {
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graphpath-merge-accuracy-0.8.0.csv"));
        var caseIndex = Array.FindIndex(lines, line => line.StartsWith($"case,{caseName},", StringComparison.Ordinal));
        Assert.True(caseIndex >= 0, $"Missing oracle case {caseName}.");
        var nextCase = Array.FindIndex(lines, caseIndex + 1, line => line.StartsWith("case,", StringComparison.Ordinal));
        var endIndex = nextCase < 0 ? lines.Length : nextCase;
        var header = lines[caseIndex].Split(',');
        Assert.Equal(4, header.Length);
        var expectedResult = bool.Parse(header[3]);
        Assert.Equal(expectedChanged, expectedResult);
        var body = lines.Skip(caseIndex + 1).Take(endIndex - caseIndex - 1).ToArray();

        var first = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d)).LineTo(new Coord2(4d, 2d)).Build();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(0.05d, 0d)).LineTo(new Coord2(8d, 2d)).Build();
        var graph = GraphPath<Coord2, int>.FromMergedPaths(new[]
        {
            ((FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>)first, 11),
            ((FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>)second, 22)
        });

        Assert.Equal(expectedResult, graph.CombineOverlappingPoints(accuracy));
        AssertGraphMatchesOracle(graph, body);
    }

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
            var pointFields = expectedPoints[pointIndex];
            Assert.Equal(pointIndex, int.Parse(pointFields[1], CultureInfo.InvariantCulture));
            var point = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(pointFields[2]), point.X);
            AssertNear(Number(pointFields[3]), point.Y);

            var expectedEdges = rows.Where(row => row.StartsWith($"edge,{pointIndex},", StringComparison.Ordinal))
                .Select(row => row.Split(',')).ToArray();
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            Assert.Equal(expectedEdges.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < expectedEdges.Length; edgeIndex++)
            {
                var fields = expectedEdges[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1], CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2], CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3], CultureInfo.InvariantCulture), edge.Label);
                var controls = edge.ControlPoints;
                AssertNear(Number(fields[4]), controls.Control1.X);
                AssertNear(Number(fields[5]), controls.Control1.Y);
                AssertNear(Number(fields[6]), controls.Control2.X);
                AssertNear(Number(fields[7]), controls.Control2.Y);
                var expectedFollowing = int.Parse(fields[8], CultureInfo.InvariantCulture);
                var actualFollowing = Array.IndexOf(edgeRefs, graph.FollowingEdgeRef((GraphEdgeRef)edge));
                Assert.Equal(expectedFollowing, actualFollowing);
            }
        }
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void AssertNear(double expected, double actual)
        => Assert.InRange(Math.Abs(expected - actual), 0d, 1e-12d);
}