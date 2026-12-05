using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathV031Tests
{
    [Fact]
    public void CreateAndReadSimpleGraphPathMatchesPinnedPointAndEdgeOrder()
    {
        var source = SamplePath();
        var graph = GraphPath<Coord2, int>.FromPath(source, 7);

        Assert.Equal(3, graph.NumPoints);
        var edges = graph.AllEdges().ToArray();
        Assert.Equal(3, edges.Length);
        Assert.Equal(new Coord2(10d, 11d), edges[0].StartPoint);
        Assert.Equal(new Coord2(19d, 20d), edges[0].EndPoint);
        Assert.Equal((new Coord2(15d, 16d), new Coord2(17d, 18d)), edges[0].ControlPoints);
        Assert.Equal(new Coord2(19d, 20d), edges[1].StartPoint);
        Assert.Equal(new Coord2(25d, 26d), edges[1].EndPoint);
        Assert.Equal(new Coord2(25d, 26d), edges[2].StartPoint);
        Assert.Equal(new Coord2(10d, 11d), edges[2].EndPoint);
        Assert.All(edges, edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
        Assert.All(edges, edge => Assert.Equal(7, edge.Label));
    }

    [Fact]
    public void ReverseEdgesForPointMatchesPinnedDirectionAndControlOrder()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 1);

        var reverse0 = Assert.Single(graph.ReverseEdgesForPoint(0));
        Assert.Equal(new Coord2(10d, 11d), reverse0.StartPoint);
        Assert.Equal(new Coord2(25d, 26d), reverse0.EndPoint);
        Assert.Equal((new Coord2(19.9d, 20.9d), new Coord2(14.95d, 15.95d)), reverse0.ControlPoints);

        var reverse1 = Assert.Single(graph.ReverseEdgesForPoint(1));
        Assert.Equal(new Coord2(19d, 20d), reverse1.StartPoint);
        Assert.Equal(new Coord2(10d, 11d), reverse1.EndPoint);
        Assert.Equal((new Coord2(17d, 18d), new Coord2(15d, 16d)), reverse1.ControlPoints);

        var reverse2 = Assert.Single(graph.ReverseEdgesForPoint(2));
        Assert.Equal(new Coord2(25d, 26d), reverse2.StartPoint);
        Assert.Equal(new Coord2(19d, 20d), reverse2.EndPoint);
        Assert.Equal((new Coord2(23d, 24d), new Coord2(21d, 22d)), reverse2.ControlPoints);
    }

    [Fact]
    public void MergeAndFromMergedPathsAppendIndependentPointSlots()
    {
        var first = SamplePath();
        var second = BezierPathBuilder<Coord2>.Start(new Coord2(100d, 100d))
            .LineTo(new Coord2(110d, 100d)).LineTo(new Coord2(110d, 110d)).Build();

        var merged = GraphPath<Coord2, int>.FromMergedPaths([(first, 1), (second, 2)]);

        Assert.Equal(6, merged.NumPoints);
        Assert.Equal(6, merged.AllEdges().Count());
        Assert.Equal(1, merged.AllEdges().First().Label);
        Assert.Equal(2, merged.AllEdges().Last().Label);
        Assert.Equal(new Coord2(100d, 100d), merged.PointPosition(3));
        Assert.Equal(new Coord2(110d, 110d), merged.PointPosition(5));
    }

    [Fact]
    public void ConstructorPreservesInputDirectionUnlikeThePinned080Baseline()
    {
        var anticlockwise = BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();

        var graph031 = GraphPath<Coord2, int>.FromPath(anticlockwise, 1);
        var anticlockwise080 = FloCurves.V0_8_0.Bezier.Path.BezierPathBuilder<Coord2>.Start(new Coord2(1d, 1d))
            .LineTo(new Coord2(5d, 1d)).LineTo(new Coord2(5d, 5d))
            .LineTo(new Coord2(1d, 5d)).LineTo(new Coord2(1d, 1d)).Build();
        var graph080 = FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>.FromPath(anticlockwise080, 1);

        Assert.Equal(new Coord2(5d, 1d), graph031.AllEdges().First().EndPoint);
        Assert.Equal(new Coord2(1d, 5d), graph080.AllEdges().First().EndPoint);
    }

    [Fact]
    public void EdgeLabelsKindsAndResetMatchPinnedMutationSurface()
    {
        var graph = GraphPath<Coord2, int>.FromPath(SamplePath(), 1);
        var first = new GraphEdgeRef(0, 0);

        graph.SetEdgeLabel(first, 42);
        graph.SetEdgeKind(first, GraphPathEdgeKind.Exterior);
        Assert.Equal(42, graph.EdgeLabel(first));
        Assert.Equal(GraphPathEdgeKind.Exterior, graph.EdgeKind(first));

        graph.ResetEdgeKinds();
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Uncategorised, edge.Kind));
    }

    [Fact]
    public void ConnectedKindPropagationAndRoundingMatchPinnedGraphOperations()
    {
        var path = BezierPath<Coord2>.FromPoints(new Coord2(0.13d, 0.14d),
        [
            new(new Coord2(1.12d, 0.14d), new Coord2(2.12d, 0.14d), new Coord2(3.12d, 0.14d)),
            new(new Coord2(4.12d, 0.14d), new Coord2(5.12d, 0.14d), new Coord2(6.12d, 0.14d))
        ]);
        var graph = GraphPath<Coord2, int>.FromPath(path, 1);

        graph.SetEdgeKindConnected(new GraphEdgeRef(1, 0), GraphPathEdgeKind.Exterior);
        Assert.All(graph.AllEdges(), edge => Assert.Equal(GraphPathEdgeKind.Exterior, edge.Kind));

        graph.Round(0.5d);
        Assert.Equal(new Coord2(0d, 0d), graph.PointPosition(0));
        Assert.Equal(new Coord2(3d, 0d), graph.PointPosition(1));
        Assert.Equal(new Coord2(1d, 0d), graph.AllEdges().First().ControlPoints.Control1);
    }

    private static BezierPath<Coord2> SamplePath()
        => BezierPath<Coord2>.FromPoints(new Coord2(10d, 11d),
        [
            new(new Coord2(15d, 16d), new Coord2(17d, 18d), new Coord2(19d, 20d)),
            new(new Coord2(21d, 22d), new Coord2(23d, 24d), new Coord2(25d, 26d))
        ]);
}
