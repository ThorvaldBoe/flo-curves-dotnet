using System.Globalization;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public sealed class GraphPathRayOracleV080Tests
{
    [Fact]
    public void RayHitTuplesMatchPinnedRust080Oracle()
    {
        var expected = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "graphpath-ray-hits-0.8.0.csv"));
        var actual = new List<string>();

        var arch = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .CurveTo((new(0d, 4d), new(4d, 4d)), new(4d, 0d))
            .LineTo(new(0d, 0d)).Build();
        AddCase(actual, "cubic_crossing", GraphPath<Coord2, int>.FromPath(arch, 0), new(-1d, 2d), new(5d, 2d));

        var square = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 5d)).LineTo(new(5d, 5d)).LineTo(new(5d, 1d)).LineTo(new(1d, 1d)).Build();
        AddCase(actual, "corner", GraphPath<Coord2, int>.FromPath(square, 0), new(0d, 0d), new(1d, 1d));

        var tangent = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 3d))
            .CurveTo((new(3d, 3d), new(3d, 3d)), new(3d, 2d))
            .CurveTo((new(3d, 1d), new(3d, 1d)), new(1d, 1d)).Build();
        AddCase(actual, "curved_tangent", GraphPath<Coord2, int>.FromPath(tangent, 0), new(3d, 0d), new(3d, 1d));

        var selfCrossing = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(5d, 1d)).LineTo(new(5d, 5d)).LineTo(new(2d, 2d))
            .LineTo(new(4d, 2d)).LineTo(new(1d, 5d)).LineTo(new(1d, 1d)).Build();
        var selfCrossingGraph = GraphPath<Coord2, int>.FromPath(selfCrossing, 0);
        selfCrossingGraph.SelfCollide(0.01d);
        AddCase(actual, "self_cross_multi_hit", selfCrossingGraph, new(0d, 3d), new(1d, 3d));

        Assert.Equal(expected, actual);
    }

    private static void AddCase(List<string> rows, string name, GraphPath<Coord2, int> graph, Coord2 rayStart, Coord2 rayEnd)
    {
        var allEdges = graph.AllEdgeRefs();
        var hits = graph.RayCollisions(rayStart, rayEnd);
        if (hits.Count == 0)
        {
            rows.Add($"{name},empty");
            return;
        }

        for (var hitIndex = 0; hitIndex < hits.Count; hitIndex++)
        {
            var (collision, curveT, lineT, position) = hits[hitIndex];
            var edgeOrdinal = -1;
            for (var edgeIndex = 0; edgeIndex < allEdges.Count; edgeIndex++)
                if (allEdges[edgeIndex] == collision.Edge) { edgeOrdinal = edgeIndex; break; }
            var reversed = graph.GetEdge(collision.Edge).IsReversed;
            var kind = collision.IsIntersection ? "intersection" : "single";
            rows.Add($"{name},{hitIndex},{edgeOrdinal},{reversed.ToString().ToLowerInvariant()},{kind}," +
                $"{Encode(curveT)},{Encode(lineT)},{Encode(position.X)},{Encode(position.Y)}");
        }
    }

    private static string Encode(double value) =>
        unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("X16", CultureInfo.InvariantCulture);
}
