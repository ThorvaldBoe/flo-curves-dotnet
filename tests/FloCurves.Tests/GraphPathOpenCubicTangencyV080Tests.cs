using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathOpenCubicTangencyV080Tests
{
    [Fact]
    public void OpenCubicInteriorTangencyMatchesPinnedRustAcrossOrientations()
    {
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graphpath-open-cubic-tangency-0.8.0.csv");
        var cases = SplitCases(File.ReadAllLines(fixturePath));
        Assert.Equal(8, cases.Count);

        for (var caseId = 0; caseId < cases.Count; caseId++)
        {
            var rows = cases[caseId];
            var header = rows[1].Split(',');
            Assert.Equal("case", header[0]);
            Assert.Equal(caseId, NumberInt(header[1]));
            var reverseUpper = NumberInt(header[2]) != 0;
            var reverseLower = NumberInt(header[3]) != 0;
            var reverseOperands = NumberInt(header[4]) != 0;

            var upper = Curve(upper: true);
            var lower = Curve(upper: false);
            if (reverseUpper) upper = upper.Reversed();
            if (reverseLower) lower = lower.Reversed();
            var upperGraph = GraphPath<Coord2, int>.FromPath(upper, 1);
            var lowerGraph = GraphPath<Coord2, int>.FromPath(lower, 2);
            var graph = reverseOperands
                ? lowerGraph.Collide(upperGraph, 0.01d)
                : upperGraph.Collide(lowerGraph, 0.01d);

            AssertGraphMatches(graph, rows, caseId, reverseUpper, reverseLower, reverseOperands);
        }
    }

    private static BezierPath<Coord2> Curve(bool upper)
    {
        var sign = upper ? 1d : -1d;
        return BezierPathBuilder<Coord2>.Start(new Coord2(0d, sign * 0.25d))
            .CurveTo((new Coord2(1d / 3d, sign * -1d / 12d),
                      new Coord2(2d / 3d, sign * -1d / 12d)),
                     new Coord2(1d, sign * 0.25d))
            .Build();
    }

    private static List<string[]> SplitCases(IEnumerable<string> lines)
    {
        var cases = new List<string[]>();
        List<string>? current = null;
        foreach (var line in lines)
        {
            if (line.StartsWith("counts,", StringComparison.Ordinal))
            {
                if (current is not null) cases.Add(current.ToArray());
                current = [];
            }
            Assert.NotNull(current);
            current!.Add(line);
        }
        if (current is not null) cases.Add(current.ToArray());
        return cases;
    }

    private static void AssertGraphMatches(GraphPath<Coord2, int> graph, IReadOnlyList<string> rows,
        int caseId, bool reverseUpper, bool reverseLower, bool reverseOperands)
    {
        var counts = rows[0].Split(',');
        Assert.Equal(caseId, NumberInt(counts[1]));
        Assert.Equal((nuint)NumberInt(counts[2]), graph.NumPoints);
        Assert.Equal(NumberInt(counts[3]), graph.AllEdgeRefs().Count());

        var header = rows[1].Split(',');
        Assert.Equal(reverseUpper ? 1 : 0, NumberInt(header[2]));
        Assert.Equal(reverseLower ? 1 : 0, NumberInt(header[3]));
        Assert.Equal(reverseOperands ? 1 : 0, NumberInt(header[4]));

        var pointRows = rows.Where(row => row.StartsWith("point,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
        for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
        {
            var fields = pointRows[pointIndex];
            Assert.Equal(pointIndex, NumberInt(fields[1]));
            var actual = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(fields[2]), actual.X, $"case {caseId} point {pointIndex} x");
            AssertNear(Number(fields[3]), actual.Y, $"case {caseId} point {pointIndex} y");

            var expectedEdges = rows.Where(row => row.StartsWith("edge,", StringComparison.Ordinal))
                .Select(row => row.Split(','))
                .Where(edgeFields => NumberInt(edgeFields[1]) == pointIndex).ToArray();
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            Assert.Equal(expectedEdges.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
            {
                var edgeFields = expectedEdges[edgeIndex];
                var actualEdge = actualEdges[edgeIndex];
                Assert.Equal((nuint)NumberInt(edgeFields[1]), actualEdge.StartPointIndex);
                Assert.Equal((nuint)NumberInt(edgeFields[2]), actualEdge.EndPointIndex);
                Assert.Equal(NumberInt(edgeFields[3]), actualEdge.Label);
                var controls = actualEdge.ControlPoints;
                AssertNear(Number(edgeFields[4]), controls.Control1.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.x");
                AssertNear(Number(edgeFields[5]), controls.Control1.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.y");
                AssertNear(Number(edgeFields[6]), controls.Control2.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.x");
                AssertNear(Number(edgeFields[7]), controls.Control2.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.y");
                Assert.Equal(edgeFields[8], actualEdge.Kind.ToString());
            }
        }

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = rows.Where(row => row.StartsWith("following,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, NumberInt(followingRows[edgeIndex][1]));
            var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            Assert.Equal(NumberInt(followingRows[edgeIndex][2]), Array.IndexOf(edgeRefs, following));
        }
    }

    private static int NumberInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-8d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
