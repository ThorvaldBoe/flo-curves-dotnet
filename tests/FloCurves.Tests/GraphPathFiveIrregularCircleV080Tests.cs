using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathFiveIrregularCircleV080Tests
{
    private static readonly Coord2[] Centers =
    [
        new(-4d, -1d),
        new(1d, 5d),
        new(6d, 0d),
        new(1d, -6d),
        new(-5d, -5d)
    ];

    [WindowsLinuxFact]
    public void FiveIrregularCurvedPathsMatchPinnedRustForEveryInsertionOrder()
    {
        var platform = OperatingSystem.IsLinux() ? "linux" : "windows";
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"graphpath-five-irregular-circle-permutations-0.8.0-{platform}.csv");
        var lines = File.ReadAllLines(path);
        var cases = SplitCases(lines);
        var orders = Permutations([0, 1, 2, 3, 4]).ToArray();
        Assert.Equal(120, cases.Count);
        Assert.Equal(120, orders.Length);

        for (var caseIndex = 0; caseIndex < orders.Length; caseIndex++)
        {
            var order = orders[caseIndex];
            var rows = cases[caseIndex];
            var graph = GraphPath<Coord2, int>.FromPath(Circle(order[0]), Label(order[0]));
            foreach (var circleIndex in order.Skip(1))
            {
                graph = graph.Collide(
                    GraphPath<Coord2, int>.FromPath(Circle(circleIndex), Label(circleIndex)), 0.01d);
            }

            AssertGraphMatchesPinnedCase(graph, rows, order, caseIndex);
        }
    }

    private static List<string[]> SplitCases(IEnumerable<string> lines)
    {
        var cases = new List<string[]>();
        List<string>? current = null;
        foreach (var line in lines)
        {
            if (line.StartsWith("counts,", StringComparison.Ordinal))
            {
                if (current is not null)
                    cases.Add(current.ToArray());
                current = [];
            }

            Assert.NotNull(current);
            current!.Add(line);
        }

        if (current is not null)
            cases.Add(current.ToArray());
        return cases;
    }

    private static void AssertGraphMatchesPinnedCase(GraphPath<Coord2, int> graph,
        IReadOnlyList<string> rows, int[] order, int caseIndex)
    {
        var counts = rows[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count());

        var caseFields = rows[1].Split(',');
        Assert.Equal("case", caseFields[0]);
        Assert.Equal(caseIndex, int.Parse(caseFields[1], CultureInfo.InvariantCulture));
        Assert.Equal(order.Select(Label), caseFields.Skip(2).Select(NumberInt));

        var pointRows = rows.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
        for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
        {
            var fields = pointRows[pointIndex];
            Assert.Equal(pointIndex, NumberInt(fields[1]));
            var point = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(fields[2]), point.X, $"case {caseIndex} point {pointIndex} x");
            AssertNear(Number(fields[3]), point.Y, $"case {caseIndex} point {pointIndex} y");
        }

        var edgeRows = rows.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
            .Select(line => line.Split(','))
            .GroupBy(fields => NumberInt(fields[1]))
            .ToDictionary(group => group.Key, group => group.ToArray());
        for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
            var expectedEdges = edgeRows.TryGetValue(pointIndex, out var saved) ? saved : [];
            Assert.Equal(expectedEdges.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
            {
                var fields = expectedEdges[edgeIndex];
                Assert.Equal(10, fields.Length);
                var actual = actualEdges[edgeIndex];
                Assert.Equal((nuint)NumberInt(fields[2]), actual.StartPointIndex);
                Assert.Equal((nuint)NumberInt(fields[3]), actual.EndPointIndex);
                Assert.Equal(NumberInt(fields[4]), actual.Label);
                var controls = actual.ControlPoints;
                AssertNear(Number(fields[5]), controls.Control1.X, $"case {caseIndex} point {pointIndex} edge {edgeIndex} cp1.x");
                AssertNear(Number(fields[6]), controls.Control1.Y, $"case {caseIndex} point {pointIndex} edge {edgeIndex} cp1.y");
                AssertNear(Number(fields[7]), controls.Control2.X, $"case {caseIndex} point {pointIndex} edge {edgeIndex} cp2.x");
                AssertNear(Number(fields[8]), controls.Control2.Y, $"case {caseIndex} point {pointIndex} edge {edgeIndex} cp2.y");
                Assert.Equal(fields[9], actual.Kind.ToString());
            }
        }

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = rows.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, NumberInt(followingRows[edgeIndex][1]));
            var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            Assert.Equal(NumberInt(followingRows[edgeIndex][2]), Array.IndexOf(edgeRefs, following));
        }
    }

    private static IEnumerable<int[]> Permutations(int[] values)
    {
        IEnumerable<int[]> Visit(int offset)
        {
            if (offset == values.Length)
            {
                yield return values.ToArray();
                yield break;
            }

            for (var index = offset; index < values.Length; index++)
            {
                (values[offset], values[index]) = (values[index], values[offset]);
                foreach (var permutation in Visit(offset + 1))
                    yield return permutation;
                (values[offset], values[index]) = (values[index], values[offset]);
            }
        }

        return Visit(0);
    }

    private static FloCurves.V0_8_0.Bezier.Path.BezierPath<Coord2> Circle(int index)
        => new FloCurves.V0_8_0.Arc.Circle<Coord2>(Centers[index], 6.5d).ToPath();

    private static int Label(int circleIndex) => (circleIndex + 1) * 11;

    private static int NumberInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}


