using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Tests;

public class SweepOperationsV080Tests
{
    private sealed record Box(int Id, Bounds<Coord2> Bounds);
    private sealed record ProvidedBox(int Id, Bounds<Coord2> Bounds) : IHasBoundingBox<Coord2>
    {
        public TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, Coord2>
            => TBounds.FromMinMax(Bounds.Min, Bounds.Max);
    }

    private readonly record struct CustomBounds<TPoint>(TPoint Min, TPoint Max)
        : IBoundingBox<CustomBounds<TPoint>, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        public static CustomBounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);
    }
    [Fact]
    public void ProviderSweepsUseEachItemsOwnBounds()
    {
        var source = new[]
        {
            new ProvidedBox(0, BoxBounds(0, 0, 3, 3)),
            new ProvidedBox(1, BoxBounds(2, 2, 5, 5))
        };
        var target = new[] { new ProvidedBox(2, BoxBounds(4, 4, 7, 7)) };

        IHasBoundingBox<Coord2> provider = source[0];
        var customBounds = provider.GetBoundingBox<CustomBounds<Coord2>>();
        Assert.Equal(source[0].Bounds.Min, customBounds.Min);
        Assert.Equal(source[0].Bounds.Max, customBounds.Max);
        var selfPairs = SweepOperations.SweepSelf<ProvidedBox, Coord2>(source)
            .Select(pair => (pair.First.Id, pair.Second.Id));
        var againstPairs = SweepOperations.SweepAgainst<ProvidedBox, Coord2>(source, target)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (0, 1) }, selfPairs);
        Assert.Equal(new[] { (1, 2) }, againstPairs);
    }
    [Fact]
    public void SelfSweepFindsSingleDoubleTripleAndQuadrupleOverlapSets()
    {
        var single = Ordered((100, 200, 200, 300), (150, 250, 250, 350));
        Assert.Single(SweepOperations.SweepSelf(single, item => item.Bounds));

        var doubleOverlap = Ordered((100, 200, 200, 300), (150, 250, 250, 350),
            (220, 330, 350, 450));
        Assert.Equal(2, SweepOperations.SweepSelf(doubleOverlap, item => item.Bounds).Count());

        var triple = Ordered((100, 200, 200, 300), (150, 250, 250, 350), (190, 290, 290, 390));
        Assert.Equal(3, SweepOperations.SweepSelf(triple, item => item.Bounds).Count());

        var quad = Ordered((100, 200, 200, 300), (150, 250, 250, 350),
            (190, 290, 290, 390), (0, 0, 1000, 1000));
        Assert.Equal(6, SweepOperations.SweepSelf(quad, item => item.Bounds).Count());
    }

    [Fact]
    public void EqualMaximumXBoundsUsePinnedBinarySearchTieOrdering()
    {
        var items = Ordered((0, 0, 10, 10), (0, 0, 10, 10), (0, 0, 10, 10));

        var selfPairs = SweepOperations.SweepSelf(items, item => item.Bounds)
            .Select(pair => (pair.First.Id, pair.Second.Id));
        var target = new Box(3, BoxBounds(0, 0, 10, 10));
        var againstPairs = SweepOperations.SweepAgainst(items, [target], item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (0, 1), (0, 2), (1, 2) }, selfPairs);
        Assert.Equal(new[] { (0, 3), (2, 3), (1, 3) }, againstPairs);

        var partialBounds = Ordered((0, 0, 10, 10), (0, 0, 8, 10), (0, 0, 10, 10), (5, 0, 10, 10));
        var partialSelfPairs = SweepOperations.SweepSelf(partialBounds, item => item.Bounds)
            .Select(pair => (pair.First.Id, pair.Second.Id));
        var partialAgainstPairs = SweepOperations.SweepAgainst(partialBounds[..3], [partialBounds[3]], item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (0, 1), (1, 2), (0, 2), (1, 3), (0, 3), (2, 3) }, partialSelfPairs);
        Assert.Equal(new[] { (1, 3), (0, 3), (2, 3) }, partialAgainstPairs);

        var dense = Ordered((0, 0, 10, 10), (0, 20, 8, 30), (0, 0, 10, 30),
            (3, 0, 10, 10), (5, 20, 8, 30));
        var denseSelfPairs = SweepOperations.SweepSelf(dense, item => item.Bounds)
            .Select(pair => (pair.First.Id, pair.Second.Id));
        var denseAgainstPairs = SweepOperations.SweepAgainst(dense[..3], dense[3..], item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (1, 2), (0, 2), (0, 3), (2, 3), (1, 4), (2, 4) }, denseSelfPairs);
        Assert.Equal(new[] { (0, 3), (2, 3), (1, 4), (2, 4) }, denseAgainstPairs);
    }

    [Fact]
    public void FourEqualMaximumXBoundsMatchPinnedRustMatchIndexInsertionOrder()
    {
        var items = Ordered((0, 0, 10, 10), (0, 0, 10, 10), (0, 0, 10, 10), (0, 0, 10, 10));
        var target = new Box(4, BoxBounds(0, 0, 10, 10));

        var againstPairs = SweepOperations.SweepAgainst(items, [target], item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (0, 4), (3, 4), (2, 4), (1, 4) }, againstPairs);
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
    public void AgainstSweepDoesNotAdvanceSourceWhenTargetsAreEmpty()
    {
        var sourceWasAdvanced = false;
        IEnumerable<Box> Source()
        {
            sourceWasAdvanced = true;
            yield return new Box(0, BoxBounds(0, 0, 1, 1));
        }

        var pairs = SweepOperations.SweepAgainst(Source(), Array.Empty<Box>(), item => item.Bounds).ToArray();

        Assert.Empty(pairs);
        Assert.False(sourceWasAdvanced);
    }

    [Fact]
    public void AgainstSweepFindsOneSourceOverlappingTwoTargets()
    {
        var source = Ordered((150, 250, 250, 350));
        var targets = Ordered((100, 200, 200, 300), (220, 330, 350, 450));

        var pairs = SweepOperations.SweepAgainst(source, targets, item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id));

        Assert.Equal(new[] { (0, 0), (0, 1) }, pairs);
    }

    [Fact]
    public void AgainstSweepFindsFourPairsAroundFullSpanAndBoundaryOverlap()
    {
        var source = Ordered((100, 200, 200, 300), (150, 250, 250, 350));
        var targets = Ordered((0, 0, 1000, 1000), (190, 290, 290, 390));

        var pairs = SweepOperations.SweepAgainst(source, targets, item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id))
            .ToHashSet();

        Assert.Equal(new[] { (0, 0), (0, 1), (1, 0), (1, 1) }.ToHashSet(), pairs);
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

    [Fact]
    public void SeededThousandBoundsSweepMatchesPinnedRustCollisionPairs()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "sweep-self-1000-v0.8.0.csv"));
        var expectedCount = int.Parse(fixture.Single(line => line.StartsWith("expected_count,", StringComparison.Ordinal)).Split(',')[1],
            System.Globalization.CultureInfo.InvariantCulture);
        var boxes = fixture.Where(line => line.StartsWith("box,", StringComparison.Ordinal))
            .Select(line =>
            {
                var fields = line.Split(',');
                var id = int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture);
                var values = fields.Skip(2).Select(value =>
                    double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                return new Box(id, BoxBounds(values[0], values[1], values[2], values[3]));
            }).ToArray();
        var expected = fixture.Where(line => line.StartsWith("pair,", StringComparison.Ordinal))
            .Select(line =>
            {
                var fields = line.Split(',');
                return (int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
            }).ToHashSet();

        Assert.Equal(1000, boxes.Length);
        Assert.Equal(expectedCount, expected.Count);
        Assert.Equal(71159, expectedCount);
        var actual = SweepOperations.SweepSelf(boxes, item => item.Bounds)
            .Select(pair => pair.First.Id < pair.Second.Id
                ? (pair.First.Id, pair.Second.Id)
                : (pair.Second.Id, pair.First.Id))
            .ToHashSet();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SeededCrossSetSweepMatchesPinnedRustCollisionPairs()
    {
        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "sweep-against-512-0.8.0.csv"));
        var sourceCount = int.Parse(fixture.Single(line => line.StartsWith("source_count,", StringComparison.Ordinal)).Split(',')[1],
            System.Globalization.CultureInfo.InvariantCulture);
        var targetCount = int.Parse(fixture.Single(line => line.StartsWith("target_count,", StringComparison.Ordinal)).Split(',')[1],
            System.Globalization.CultureInfo.InvariantCulture);
        var expectedCount = int.Parse(fixture.Single(line => line.StartsWith("expected_count,", StringComparison.Ordinal)).Split(',')[1],
            System.Globalization.CultureInfo.InvariantCulture);
        var sources = ReadBoxes("source");
        var targets = ReadBoxes("target");
        var expected = fixture.Where(line => line.StartsWith("pair,", StringComparison.Ordinal))
            .Select(line =>
            {
                var fields = line.Split(',');
                return (int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
            }).ToArray();
        var actual = SweepOperations.SweepAgainst(sources, targets, item => item.Bounds)
            .Select(pair => (pair.Source.Id, pair.Target.Id)).ToArray();

        Assert.Equal(512, sourceCount);
        Assert.Equal(512, targetCount);
        Assert.Equal(sourceCount, sources.Length);
        Assert.Equal(targetCount, targets.Length);
        Assert.Equal(37_113, expectedCount);
        Assert.Equal(expectedCount, expected.Length);
        Assert.Equal(expected, actual);

        Box[] ReadBoxes(string kind)
            => fixture.Where(line => line.StartsWith($"box,{kind},", StringComparison.Ordinal))
                .Select(line =>
                {
                    var fields = line.Split(',');
                    return new Box(int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                        BoxBounds(
                            double.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                            double.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture),
                            double.Parse(fields[5], System.Globalization.CultureInfo.InvariantCulture),
                            double.Parse(fields[6], System.Globalization.CultureInfo.InvariantCulture)));
                }).ToArray();
    }

    private static Box[] Ordered(params (double MinX, double MinY, double MaxX, double MaxY)[] bounds)
        => bounds.Select((item, id) => new Box(id,
                BoxBounds(item.MinX, item.MinY, item.MaxX, item.MaxY)))
            .OrderBy(item => item.Bounds.Min.X).ToArray();

    private static Bounds<Coord2> BoxBounds(double minX, double minY, double maxX, double maxY)
        => Bounds<Coord2>.FromMinMax(new(minX, minY), new(maxX, maxY));
}
