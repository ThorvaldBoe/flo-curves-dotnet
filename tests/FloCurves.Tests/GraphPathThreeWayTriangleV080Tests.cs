using System.Globalization;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathThreeWayTriangleV080Tests
{
    private static readonly Coord2[] Directions =
    [
        new(1d, 0d),
        new(0.5d, 0.8660254037844386d),
        new(-0.5d, 0.8660254037844386d)
    ];

    private static readonly Coord2[] ApexDirections =
    [
        new(0d, 1d),
        new(-0.8660254037844386d, 0.5d),
        new(-0.8660254037844386d, -0.5d)
    ];

    [Theory]
    [InlineData(0, 1, 2, 0)]
    [InlineData(0, 2, 1, 1)]
    [InlineData(1, 0, 2, 2)]
    [InlineData(1, 2, 0, 3)]
    [InlineData(2, 0, 1, 4)]
    [InlineData(2, 1, 0, 5)]
    public void ThreeClosedTriangleCollisionsMatchPinnedRustPermutation(
        int firstId, int secondId, int thirdId, int caseId)
    {
        var order = new[] { firstId, secondId, thirdId };
        var graph = GraphPath<Coord2, int>.FromPath(Triangle(firstId), Label(firstId))
            .Collide(GraphPath<Coord2, int>.FromPath(Triangle(secondId), Label(secondId)), 0.01d)
            .Collide(GraphPath<Coord2, int>.FromPath(Triangle(thirdId), Label(thirdId)), 0.01d);

        var platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixtureName = $"graphpath-three-triangle-order-{caseId:D3}-0.8.0-{platform}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var counts = lines[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count);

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
                Assert.Equal(10, fields.Length);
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

        var centralPointIndex = Enumerable.Range(0, checked((int)graph.NumPoints))
            .OrderBy(index => graph.PointPosition((nuint)index).Magnitude())
            .First();
        Assert.True(graph.PointPosition((nuint)centralPointIndex).Magnitude() < 1e-6d);
        var centralEdges = graph.EdgesForPoint((nuint)centralPointIndex).ToArray();
        Assert.Equal(new[] { 11, 22, 33 }, centralEdges.Select(edge => edge.Label).Order());
    }

    [Theory]
    [InlineData(0, 1, 2, 0)]
    [InlineData(0, 2, 1, 1)]
    [InlineData(1, 0, 2, 2)]
    [InlineData(1, 2, 0, 3)]
    [InlineData(2, 0, 1, 4)]
    [InlineData(2, 1, 0, 5)]
    public void ThreeCurvedCircleCollisionsMatchPinnedRustPermutation(
        int firstId, int secondId, int thirdId, int caseId)
    {
        var order = new[] { firstId, secondId, thirdId };
        var graph = FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>
            .FromPath(Circle(firstId), Label(firstId))
            .Collide(FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>
                .FromPath(Circle(secondId), Label(secondId)), 0.01d)
            .Collide(FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>
                .FromPath(Circle(thirdId), Label(thirdId)), 0.01d);

        var platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        var fixtureName = $"graphpath-three-circle-order-{caseId:D3}-0.8.0-{platform}.csv";
        var lines = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName));
        var counts = lines[0].Split(',');
        Assert.Equal("counts", counts[0]);
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count);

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

    private static int Label(int triangleId) => (triangleId + 1) * 11;

    private static BezierPath<Coord2> Triangle(int index)
    {
        var direction = Directions[index];
        var apex = ApexDirections[index];
        var start = new Coord2(-4d * direction.X, -4d * direction.Y);
        return BezierPathBuilder<Coord2>.Start(start)
            .LineTo(new Coord2(4d * direction.X, 4d * direction.Y))
            .LineTo(new Coord2(4d * apex.X, 4d * apex.Y))
            .LineTo(start)
            .Build();
    }

    private static BezierPath<Coord2> Circle(int index)
    {
        var (center, radius) = index switch
        {
            0 => (new Coord2(-4d, 0d), 5.2d),
            1 => (new Coord2(4d, 0d), 5.2d),
            2 => (new Coord2(0d, 7d), 5.2d),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        return new FloCurves.V0_8_0.Arc.Circle<Coord2>(center, radius).ToPath();
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static void AssertNear(double expected, double actual, string field) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-6d,
            $"{field}: expected {expected:R}, actual {actual:R}.");
}
