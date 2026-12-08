using FloCurves;
using Path031 = FloCurves.V0_3_1.Bezier.Path;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathDebugFormattingTests
{
    [Fact]
    public void FormatsBothPinnedGraphPathAndEdgeDebugShapes()
    {
        var start = new Coord2(0d, 0d);
        var control1 = new Coord2(1d, 2d);
        var control2 = new Coord2(2d, 3d);
        var end = new Coord2(3d, 4d);
        var path031 = Path031.BezierPathBuilder<Coord2>.Start(start)
            .CurveTo((control1, control2), end).Build();
        var path080 = Path080.BezierPathBuilder<Coord2>.Start(start)
            .CurveTo((control1, control2), end).Build();
        var graph031 = Path031.GraphPath<Coord2, int>.FromPath(path031, 7);
        var graph080 = Path080.GraphPath<Coord2, int>.FromPath(path080, 7);
        var expectedEdge = "Uncategorised: 0 -> 1 (Coord2(0.0, 0.0) -> Coord2(3.0, 4.0) (Coord2(1.0, 2.0), Coord2(2.0, 3.0)))";
        var expectedReverseEdge = "Uncategorised: 1 -> 0 (Coord2(3.0, 4.0) -> Coord2(0.0, 0.0) (Coord2(0.99, 1.32), Coord2(1.98, 2.64)))";
        var expectedGraph = "\nPoint 0:\n  " + expectedEdge
            + "\nPoint 1:\n  " + expectedReverseEdge;

        Assert.Equal(expectedEdge,
            Path031.GraphPathDebugFormatting.ToRustDebugString(graph031.EdgesForPoint(0).Single(), FormatPoint));
        Assert.Equal(expectedEdge,
            Path080.GraphPathDebugFormatting.ToRustDebugString(graph080.EdgesForPoint(0).Single(), FormatPoint));
        Assert.Equal(expectedGraph, Path031.GraphPathDebugFormatting.ToRustDebugString(graph031, FormatPoint));
        Assert.Equal(expectedGraph, Path080.GraphPathDebugFormatting.ToRustDebugString(graph080, FormatPoint));
    }

    private static string FormatPoint(Coord2 point)
    {
        return $"Coord2({FormatFloat(point.X)}, {FormatFloat(point.Y)})";
    }

    private static string FormatFloat(double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        var text = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (!text.Contains('.') && !text.Contains('E') && !text.Contains('e')) text += ".0";
        return text.Replace("E", "e", StringComparison.Ordinal);
    }
}
