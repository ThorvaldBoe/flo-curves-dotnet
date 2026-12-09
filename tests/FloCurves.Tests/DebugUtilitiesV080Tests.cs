using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Debug;

namespace FloCurves.Tests;

public class DebugUtilitiesV080Tests
{
    [Fact]
    public void PathDiagnosticIncludesRustBuilderShapeAndCoordinates()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 2d))
            .LineTo(new(3d, 4d)).Build();

        var output = BezierDebugUtilities.BezierPathToRustDefinition(path);

        Assert.StartsWith("BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1, 2))", output);
        Assert.Contains(".curve_to((Coord2(", output);
        Assert.Contains("Coord2(3, 4))", output);
        Assert.EndsWith(".build()", output);
    }

    [Fact]
    public void GraphDiagnosticIncludesCategorizedEdgesAndRayAnnotations()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(0d, 2d)).LineTo(new(2d, 2d)).LineTo(new(2d, 0d)).LineTo(new(0d, 0d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromPath(path, new PathLabel(7));
        graph.SetEdgeKind(graph.AllEdgeRefs()[0], GraphPathEdgeKind.Exterior);

        var output = BezierDebugUtilities.GraphPathSvgString(graph, [(new Coord2(-1d, 1d), new Coord2(3d, 1d))]);

        Assert.Contains("stroke=\"yellow\"", output);
        Assert.Contains("stroke=\"blue\"", output);
        Assert.Contains("<!-- Ray (Coord2(-1, 1), Coord2(3, 1)) -->", output);
        Assert.Contains("collisions", output);
    }

    [Fact]
    public void PathDiagnosticUsesRustDisplayFloatFormatting()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1e-7, 1e20)).Build();
        var output = BezierDebugUtilities.BezierPathToRustDefinition(path);
        Assert.StartsWith("BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0000001, 100000000000000000000))", output);

        var special = BezierPathBuilder<Coord2>.Start(new(-0d, double.NegativeInfinity)).Build();
        var specialOutput = BezierDebugUtilities.BezierPathToRustDefinition(special);
        Assert.StartsWith("BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-0, -inf))", specialOutput);
        var otherSpecials = BezierPathBuilder<Coord2>.Start(new(double.PositiveInfinity, double.NaN)).Build();
        var otherOutput = BezierDebugUtilities.BezierPathToRustDefinition(otherSpecials);
        Assert.StartsWith("BezierPathBuilder::<SimpleBezierPath>::start(Coord2(inf, NaN))", otherOutput);
    }
}
