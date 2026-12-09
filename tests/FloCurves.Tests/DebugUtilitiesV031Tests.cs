using FloCurves;
using FloCurves.V0_3_1.Bezier.Path;
using FloCurves.V0_3_1.Debug;

namespace FloCurves.Tests;

public class DebugUtilitiesV031Tests
{
    [Theory]
    [InlineData(PathDirection.Clockwise, "1: C-1 (-1)", "2: C0 (1)")]
    [InlineData(PathDirection.Anticlockwise, "1: C1 (1)", "2: C0 (-1)")]
    public void GraphDiagnosticUsesTheLabeledPathDirectionForCrossingSigns(PathDirection direction,
        string firstCollision, string secondCollision)
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(0d, 2d)).LineTo(new(2d, 2d)).LineTo(new(2d, 0d)).LineTo(new(0d, 0d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromPath(path,
            new PathLabel(7, direction));

        var output = BezierDebugUtilities.GraphPathSvgString(graph,
            [(new Coord2(-1d, 1d), new Coord2(3d, 1d))]);

        Assert.True(output.Contains(firstCollision, StringComparison.Ordinal), output);
        Assert.True(output.Contains(secondCollision, StringComparison.Ordinal), output);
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

    [Fact]
    public void GraphSvgDiagnosticEscapesTheEdgeArrowInText()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(0d, 2d)).LineTo(new(2d, 2d)).LineTo(new(2d, 0d)).LineTo(new(0d, 0d)).Build();
        var graph = GraphPath<Coord2, PathLabel>.FromPath(path,
            new PathLabel(7, PathDirection.Clockwise));

        var output = BezierDebugUtilities.GraphPathSvgString(graph, []);

        Assert.Contains("&lt;-", output, StringComparison.Ordinal);
        Assert.DoesNotContain(" <- ", output, StringComparison.Ordinal);
    }
}
