using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Tests;

public class SweepOperationsV080Tests
{
    private sealed record Box(int Id, Bounds<Coord2> Bounds);

    [Fact]
    public void SelfSweepFindsSingleDoubleTripleAndQuadrupleOverlapSets()
    {
        var single = Ordered((100, 200, 200, 300), (150, 250, 250, 350));
        Assert.Single(SweepOperations.SweepSelf(single, item => item.Bounds));

        var triple = Ordered((100, 200, 200, 300), (150, 250, 250, 350), (190, 290, 290, 390));
        Assert.Equal(3, SweepOperations.SweepSelf(triple, item => item.Bounds).Count());

        var quad = Ordered((100, 200, 200, 300), (150, 250, 250, 350),
            (190, 290, 290, 390), (0, 0, 1000, 1000));
        Assert.Equal(6, SweepOperations.SweepSelf(quad, item => item.Bounds).Count());
    }

    [Fact]
    public void AgainstSweepReturnsOnlyCrossSetOverlaps()
    {
        var source = Ordered((100, 200, 200, 300), (220, 330, 350, 450));
        var target = Ordered((150, 250, 250, 350));
        Assert.Equal(2, SweepOperations.SweepAgainst(source, target, item => item.Bounds).Count());

        var farTarget = Ordered((400, 500, 450, 550));
        Assert.Empty(SweepOperations.SweepAgainst(source, farTarget, item => item.Bounds));
    }

    [Fact]
    public void SweepResultsMatchBruteForceForDeterministicRandomBounds()
    {
        var random = new Random(91731);
        var items = Enumerable.Range(0, 500)
            .Select(id =>
            {
                var x = random.NextDouble() * 900d;
                var y = random.NextDouble() * 900d;
                var width = random.NextDouble() * 400d;
                var height = random.NextDouble() * 400d;
                return new Box(id, Bounds<Coord2>.FromMinMax(new(x, y), new(x + width, y + height)));
            })
            .OrderBy(item => item.Bounds.Min.X)
            .ToArray();

        var expected = new HashSet<(int, int)>();
        for (var first = 0; first < items.Length; first++)
        for (var second = 0; second < first; second++)
            if (items[first].Bounds.Overlaps(items[second].Bounds))
                expected.Add((items[second].Id, items[first].Id));

        var actual = SweepOperations.SweepSelf(items, item => item.Bounds)
            .Select(pair => (pair.First.Id, pair.Second.Id)).ToHashSet();
        Assert.Equal(expected, actual);
    }

    private static Box[] Ordered(params (double MinX, double MinY, double MaxX, double MaxY)[] bounds)
        => bounds.Select((item, id) => new Box(id,
                Bounds<Coord2>.FromMinMax(new(item.MinX, item.MinY), new(item.MaxX, item.MaxY))))
            .OrderBy(item => item.Bounds.Min.X).ToArray();
}
