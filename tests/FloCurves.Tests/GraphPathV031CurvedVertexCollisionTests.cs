using System.Globalization;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathV031CurvedVertexCollisionTests
{
    [Fact]
    public void CubicCrossingAtExistingPolygonVertexMatchesPinnedRustGraph()
    {
        var arch = BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .CurveTo((new Coord2(0d, 10d), new Coord2(10d, 10d)), new Coord2(10d, 0d))
            .LineTo(new Coord2(0d, 0d)).Build();
        var polygon = BezierPathBuilder<Coord2>.Start(new Coord2(2d, 9d))
            .LineTo(new Coord2(5d, 7.5d)).LineTo(new Coord2(8d, 6d))
            .LineTo(new Coord2(8d, 12d)).LineTo(new Coord2(2d, 12d)).LineTo(new Coord2(2d, 9d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(arch, 1)
            .Collide(GraphPath<Coord2, int>.FromPath(polygon, 2), 0.01d);

        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            "graphpath-cubic-crosses-existing-vertex-0.3.1.csv");
        var rows = File.ReadAllLines(fixturePath);
        var counts = rows[0].Split(',');
        Assert.Equal((nuint)int.Parse(counts[1], CultureInfo.InvariantCulture), graph.NumPoints);
        Assert.Equal(int.Parse(counts[2], CultureInfo.InvariantCulture), graph.AllEdgeRefs().Count());

        for (var index = 0; index < (int)graph.NumPoints; index++)
        {
            var fields = Assert.Single(rows.Where(row => row.StartsWith($"point,{index},", StringComparison.Ordinal))).Split(',');
            var point = graph.PointPosition((nuint)index);
            Assert.InRange(Math.Abs(point.X - Parse(fields[2])), 0d, 1e-8d);
            Assert.InRange(Math.Abs(point.Y - Parse(fields[3])), 0d, 1e-8d);
        }

        var expectedEdges = rows.Where(row => row.StartsWith("edge,", StringComparison.Ordinal))
            .Select(row => row.Split(',')).GroupBy(fields => int.Parse(fields[1], CultureInfo.InvariantCulture))
            .ToDictionary(group => group.Key, group => group.ToArray());
        var allEdgeRefs = graph.AllEdgeRefs().ToArray();
        for (nuint pointIndex = 0; pointIndex < graph.NumPoints; pointIndex++)
        {
            var actualEdges = graph.EdgesForPoint(pointIndex).ToArray();
            var expected = expectedEdges.TryGetValue((int)pointIndex, out var atPoint) ? atPoint : [];
            Assert.Equal(expected.Length, actualEdges.Length);
            for (var edgeIndex = 0; edgeIndex < expected.Length; edgeIndex++)
            {
                var fields = expected[edgeIndex];
                var edge = actualEdges[edgeIndex];
                Assert.Equal((nuint)int.Parse(fields[1], CultureInfo.InvariantCulture), edge.StartPointIndex);
                Assert.Equal((nuint)int.Parse(fields[2], CultureInfo.InvariantCulture), edge.EndPointIndex);
                Assert.Equal(int.Parse(fields[3], CultureInfo.InvariantCulture), edge.Label);
                var controls = edge.ControlPoints;
                var actual = new[] { controls.Control1.X, controls.Control1.Y, controls.Control2.X, controls.Control2.Y };
                for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                    Assert.InRange(Math.Abs(actual[coordinate] - Parse(fields[4 + coordinate])), 0d, 1e-8d);
                var following = graph.FollowingEdgeRef((GraphEdgeRef)edge);
                Assert.Equal(allEdgeRefs[int.Parse(fields[8], CultureInfo.InvariantCulture)], following);
                Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind);
            }
        }
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
