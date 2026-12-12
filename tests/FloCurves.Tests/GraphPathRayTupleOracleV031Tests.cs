using System.Globalization;
using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathRayTupleOracleV031Tests
{
    [Fact]
    public void RepresentativeGraphRayHitsMatchPinnedRust031Tuples()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "graph-ray-tuples-0.3.1.csv"));
        var expectedByCase = fixture.Select(line => line.Split(','))
            .GroupBy(fields => fields[1], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);

        var square = Path(new(0d, 0d), new(10d, 0d), new(10d, 10d), new(0d, 10d), new(0d, 0d));
        var arch = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(0d, 8d), new(10d, 8d)), new(10d, 0d))
            .LineTo(new(0d, 0d)).Build();
        var left = Path(new(1d, 1d), new(1d, 3d), new(3d, 2d), new(1d, 1d));
        var right = Path(new(6d, 1d), new(6d, 3d), new(3d, 2d), new(6d, 1d));
        var interiorPoint = Path(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(2d, 2d),
            new(4d, 2d), new(1d, 5d), new(1d, 1d));
        var interiorPointGraph = GraphPath<Coord2, int>.FromPath(interiorPoint, 0);
        interiorPointGraph.SelfCollide(0.01d);
        var convexCollinear = GraphPath<Coord2, int>.FromPath(
            Path(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(1d, 5d), new(1d, 1d)), 0);
        var concaveCollinear = GraphPath<Coord2, int>.FromPath(
            Path(new(1d, 1d), new(5d, 1d), new(5d, 5d), new(6d, 7d), new(3d, 7d),
                new(1d, 5d), new(1d, 1d)), 0);

        var cases = new (string Id, GraphPath<Coord2, int> Graph, Coord2 Start, Coord2 End)[]
        {
            ("square_crossings", GraphPath<Coord2, int>.FromPath(square, 0), new(-2d, 5d), new(-1d, 5d)),
            ("square_vertex_diagonal", GraphPath<Coord2, int>.FromPath(square, 0), new(-1d, -1d), new(0d, 0d)),
            ("cubic_two_crossings", GraphPath<Coord2, int>.FromPath(arch, 0), new(-1d, 3d), new(1d, 3d)),
            ("cubic_tangent", GraphPath<Coord2, int>.FromPath(arch, 0), new(-1d, 6d), new(1d, 6d)),
            ("figure_eight_branch", GraphPath<Coord2, int>.FromPath(left, 0)
                .Collide(GraphPath<Coord2, int>.FromPath(right, 0), 0.01d), new(8d, 2d), new(7d, 2d)),
            ("interior_point_branch", interiorPointGraph, new(0d, 3d), new(1d, 3d)),
            ("convex_collinear_boundary", convexCollinear, new(5d, 0d), new(5d, 5d)),
            ("concave_collinear_run", concaveCollinear, new(5d, 0d), new(5d, 5d))
        };

        foreach (var testCase in cases)
        {
            var rows = expectedByCase[testCase.Id];
            var expectedCount = int.Parse(rows[0][2], CultureInfo.InvariantCulture);
            var expectedHits = rows.Where(fields => fields[0] == "hit").ToArray();
            var edgeOrdinals = testCase.Graph.AllEdgeRefs()
                .Select((edge, index) => (edge, index))
                .ToDictionary(item => item.edge, item => item.index);
            var actual = testCase.Graph.RayCollisions(testCase.Start, testCase.End);

            Assert.Equal(expectedCount, actual.Count);
            Assert.Equal(expectedCount, expectedHits.Length);
            for (var index = 0; index < expectedCount; index++)
            {
                var expected = expectedHits[index];
                var hit = actual[index];
                Assert.Equal(index, int.Parse(expected[2], CultureInfo.InvariantCulture));
                Assert.Equal(expected[3] == "1", hit.Collision.IsIntersection);
                Assert.Equal(int.Parse(expected[4], CultureInfo.InvariantCulture), edgeOrdinals[hit.Collision.Edge]);
                AssertNear(double.Parse(expected[5], CultureInfo.InvariantCulture), hit.CurveT);
                AssertNear(double.Parse(expected[6], CultureInfo.InvariantCulture), hit.LineT);
                AssertNear(double.Parse(expected[7], CultureInfo.InvariantCulture), hit.Position.X);
                AssertNear(double.Parse(expected[8], CultureInfo.InvariantCulture), hit.Position.Y);
            }
        }
    }

    private static BezierPath<Coord2> Path(Coord2 start, params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(start);
        foreach (var point in points) builder = builder.LineTo(point);
        return builder.Build();
    }

    private static void AssertNear(double expected, double actual)
        => Assert.InRange(Math.Abs(actual - expected), 0d, 1e-8d);
}
