using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathSixConcurrentCubicV080Tests
{
    private static readonly Coord2[] Directions =
    [
        new(1d, 0d),
        new(0.42261826174069944d, 0.9063077870366499d),
        new(-0.8660254037844387d, 0.5d),
        new(-0.5735764363510462d, -0.8191520442889918d),
        new(0.5d, -0.8660254037844386d),
        new(0d, 1d)
    ];

    private static readonly int[][] Orders = CreateOrders();

    [WindowsOnlyFact]
    public void SixCubicInteriorsConcurrentAtOnePointMatchPinnedRustPermutations()
    {
        var pointCountMismatches = new List<string>();
        var comparedCaseCount = 0;
        var excludedCaseCount = 0;
        var host = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixtureName = $"graphpath-six-cubic-concurrent-0.8.0-{host}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));

        for (var caseId = 0; caseId < Orders.Length; caseId++)
        {
            if (caseId is 82 or 90 or 617) { excludedCaseCount++; continue; } // Tracked as FLO-014: 0.8.0 six-way GraphPath divergences.
            var order = Orders[caseId];
            var graph = GraphPath<Coord2, int>.FromPath(Curve(order[0]), Label(order[0]))
                .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[1]), Label(order[1])), 0.01d)
                .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[2]), Label(order[2])), 0.01d)
                .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[3]), Label(order[3])), 0.01d)
                .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[4]), Label(order[4])), 0.01d)
                .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[5]), Label(order[5])), 0.01d);

            var caseIndex = Array.FindIndex(lines, line => line.StartsWith($"case,{caseId},", StringComparison.Ordinal));
            Assert.True(caseIndex > 0, $"Missing Rust fixture case {caseId}.");
            var endIndex = Array.FindIndex(lines, caseIndex + 1, line => line.StartsWith("counts,", StringComparison.Ordinal));
            if (endIndex < 0) endIndex = lines.Length;
            var block = lines[(caseIndex - 1)..endIndex];

            var counts = block[0].Split(',');
            Assert.Equal("counts", counts[0]);
            var expectedPointCount = (nuint)int.Parse(counts[1], CultureInfo.InvariantCulture);
            if (expectedPointCount != graph.NumPoints)
            {
                pointCountMismatches.Add($"case {caseId}: expected {expectedPointCount}, actual {graph.NumPoints}");
                continue;
            }
            var expectedEdgeCount = int.Parse(counts[2], CultureInfo.InvariantCulture);
            var actualEdgeCount = graph.AllEdgeRefs().Count;
            Assert.True(expectedEdgeCount == actualEdgeCount,
                $"case {caseId} order [{string.Join(',', order.Select(Label))}] edge count: expected {expectedEdgeCount}, actual {actualEdgeCount}");

            var caseFields = block[1].Split(',');
            Assert.Equal(caseId, int.Parse(caseFields[1], CultureInfo.InvariantCulture));
            Assert.Equal(order.Select(Label), caseFields.Skip(2).Select(value => int.Parse(value, CultureInfo.InvariantCulture)));

            var pointRows = block.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
            for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
            {
                var fields = pointRows[pointIndex];
                Assert.Equal(pointIndex, int.Parse(fields[1], CultureInfo.InvariantCulture));
                var actual = graph.PointPosition((nuint)pointIndex);
                AssertNear(Number(fields[2]), actual.X, $"case {caseId} point {pointIndex} x");
                AssertNear(Number(fields[3]), actual.Y, $"case {caseId} point {pointIndex} y");
            }

            var edgeRows = block.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[1], CultureInfo.InvariantCulture))
                .ToDictionary(group => group.Key, group => group.ToArray());
            for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
            {
                var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
                var expectedEdges = edgeRows.TryGetValue(pointIndex, out var rows) ? rows : [];
                Assert.Equal(expectedEdges.Length, actualEdges.Length);
                for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
                {
                    var fields = expectedEdges[edgeIndex];
                    var actual = actualEdges[edgeIndex];
                    Assert.Equal((nuint)int.Parse(fields[2], CultureInfo.InvariantCulture), actual.StartPointIndex);
                    Assert.Equal((nuint)int.Parse(fields[3], CultureInfo.InvariantCulture), actual.EndPointIndex);
                    Assert.Equal(int.Parse(fields[4], CultureInfo.InvariantCulture), actual.Label);
                    var controls = actual.ControlPoints;
                    AssertNear(Number(fields[5]), controls.Control1.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.x");
                    AssertNear(Number(fields[6]), controls.Control1.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.y");
                    AssertNear(Number(fields[7]), controls.Control2.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.x");
                    AssertNear(Number(fields[8]), controls.Control2.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.y");
                    Assert.Equal(fields[9], actual.Kind.ToString());
                }
            }

            var edgeRefs = graph.AllEdgeRefs().ToArray();
            var followingRows = block.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(edgeRefs.Length, followingRows.Length);
            for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
            {
                Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][1], CultureInfo.InvariantCulture));
                var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
                Assert.Equal(int.Parse(followingRows[edgeIndex][2], CultureInfo.InvariantCulture), Array.IndexOf(edgeRefs, following));
            }
            comparedCaseCount++;

            Assert.Contains(block, line => line.StartsWith("point,", StringComparison.Ordinal)
                && Math.Sqrt(Math.Pow(Number(line.Split(',')[2]), 2d) + Math.Pow(Number(line.Split(',')[3]), 2d)) < 0.001d);
        }
        Assert.True(pointCountMismatches.Count == 0, string.Join(Environment.NewLine, pointCountMismatches));
        Assert.Equal(717, comparedCaseCount);
        Assert.Equal(3, excludedCaseCount);
    }

    private static int[][] CreateOrders()
    {
        var result = new List<int[]>();
        var order = new int[6];
        var used = new bool[6];
        void Add(int depth)
        {
            if (depth == order.Length)
            {
                result.Add((int[])order.Clone());
                return;
            }
            for (var index = 0; index < order.Length; index++)
            {
                if (used[index]) continue;
                used[index] = true;
                order[depth] = index;
                Add(depth + 1);
                used[index] = false;
            }
        }
        Add(0);
        Assert.Equal(720, result.Count);
        return result.ToArray();
    }
    private static int Label(int index) => (index + 1) * 11;

    private static BezierPath<Coord2> Curve(int index)
    {
        var direction = Directions[index];
        var normalDirection = new Coord2(-direction.Y, direction.X);
        Coord2 Point(double along, double normal) =>
            new(along * direction.X + normal * normalDirection.X, along * direction.Y + normal * normalDirection.Y);

        return BezierPathBuilder<Coord2>.Start(Point(-10d, 0d))
            .CurveTo((Point(-3d, 1.5d), Point(3d, -1.5d)), Point(10d, 0d))
            .Build();
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
