using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayBranchesV080Tests
{
    private readonly record struct ParameterizedRay(Coord2 Start, Coord2 End)
        : FloCurves.V0_8_0.Line.ILine<ParameterizedRay, Coord2>
    {
        public (Coord2 Start, Coord2 End) Points => (Start, End);
        public static ParameterizedRay FromPoints(Coord2 startPoint, Coord2 endPoint) => new(startPoint, endPoint);
        public double PosForPoint(Coord2 point) => 100d + point.X;
    }

    private static BezierPath<Coord2> Path(Coord2 start, params Coord2[] points)
    {
        var builder = BezierPathBuilder<Coord2>.Start(start);
        foreach (var point in points) builder.LineTo(point);
        return builder.Build();
    }

    private static GraphPath<Coord2, int> FigureEight(bool reverseRight = false, double rightX = 6d)
    {
        var left = Path(new(1d, 1d), new(1d, 3d), new(3d, 2d), new(1d, 1d));
        var right = reverseRight
            ? Path(new(rightX, 3d), new(3d, 2d), new(rightX, 1d), new(rightX, 3d))
            : Path(new(rightX, 1d), new(rightX, 3d), new(3d, 2d), new(rightX, 1d));
        return GraphPath<Coord2, int>.FromPath(left, 0)
            .Collide(GraphPath<Coord2, int>.FromPath(right, 0), 0.01d);
    }

    [Fact]
    public void FigureEightBranchProducesFourHitsForRaysFromInsideInEitherDirection()
    {
        var graph = FigureEight();
        var rightward = graph.RayCollisions(new(8d, 2d), new(7d, 2d));
        var leftward = graph.RayCollisions(new(-2d, 2d), new(-1d, 2d));

        Assert.Equal(4, rightward.Count);
        Assert.Equal(4, leftward.Count);
        Assert.Equal(1, Enumerable.Range(0, checked((int)graph.NumPoints)).Count(index => graph.EdgesForPoint((nuint)index).Count() == 2));
        Assert.Equal(4, Enumerable.Range(0, checked((int)graph.NumPoints)).Count(index => graph.EdgesForPoint((nuint)index).Count() == 1));
    }

    [Fact]
    public void FigureEightBranchKeepsEvenHitCountsAcrossNearbyRayOffsets()
    {
        var graph = FigureEight();
        double[] yValues = [1.9d, 1.99d, 1.999d, 1.9999d, 1.99999d, 1.99999d,
            2.1d, 2.01d, 2.001d, 2.0001d, 2.00001d, 2.000001d, 2.0000001d];

        foreach (var y in yValues)
        {
            var rightward = graph.RayCollisions(new(8d, y), new(7d, y));
            Assert.NotEqual(3, rightward.Count);
            Assert.Equal(0, rightward.Count % 2);
            Assert.Contains(rightward.Count, new[] { 2, 4 });

            var leftward = graph.RayCollisions(new(-2d, y), new(-1d, y));
            Assert.NotEqual(3, leftward.Count);
            Assert.Equal(0, leftward.Count % 2);
            Assert.Equal(4, leftward.Count);
        }
    }

    [Fact]
    public void FigureEightBranchHitCountIsStableWhenTheRightTriangleStartsAtAnotherVertex()
    {
        var graph = FigureEight(reverseRight: true);
        Assert.Equal(4, graph.RayCollisions(new(8d, 2d), new(7d, 2d)).Count);
        Assert.Equal(4, graph.RayCollisions(new(-2d, 2d), new(-1d, 2d)).Count);
    }

    [Fact]
    public void CollinearRayAlongFigureEightDiagonalHasNoHits()
    {
        var graph = FigureEight(rightX: 5d);
        var hits = graph.RayCollisions(new(1d, 1d), new(3d, 2d));

        Assert.Empty(hits);
    }

    [Fact]
    public void RayThroughFigureEightJoinFromOutsideHasEvenHitCount()
    {
        var graph = FigureEight();
        var hits = graph.RayCollisions(new(3d, 0d), new(3d, 1d));

        Assert.Contains(hits.Count, new[] { 0, 2 });
    }

    [Fact]
    public void CollinearRayAcrossIntersectingTriangleEdgeKeepsEvenHitCount()
    {
        var left = Path(new(1d, 1d), new(1d, 3d), new(3d, 2d), new(1d, 1d));
        var right = Path(new(3d, 2d), new(7d, 2d), new(5d, 3d), new(3d, 2d));
        var graph = GraphPath<Coord2, int>.FromPath(left, 0)
            .Collide(GraphPath<Coord2, int>.FromPath(right, 0), 0.01d);
        var hits = graph.RayCollisions(new(8d, 2d), new(7d, 2d));

        Assert.NotEqual(3, hits.Count);
        Assert.Equal(0, hits.Count % 2);
        Assert.Equal(2, hits.Count);
    }

    [Fact]
    public void GenericRayCollisionUsesCustomLineParameterizationForCollinearExits()
    {
        var left = Path(new(1d, 1d), new(1d, 3d), new(3d, 2d), new(1d, 1d));
        var right = Path(new(3d, 2d), new(7d, 2d), new(5d, 3d), new(3d, 2d));
        var graph = GraphPath<Coord2, int>.FromPath(left, 0)
            .Collide(GraphPath<Coord2, int>.FromPath(right, 0), 0.01d);
        var ray = new ParameterizedRay(new(8d, 2d), new(7d, 2d));

        var hits = graph.RayCollisions(ray);

        Assert.Equal(2, hits.Count);
        Assert.Contains(hits, hit => hit.LineT == ray.PosForPoint(hit.Position));
    }
}
