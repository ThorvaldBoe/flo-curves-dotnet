using FloCurves;
using FloCurves.V0_3_1.Bezier;
using FloCurves.V0_3_1.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayApexV031Tests
{
    private static BezierPath<Coord2> Triangle()
        => BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 3d)).LineTo(new(3d, 2d)).LineTo(new(1d, 1d)).Build();

    private static GraphPath<Coord2, int> TriangleGraph()
        => GraphPath<Coord2, int>.FromPath(Triangle(), 0);

    [Theory]
    [InlineData(8d, 7d)]
    [InlineData(0d, 1d)]
    public void RayEnteringTriangleThroughApexKeepsTwoHits(double rayStartX, double rayEndX)
    {
        var hits = TriangleGraph().RayCollisions(new(rayStartX, 2d), new(rayEndX, 2d));
        Assert.Equal(2, hits.Count);
        Assert.Equal(0, hits.Count % 2);
    }

    [Fact]
    public void RaysNearTriangleApexKeepTwoHitsAcrossPinnedOffsets()
    {
        var graph = TriangleGraph();
        double[] yValues = [1.9d, 1.99d, 1.999d, 1.9999d, 1.99999d, 1.99999d,
            2.1d, 2.01d, 2.001d, 2.0001d, 2.00001d, 2.000001d, 2.0000001d];
        foreach (var y in yValues)
        {
            var hits = graph.RayCollisions(new(0d, y), new(1d, y));
            Assert.Equal(2, hits.Count);
            Assert.Equal(0, hits.Count % 2);
        }
    }

    [Fact]
    public void VerticalRayTangentToCurvedTriangleTipProducesNoHits()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 3d))
            .CurveTo((new(3d, 3d), new(3d, 3d)), new(3d, 2d))
            .CurveTo((new(3d, 1d), new(3d, 1d)), new(1d, 1d)).Build();
        var graph = GraphPath<Coord2, int>.FromPath(path, 0);

        Assert.Empty(graph.RayCollisions(new(3d, 0d), new(3d, 1d)));
    }

    [Fact]
    public void PinnedNearCoincidentCurveRayFixtureFindsOneHitOnEachEdge()
    {
        var ray = (new Coord2(614.1064453125d, 904.1033935546875d),
            new Coord2(614.3379516601563d, 903.910888671875d));
        var edge1 = Curve<Coord2>.FromPoints(new(612.35302734375d, 902.1972045898438d),
            (new(611.9544677734375d, 904.4937744140625d), new(612.1427001953125d, 905.798828125d)),
            new(613.4901123046875d, 904.6159057617188d));
        var edge2 = Curve<Coord2>.FromPoints(new(613.4901123046875d, 904.6159057617188d),
            (new(613.6087646484375d, 904.5118408203125d), new(613.736328125d, 904.388427734375d)),
            new(613.873291015625d, 904.2447509765625d));
        var edge3 = Curve<Coord2>.FromPoints(new(613.1998901367188d, 904.267822265625d),
            (new(613.2864379882813d, 904.4163818359375d), new(613.3829956054688d, 904.5339965820313d)),
            new(613.4901123046875d, 904.6159057617188d));

        Assert.Single(BezierAlgorithms.CurveIntersectsRay(edge1, ray));
        Assert.Single(BezierAlgorithms.CurveIntersectsRay(edge2, ray));
        Assert.Single(BezierAlgorithms.CurveIntersectsRay(edge3, ray));
    }

    private static BezierPath<Coord2> LineEndpointFixture(int variation)
    {
        var builder = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d));
        if (variation == 3) builder.LineTo(new(1.999d, 3d));
        else builder.LineTo(new(2d, 3d));

        var nearVertex = variation switch
        {
            1 => new Coord2(2.001d, 2d),
            2 => new Coord2(2.000999d, 2d),
            _ => new Coord2(2d, 2d)
        };
        return builder.LineTo(nearVertex).LineTo(new(1d, 2d)).Build();
    }

    private static int HitCount(BezierPath<Coord2> path)
        => GraphPath<Coord2, int>.FromPath(path, 0).RayCollisions(new(2d, 0d), new(2d, 1d)).Count;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RayAtLineStartAndEndVerticesKeepsTwoHits(int variation)
    {
        var hits = HitCount(LineEndpointFixture(variation));
        Assert.Equal(2, hits);
        Assert.Equal(0, hits % 2);
    }

    [Fact]
    public void RayAtEndpointOfOutwardBowingCurveKeepsTwoHits()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d)).LineTo(new(2d, 3d))
            .CurveTo((new(1d, 3d), new(1d, 2d)), new(2d, 2d))
            .LineTo(new(1d, 2d)).Build();

        Assert.Equal(2, HitCount(path));
    }

    [Fact]
    public void RayAtEndpointOfInwardBowingCurveKeepsTwoHits()
    {
        var path = BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(3d, 1d)).LineTo(new(3d, 3d)).LineTo(new(2d, 3d))
            .CurveTo((new(3d, 3d), new(3d, 2d)), new(2d, 2d))
            .LineTo(new(1d, 2d)).Build();

        Assert.Equal(2, HitCount(path));
    }
}
