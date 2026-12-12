using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathMixedCircleRectangleV031Tests
{
    private static readonly int[] Labels = [11, 22, 33, 44];

    [WindowsLinuxFact]
    public void MixedCircleAndRectanglePathsMatchPinnedRustForEveryInsertionOrder()
    {
        var platform = OperatingSystem.IsLinux() ? "linux" : "windows";
        var fixture = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"graphpath-mixed-circle-rectangle-permutations-0.3.1-{platform}.csv");
        var cases = SplitCases(File.ReadAllLines(fixture));
        var orders = Permutations([0, 1, 2, 3]).ToArray();
        Assert.Equal(24, cases.Count);
        Assert.Equal(24, orders.Length);

        for (var caseIndex = 0; caseIndex < orders.Length; caseIndex++)
        {
            var order = orders[caseIndex];
            var graph = GraphPath<Coord2, int>.FromPath(PathFor(order[0]), Labels[order[0]]);
            foreach (var pathIndex in order.Skip(1))
            {
                graph = graph.Collide(GraphPath<Coord2, int>.FromPath(PathFor(pathIndex), Labels[pathIndex]), 0.01d);
            }

            AssertGraphMatchesPinnedCase(graph, cases[caseIndex], order, caseIndex);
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
                if (current is not null) cases.Add(current.ToArray());
                current = [];
            }

            Assert.NotNull(current);
            current!.Add(line);
        }

        if (current is not null) cases.Add(current.ToArray());
        return cases;
    }

    private static void AssertGraphMatchesPinnedCase(GraphPath<Coord2, int> graph,
        IReadOnlyList<string> rows, int[] order, int caseIndex)
    {
        var counts = rows[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)NumberInt(counts[1]), graph.NumPoints);
        Assert.Equal(NumberInt(counts[2]), graph.AllEdgeRefs().Count());

        var caseFields = rows[1].Split(',');
        Assert.Equal("case", caseFields[0]);
        Assert.Equal(caseIndex, NumberInt(caseFields[1]));
        Assert.Equal(order.Select(index => Labels[index]), caseFields.Skip(2).Select(NumberInt));

        var pointRows = rows.Where(row => row.StartsWith("point,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
        for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
        {
            var fields = pointRows[pointIndex];
            Assert.Equal(pointIndex, NumberInt(fields[1]));
            var point = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(fields[2]), point.X, $"case {caseIndex} point {pointIndex} x");
            AssertNear(Number(fields[3]), point.Y, $"case {caseIndex} point {pointIndex} y");
        }

        var edgeRows = rows.Where(row => row.StartsWith("edge,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).GroupBy(fields => NumberInt(fields[1]))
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
                AssertNear(Number(fields[5]), controls.Control1.X, $"case {caseIndex} edge {edgeIndex} cp1.x");
                AssertNear(Number(fields[6]), controls.Control1.Y, $"case {caseIndex} edge {edgeIndex} cp1.y");
                AssertNear(Number(fields[7]), controls.Control2.X, $"case {caseIndex} edge {edgeIndex} cp2.x");
                AssertNear(Number(fields[8]), controls.Control2.Y, $"case {caseIndex} edge {edgeIndex} cp2.y");
                Assert.Equal(fields[9], actual.Kind.ToString());
            }
        }

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = rows.Where(row => row.StartsWith("following,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, NumberInt(followingRows[edgeIndex][1]));
            var next = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            Assert.Equal(NumberInt(followingRows[edgeIndex][2]), Array.IndexOf(edgeRefs, next));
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
                foreach (var order in Visit(offset + 1)) yield return order;
                (values[offset], values[index]) = (values[index], values[offset]);
            }
        }

        return Visit(0);
    }

    private static FloCurves.V0_3_1.Bezier.Path.BezierPath<Coord2> PathFor(int index) => index switch
    {
        0 => new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(-1d, 0d), 5d).ToPath(),
        1 => new FloCurves.V0_3_1.Arc.Circle<Coord2>(new(2d, 1d), 5d).ToPath(),
        2 => BezierPathBuilder<Coord2>.Start(new(-5d, -4d)).LineTo(new(3d, -4d))
            .LineTo(new(3d, 4d)).LineTo(new(-5d, 4d)).LineTo(new(-5d, -4d)).Build(),
        3 => BezierPathBuilder<Coord2>.Start(new(-2d, -5d)).LineTo(new(6d, -5d))
            .LineTo(new(6d, 3d)).LineTo(new(-2d, 3d)).LineTo(new(-2d, -5d)).Build(),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    private static int NumberInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}

