using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests;

public class GraphPathRayGlancingV080Tests
{
    private static BezierPath<Coord2> CrossingAndGlancingPath()
        => BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(632.3152465820313d, 838.1866455078125d))
            .CurveTo((new(634.3826904296875d, 844.4097290039063d), new(635.91357421875d, 849.9752807617188d)), new(635.8788452148438d, 849.8710327148438d))
            .CurveTo((new(635.9103393554688d, 849.8935546875d), new(635.9293212890625d, 849.9025268554688d)), new(635.9400634765625d, 849.9002075195313d))
            .CurveTo((new(635.97216796875d, 850.158447265625d), new(635.9955444335938d, 850.357666015625d)), new(636.0320434570313d, 850.4244384765625d))
            .LineTo(new(635.97216796875d, 1d)).LineTo(new(1d, 1d)).Build();

    private static BezierPath<Coord2> GlancingPathOne()
        => BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 677.4369506835938d)).LineTo(new(839.3995361328125d, 677.4369506835938d))
            .CurveTo((new(839.6207275390625d, 674.3713989257813d), new(838.3349609375d, 674.1100463867188d)), new(837.8158569335938d, 674.1475830078125d))
            .CurveTo((new(838.1270141601563d, 674.0364990234375d), new(838.5419311523438d, 673.8883056640625d)), new(838.8530883789063d, 673.7772216796875d))
            .LineTo(new(838.8530883789063d, 1d)).LineTo(new(1d, 1d)).Build();

    private static BezierPath<Coord2> GlancingPathTwo()
        => BezierPathBuilder<Coord2>.Start(new(1d, 1d))
            .LineTo(new(1d, 854.7772216796875d)).LineTo(new(580.010986328125d, 854.7772216796875d))
            .CurveTo((new(580.0106201171875d, 854.7659301757813d), new(580.01025390625d, 854.7548828125d)), new(580.0098266601563d, 854.7442016601563d))
            .CurveTo((new(580.0198974609375d, 854.7529296875d), new(580.0298461914063d, 854.761474609375d)), new(580.0394897460938d, 854.7695922851563d))
            .LineTo(new(580.0394897460938d, 1d)).LineTo(new(1d, 1d)).Build();

    private static IReadOnlyList<(GraphRayCollision Collision, double CurveT, double LineT, Coord2 Position)>
        Hits(BezierPath<Coord2> path, Coord2 rayStart, Coord2 rayEnd, bool reverse)
    {
        if (reverse) path = path.Reversed();
        return GraphPath<Coord2, int>.FromPath(path, 0).RayCollisions(rayStart, rayEnd);
    }

    [Fact]
    public void CrossingThenNearCollinearGlanceHasEvenHitCount()
    {
        var hits = Hits(CrossingAndGlancingPath(),
            new(694.1428833007813d, 884.8551025390625d),
            new(692.2153930664063d, 883.697509765625d), reverse: false);
        Assert.Equal(0, hits.Count % 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FirstGlancingFixtureKeepsEvenHitCountForEitherPathDirection(bool reverse)
    {
        var hits = Hits(GlancingPathOne(),
            new(798.2357788085938d, 783.7974853515625d),
            new(798.6553344726563d, 782.6351928710938d), reverse);
        Assert.Equal(0, hits.Count % 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SecondGlancingFixtureKeepsEvenHitsWithoutDuplicateHitsPerEdge(bool reverse)
    {
        var hits = Hits(GlancingPathTwo(),
            new(576.3092041015625d, 854.6082153320313d),
            new(576.0201416015625d, 854.5975341796875d), reverse);
        Assert.Equal(0, hits.Count % 2);
        Assert.All(hits.GroupBy(hit => hit.Collision.Edge), group => Assert.Single(group));
    }
}
