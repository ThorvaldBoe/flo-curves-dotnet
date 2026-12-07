using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class PathArithmeticFixturesV080Tests
{
    private static Coord2 C(double x, double y) => new(x, y);

    private static BezierPath<Coord2> Path(Coord2 start,
        params (Coord2 Control1, Coord2 Control2, Coord2 End)[] segments)
    {
        var builder = BezierPathBuilder<Coord2>.Start(start);
        foreach (var (control1, control2, end) in segments)
            builder = builder.CurveTo((control1, control2), end);
        return builder.Build();
    }

    [Fact]
    public void SubtractMultiplePartialOverlapsKeepsThePinnedExteriorEdge()
    {
        // Translated from flo_curves 0.8.0 tests/bezier/path/arithmetic_sub.rs.
        // The fixture exercises overlapping vertical edges that travel in opposite directions.
        BezierPath<Coord2>[] baseShape =
        [
            Path(C(88, 208),
                (C(192, 208), C(88, 208), C(192, 208)),
                (C(277.35, 208), C(362.67, 208), C(448, 208)),
                (C(448, 201.76), C(448, 195.53), C(448, 189.3)),
                (C(429.39, 182.69), C(416, 164.9), C(416, 144)),
                (C(416, 66.66), C(416, 45.33), C(416, 24)),
                (C(416, 10.69), C(426.7, 0), C(440, 0)),
                (C(605.33, 0), C(610.66, 0), C(616, 0)),
                (C(629.29, 0), C(640, 10.69), C(640, 24)),
                (C(640, 117.33), C(640, 130.66), C(640, 144)),
                (C(640, 164.89), C(626.59, 182.69), C(608, 189.3)),
                (C(608, 278.21), C(608, 367.1), C(608, 456)),
                (C(608, 486.89), C(582.9, 512), C(552, 512)),
                (C(189.32, 512), C(138.66, 512), C(88, 512))),
            Path(C(448, 224),
                (C(362.64, 224), C(277.32, 224), C(192, 224)),
                (C(192, 314.68), C(192, 405.34), C(192, 496)),
                (C(208, 496), C(224, 496), C(240, 496)),
                (C(240, 461.32), C(240, 426.66), C(240, 392)),
                (C(240, 347.79), C(275.79, 312), C(320, 312)),
                (C(364.2, 312), C(400, 347.79), C(400, 392)),
                (C(400, 426.67), C(400, 461.33), C(400, 496)),
                (C(416, 496), C(432, 496), C(448, 496)),
                (C(448, 405.31), C(448, 314.65), C(448, 224))),
            Path(C(272, 496),
                (C(373.33, 496), C(378.66, 496), C(384, 496)),
                (C(384, 450.66), C(384, 421.33), C(384, 392)),
                (C(384, 356.7), C(355.29, 328), C(320, 328)),
                (C(284.7, 328), C(256, 356.7), C(256, 392)),
                (C(256, 485.33), C(256, 490.66), C(256, 496))),
            Path(C(528, 16),
                (C(450.66, 16), C(445.33, 16), C(440, 16)),
                (C(435.6, 16), C(432, 19.6), C(432, 24)),
                (C(432, 117.33), C(432, 130.66), C(432, 144)),
                (C(432, 161.69), C(446.29, 176), C(464, 176)),
                (C(506.67, 176), C(549.33, 176), C(592, 176)),
                (C(609.7, 176), C(624, 161.69), C(624, 144)),
                (C(624, 66.66), C(624, 45.33), C(624, 24)),
                (C(624, 19.6), C(620.4, 16), C(616, 16)))
        ];
        BezierPath<Coord2>[] cutoutShape =
        [
            Path(C(384, 352),
                (C(384, 394.68), C(384, 437.34), C(384, 480)),
                (C(384, 491.7), C(387.1, 502.6), C(392.6, 512)),
                (C(475.08, 512), C(557.54, 512), C(640, 512)),
                (C(640, 440.18), C(640, 368.39), C(640, 296.6)),
                (C(640, 288.39), C(640, 280.19), C(640, 272)),
                (C(640, 210.1), C(589.9, 160), C(528, 160)),
                (C(466.09, 160), C(416, 210.1), C(416, 272)),
                (C(416, 280.2), C(416, 288.4), C(416, 296.6)),
                (C(396.89, 307.6), C(384, 328.29), C(384, 352)))
        ];

        var merged = GraphPath<Coord2, PathLabel>.FromMergedPaths(
            baseShape.Select(path => ((FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>)path, new PathLabel(0))));
        var cutout = GraphPath<Coord2, PathLabel>.FromMergedPaths(
            cutoutShape.Select(path => ((FloCurves.V0_8_0.Bezier.Path.IBezierPath<Coord2>)path, new PathLabel(1))));
        var result = merged.Collide(cutout, 0.1d);
        result.SetExteriorBySubtracting();
        result.HealExteriorGaps();

        Assert.Contains(result.AllEdges(), edge => edge.StartPoint == C(256, 392)
            && edge.EndPoint == C(256, 496)
            && edge.Kind == GraphPathEdgeKind.Exterior);
    }

    [Fact]
    public void SubtractCutCornersMatchesPinnedPathAndBoundaryOrder()
    {
        var rectangle = BezierPathBuilder<Coord2>.Start(C(1, 1))
            .LineTo(C(5, 1)).LineTo(C(5, 5)).LineTo(C(1, 5)).LineTo(C(1, 1)).Build();
        var cutter = BezierPathBuilder<Coord2>.Start(C(4, 4))
            .LineTo(C(6, 4)).LineTo(C(6, 6)).LineTo(C(4, 6)).LineTo(C(4, 4)).Build();

        var result = PathBooleanOperations.PathSubtract<Coord2>([rectangle], [cutter], 0.01d);

        Assert.Single(result);
        var actual = result[0].Segments.Select(segment => segment.EndPoint).ToArray();
        Coord2[] expected = [C(5, 1), C(5, 4), C(4, 4), C(4, 5), C(1, 5), C(1, 1)];
        Assert.Equal(expected.Length, actual.Length);
        var matches = Enumerable.Range(0, actual.Length).Any(offset =>
            Enumerable.Range(0, actual.Length).All(index => actual[(offset + index) % actual.Length].DistanceTo(expected[index]) <= 0.01d)
            || Enumerable.Range(0, actual.Length).All(index => actual[(offset - index + actual.Length) % actual.Length].DistanceTo(expected[index]) <= 0.01d));
        Assert.True(matches, $"Expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
    }
    [Fact]
    public void AddSeriesOfFourOverlappingCirclesProducesOnePath()
    {
        var inputs = Enumerable.Range(0, 4)
            .Select(index => (PathCombine<Coord2>)new PathCombinePaths<Coord2>(
            [new FloCurves.V0_8_0.Arc.Circle<Coord2>(C(5d + index * 2d, 4d), 4d).ToPath()]))
            .ToArray();

        var result = PathCombination.CombinePaths(new PathCombineAdd<Coord2>(inputs), 0.01d);

        Assert.Single(result);
    }

    [Fact]
    public void AddTwoNonOverlappingCirclesKeepsTwoComponents()
    {
        var first = new FloCurves.V0_8_0.Arc.Circle<Coord2>(C(5d, 5d), 4d).ToPath();
        var second = new FloCurves.V0_8_0.Arc.Circle<Coord2>(C(20d, 5d), 4d).ToPath();

        var result = PathBooleanOperations.PathAdd<Coord2>([first], [second], 0.1d);

        Assert.Equal(2, result.Count);
    }
    [Fact]
    public void AddCircleInsideCircleKeepsTheFourOuterArcs()
    {
        var outer = new FloCurves.V0_8_0.Arc.Circle<Coord2>(C(5d, 5d), 4d).ToPath();
        var inner = new FloCurves.V0_8_0.Arc.Circle<Coord2>(C(5d, 5d), 3.9d).ToPath();

        var result = PathBooleanOperations.PathAdd<Coord2>([outer], [inner], 0.01d);

        var path = Assert.Single(result);
        var outerArcEndpoints = path.Segments.Select(segment => segment.EndPoint)
            .Where(point => Math.Abs(point.DistanceTo(C(5d, 5d)) - 4d) < 0.01d)
            .ToArray();
        Assert.Equal(4, outerArcEndpoints.Length);
    }}
