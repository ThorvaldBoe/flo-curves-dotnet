using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathThreeWayCircleV031Tests
{
    [WindowsLinuxTheory]
    [InlineData(0, 1, 2, 0)]
    [InlineData(0, 2, 1, 1)]
    [InlineData(1, 0, 2, 2)]
    [InlineData(1, 2, 0, 3)]
    [InlineData(2, 0, 1, 4)]
    [InlineData(2, 1, 0, 5)]
    public void ThreeIrregularClosedCircleCollisionsMatchPinnedRustPermutation(
        int firstId, int secondId, int thirdId, int caseId)
    {
        var order = new[] { firstId, secondId, thirdId };
        var graph = GraphPath<Coord2, int>.FromPath(Circle(firstId), Label(firstId))
            .Collide(GraphPath<Coord2, int>.FromPath(Circle(secondId), Label(secondId)), 0.01d)
            .Collide(GraphPath<Coord2, int>.FromPath(Circle(thirdId), Label(thirdId)), 0.01d);

        var platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixtureName = $"graphpath-three-circle-order-{caseId:D3}-0.3.1-{platform}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var counts = lines[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count());

        var caseFields = lines[1].Split(',');
        Assert.Equal("case", caseFields[0]);
        Assert.Equal(caseId, int.Parse(caseFields[1], CultureInfo.InvariantCulture));
        Assert.Equal(order.Select(Label), caseFields.Skip(2).Select(value => int.Parse(value, CultureInfo.InvariantCulture)));

        var pointRows = lines.Where(line => line.StartsWith("point,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(graph.NumPoints, (nuint)pointRows.Length);
        for (var pointIndex = 0; pointIndex < pointRows.Length; pointIndex++)
        {
            var fields = pointRows[pointIndex];
            Assert.Equal(pointIndex, int.Parse(fields[1], CultureInfo.InvariantCulture));
            var actual = graph.PointPosition((nuint)pointIndex);
            AssertNear(Number(fields[2]), actual.X, $"point {pointIndex} x");
            AssertNear(Number(fields[3]), actual.Y, $"point {pointIndex} y");
        }

        var edgeRows = lines.Where(line => line.StartsWith("edge,", StringComparison.Ordinal))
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
                AssertNear(Number(fields[5]), controls.Control1.X, $"point {pointIndex} edge {edgeIndex} cp1.x");
                AssertNear(Number(fields[6]), controls.Control1.Y, $"point {pointIndex} edge {edgeIndex} cp1.y");
                AssertNear(Number(fields[7]), controls.Control2.X, $"point {pointIndex} edge {edgeIndex} cp2.x");
                AssertNear(Number(fields[8]), controls.Control2.Y, $"point {pointIndex} edge {edgeIndex} cp2.y");
                Assert.Equal(fields[9], actual.Kind.ToString());
            }
        }

        var edgeRefs = graph.AllEdgeRefs().ToArray();
        var followingRows = lines.Where(line => line.StartsWith("following,", StringComparison.Ordinal))
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(edgeRefs.Length, followingRows.Length);
        for (var edgeIndex = 0; edgeIndex < edgeRefs.Length; edgeIndex++)
        {
            Assert.Equal(edgeIndex, int.Parse(followingRows[edgeIndex][1], CultureInfo.InvariantCulture));
            var following = graph.FollowingEdgeRef(edgeRefs[edgeIndex]);
            Assert.Equal(int.Parse(followingRows[edgeIndex][2], CultureInfo.InvariantCulture),
                Array.IndexOf(edgeRefs, following));
        }
    }

    private static int Label(int circleId) => (circleId + 1) * 11;

    private static BezierPath<Coord2> Circle(int index)
    {
        var (center, radius) = index switch
        {
            0 => (new Coord2(-5d, 0d), 6d),
            1 => (new Coord2(4d, 1d), 6.5d),
            2 => (new Coord2(0d, 8d), 5.8d),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        return new FloCurves.V0_3_1.Arc.Circle<Coord2>(center, radius).ToPath();
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
