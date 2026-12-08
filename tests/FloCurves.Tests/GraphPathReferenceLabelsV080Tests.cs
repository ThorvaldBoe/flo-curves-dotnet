using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathReferenceLabelsV080Tests
{
    [Fact]
    public void GraphPathsAcceptReferenceLabelsAndAllowCallerControlledLabelCloning()
    {
        var path = FloCurves.V0_8_0.Bezier.Path.BezierPathBuilder<Coord2>.Start(new Coord2(0d, 0d))
            .LineTo(new Coord2(10d, 0d)).LineTo(new Coord2(10d, 10d))
            .LineTo(new Coord2(0d, 10d)).LineTo(new Coord2(0d, 0d)).Build();
        var graph = GraphPath<Coord2, string>.FromPath(path, new string("outer".ToCharArray()));

        var clone = graph.Clone(label => new string(label.ToCharArray()));

        Assert.Equal(graph.AllEdges().Select(edge => edge.Label), clone.AllEdges().Select(edge => edge.Label));
        Assert.All(clone.AllEdges(), edge => Assert.NotSame(graph.EdgeLabel((GraphEdgeRef)edge), edge.Label));

        var result = new GraphPathCollisionResult<Coord2, string>(graph, hadCollisions: false)
            .Clone(label => new string(label.ToCharArray()));
        Assert.Equal(graph.AllEdges().Select(edge => edge.Label), result.Graph.AllEdges().Select(edge => edge.Label));
    }
}
