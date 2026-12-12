using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathNearConcurrentCubicMatrixV031Tests
{
    private static readonly Coord2[] Directions =
    [
        new(1d, 0d),
        new(-0.5d, 0.8660254037844386d),
        new(-0.5d, -0.8660254037844386d)
    ];

    private static readonly double[] Offsets = [-0.1d, -0.01d, -0.001d, -0.0001d, 0d, 0.0001d, 0.001d, 0.01d, 0.1d];
    private static readonly int[][] Orders =
    [
        [0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]
    ];

    [WindowsLinuxFact]
    public void ThirdCubicNearConcurrentOffsetsMatchPinnedRustGraphs()
    {
        var fixtureName = OperatingSystem.IsWindows()
            ? "graphpath-near-concurrent-cubic-matrix-0.3.1.csv"
            : "graphpath-near-concurrent-cubic-matrix-0.3.1-linux.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        for (var offsetIndex = 0; offsetIndex < Offsets.Length; offsetIndex++)
        {
            for (var orderIndex = 0; orderIndex < Orders.Length; orderIndex++)
            {
                var caseId = offsetIndex * Orders.Length + orderIndex;
                var offset = Offsets[offsetIndex];
                var order = Orders[orderIndex];
                var graph = GraphPath<Coord2, int>.FromPath(Curve(order[0], offset), Label(order[0]))
                    .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[1], offset), Label(order[1])), 0.01d)
                    .Collide(GraphPath<Coord2, int>.FromPath(Curve(order[2], offset), Label(order[2])), 0.01d);

                var start = Array.FindIndex(lines, line => line.StartsWith($"counts,{caseId},", StringComparison.Ordinal));
                Assert.True(start >= 0, $"Missing Rust case {caseId}.");
                var end = Array.FindIndex(lines, start + 1, line => line.StartsWith("counts,", StringComparison.Ordinal));
                if (end < 0) end = lines.Length;
                var block = lines[start..end];

                var counts = block[0].Split(',');
                Assert.Equal((nuint)int.Parse(counts[2], CultureInfo.InvariantCulture), graph.NumPoints);
                Assert.Equal(int.Parse(counts[3], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count);
                var caseFields = block[1].Split(',');
                Assert.Equal(Number(caseFields[2]), offset);
                Assert.Equal(order.Select(Label), caseFields.Skip(3).Select(value => int.Parse(value, CultureInfo.InvariantCulture)));

                var pointRows = block.Where(line => line.StartsWith($"point,{caseId},", StringComparison.Ordinal)).Select(line => line.Split(',')).ToArray();
                Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
                for (var i = 0; i < pointRows.Length; i++)
                {
                    var fields = pointRows[i];
                    Assert.Equal(i, int.Parse(fields[2], CultureInfo.InvariantCulture));
                    var actual = graph.PointPosition((nuint)i);
                    AssertNear(Number(fields[3]), actual.X, $"case {caseId} point {i} x");
                    AssertNear(Number(fields[4]), actual.Y, $"case {caseId} point {i} y");
                }

                var edgeRows = block.Where(line => line.StartsWith($"edge,{caseId},", StringComparison.Ordinal))
                    .Select(line => line.Split(',')).GroupBy(fields => int.Parse(fields[2], CultureInfo.InvariantCulture))
                    .ToDictionary(group => group.Key, group => group.ToArray());
                for (var pointIndex = 0; pointIndex < checked((int)graph.NumPoints); pointIndex++)
                {
                    var actualEdges = graph.EdgesForPoint((nuint)pointIndex).ToArray();
                    var expected = edgeRows.TryGetValue(pointIndex, out var rows) ? rows : [];
                    Assert.Equal(expected.Length, actualEdges.Length);
                    for (var edgeIndex = 0; edgeIndex < actualEdges.Length; edgeIndex++)
                    {
                        var fields = expected[edgeIndex];
                        var actual = actualEdges[edgeIndex];
                        Assert.Equal((nuint)int.Parse(fields[3], CultureInfo.InvariantCulture), actual.StartPointIndex);
                        Assert.Equal((nuint)int.Parse(fields[4], CultureInfo.InvariantCulture), actual.EndPointIndex);
                        Assert.Equal(int.Parse(fields[5], CultureInfo.InvariantCulture), actual.Label);
                        var controls = actual.ControlPoints;
                        AssertNear(Number(fields[6]), controls.Control1.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.x");
                        AssertNear(Number(fields[7]), controls.Control1.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp1.y");
                        AssertNear(Number(fields[8]), controls.Control2.X, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.x");
                        AssertNear(Number(fields[9]), controls.Control2.Y, $"case {caseId} point {pointIndex} edge {edgeIndex} cp2.y");
                        Assert.Equal(fields[10], actual.Kind.ToString());
                    }
                }

                var edgeRefs = graph.AllEdgeRefs().ToArray();
                var followingRows = block.Where(line => line.StartsWith($"following,{caseId},", StringComparison.Ordinal)).Select(line => line.Split(',')).ToArray();
                Assert.Equal(edgeRefs.Length, followingRows.Length);
                for (var i = 0; i < edgeRefs.Length; i++)
                {
                    Assert.Equal(i, int.Parse(followingRows[i][2], CultureInfo.InvariantCulture));
                    var following = graph.FollowingEdgeRef(edgeRefs[i]);
                    Assert.Equal(int.Parse(followingRows[i][3], CultureInfo.InvariantCulture), Array.IndexOf(edgeRefs, following));
                }
            }
        }
    }

    private static int Label(int index) => (index + 1) * 11;

    private static BezierPath<Coord2> Curve(int index, double offset)
    {
        var direction = Directions[index];
        var normalDirection = new Coord2(-direction.Y, direction.X);
        var shift = index == 2 ? offset : 0d;
        Coord2 Point(double along, double normal) =>
            new(along * direction.X + (normal + shift) * normalDirection.X,
                along * direction.Y + (normal + shift) * normalDirection.Y);

        return BezierPathBuilder<Coord2>.Start(Point(-10d, 0d))
            .CurveTo((Point(-3d, 1.5d), Point(3d, -1.5d)), Point(10d, 0d))
            .Build();
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
