using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Tests;

public class Space1DV080Tests
{
    [Fact]
    public void FromDataWithNoEntriesProducesAnEmptyIndex()
    {
        var space = Space1D<string>.FromData(Array.Empty<(Interval1D Range, string Data)>());

        Assert.Empty(space.Data);
        Assert.Empty(space.AllRegions());
        Assert.Empty(space.DataAtPoint(0d));
        Assert.Empty(space.DataInRegion(new Interval1D(-1d, 1d)));
        Assert.Empty(space.RegionsInRange(new Interval1D(-1d, 1d)));
    }

    [Fact]
    public void OverlappingRangesAreSplitIntoNonOverlappingRegions()
    {
        var space = Space1D<string>.FromData(new[]
        {
            (new Interval1D(0d, 3d), "a"),
            (new Interval1D(1d, 2d), "b"),
            (new Interval1D(2d, 4d), "c")
        });
        var regions = space.AllRegions();
        Assert.Equal(4, regions.Count);
        Assert.Equal(new Interval1D(0d, 1d), regions[0].Range);
        Assert.Equal(new[] { "a" }, regions[0].Data);
        Assert.Equal(new Interval1D(1d, 2d), regions[1].Range);
        Assert.Equal(new[] { "a", "b" }, regions[1].Data);
        Assert.Equal(new Interval1D(2d, 3d), regions[2].Range);
        Assert.Equal(new[] { "a", "c" }, regions[2].Data);
        Assert.Equal(new Interval1D(3d, 4d), regions[3].Range);
        Assert.Equal(new[] { "c" }, regions[3].Data);
    }

    [Fact]
    public void PointAndRegionQueriesUseHalfOpenRangesAndDeduplicateData()
    {
        var space = Space1D<string>.FromData(new[]
        {
            (new Interval1D(0d, 3d), "a"),
            (new Interval1D(1d, 2d), "b"),
            (new Interval1D(2d, 4d), "c")
        });
        Assert.Equal(new[] { "a" }, space.DataAtPoint(0d));
        Assert.Equal(new[] { "a", "b" }, space.DataAtPoint(1d));
        Assert.Equal(new[] { "a", "c" }, space.DataAtPoint(2d));
        Assert.Empty(space.DataAtPoint(4d));
        Assert.Equal(new[] { "a", "b", "c" }, space.DataInRegion(new Interval1D(1.5d, 2.5d)));
        Assert.Equal(new[] { new Interval1D(1d, 2d), new Interval1D(2d, 3d) },
            space.RegionsInRange(new Interval1D(1.5d, 2.5d)).Select(region => region.Range));
    }

    [Fact]
    public void EmptyAndInvertedQueryRangesMatchPinnedRustTraversal()
    {
        var space = Space1D<string>.FromData(new[]
        {
            (new Interval1D(0d, 4d), "a"),
            (new Interval1D(4d, 6d), "b")
        });
        var cases = new[]
        {
            (Name: "empty_inside", Range: new Interval1D(2d, 2d), Data: new[] { "a" },
                Regions: new[] { (Range: new Interval1D(0d, 4d), Data: new[] { "a" }) }),
            (Name: "inverted_inside", Range: new Interval1D(3d, 1d), Data: new[] { "a" },
                Regions: new[] { (Range: new Interval1D(0d, 4d), Data: new[] { "a" }) }),
            (Name: "inverted_after", Range: new Interval1D(5d, 3d), Data: Array.Empty<string>(),
                Regions: Array.Empty<(Interval1D Range, string[] Data)>()),
            (Name: "empty_boundary", Range: new Interval1D(4d, 4d), Data: Array.Empty<string>(),
                Regions: Array.Empty<(Interval1D Range, string[] Data)>()),
        };

        foreach (var testCase in cases)
        {
            Assert.Equal(testCase.Data, space.DataInRegion(testCase.Range));
            var actualRegions = space.RegionsInRange(testCase.Range);
            Assert.Equal(testCase.Regions.Select(region => region.Range), actualRegions.Select(region => region.Range));
            Assert.Equal(testCase.Regions.SelectMany(region => region.Data), actualRegions.SelectMany(region => region.Data));
        }
    }
    [Fact]
    public void EqualAndInvertedRangesKeepTheirPinnedDistinctBehavior()
    {
        var space = Space1D<int>.FromData(new[]
        {
            (new Interval1D(2d, 2d), 10),
            (new Interval1D(4d, 1d), 20)
        });
        Assert.Equal(new[] { 10, 20 }, space.Data);
        var regions = space.AllRegions();
        Assert.Single(regions);
        Assert.Equal(new Interval1D(4d, 1d), regions[0].Range);
        Assert.Equal(new[] { 20 }, regions[0].Data);
        Assert.Equal(new[] { 20 }, space.DataAtPoint(4d));
        Assert.Empty(space.DataAtPoint(2d));
    }

    [Fact]
    public void CloneCopiesRegionHandlesAndUsesTheCallerToCloneEachDatumOnce()
    {
        var first = new MutableDatum("first");
        var second = new MutableDatum("second");
        var space = Space1D<MutableDatum>.FromData(new[]
        {
            (new Interval1D(0d, 2d), first),
            (new Interval1D(1d, 3d), second)
        });

        var cloneCalls = 0;
        var clone = space.Clone(value =>
        {
            cloneCalls++;
            return new MutableDatum(value.Name);
        });

        Assert.NotSame(space, clone);
        Assert.Equal(2, cloneCalls);
        Assert.Equal(new[] { "first", "second" }, clone.Data.Select(value => value.Name));
        Assert.NotSame(space.Data[0], clone.Data[0]);
        Assert.NotSame(space.Data[1], clone.Data[1]);

        var originalRegions = space.AllRegions();
        var clonedRegions = clone.AllRegions();
        Assert.Equal(originalRegions.Select(region => region.Range), clonedRegions.Select(region => region.Range));
        Assert.Equal(originalRegions.SelectMany(region => region.Data).Select(value => value.Name),
            clonedRegions.SelectMany(region => region.Data).Select(value => value.Name));
        Assert.Same(clone.Data[0], clonedRegions[0].Data[0]);
        Assert.Same(clone.Data[0], clonedRegions[1].Data[0]);
        Assert.Same(clone.Data[1], clonedRegions[1].Data[1]);
        Assert.Same(clone.Data[1], clonedRegions[2].Data[0]);

        clone.Data[0].Name = "changed clone";
        Assert.Equal("first", space.Data[0].Name);

        var valueSpace = Space1D<int>.FromData(new[] { (new Interval1D(0d, 1d), 7) });
        var valueClone = valueSpace.Clone(value => value);
        Assert.Equal(new[] { 7 }, valueClone.Data);
        Assert.Equal(valueSpace.AllRegions().Select(region => region.Range),
            valueClone.AllRegions().Select(region => region.Range));
        Assert.Throws<ArgumentNullException>(() => space.Clone(null!));

        var emptyCloneCalls = 0;
        var emptyClone = Space1D<MutableDatum>.Empty().Clone(value =>
        {
            emptyCloneCalls++;
            return new MutableDatum(value.Name);
        });
        Assert.Empty(emptyClone.Data);
        Assert.Empty(emptyClone.AllRegions());
        Assert.Equal(0, emptyCloneCalls);
    }

    [Fact]
    public void RandomizedRangeQueriesAgreeWithNaiveMembership()
    {
        var random = new Random(148902);
        for (var round = 0; round < 2000; round++)
        {
            var input = Enumerable.Range(0, random.Next(10, 100))
                .Select(id =>
                {
                    var start = random.NextDouble() * 100d;
                    var length = random.NextDouble() * 100d;
                    return (new Interval1D(start, start + length), id);
                }).ToArray();
            var space = Space1D<int>.FromData(input);

            var regions = space.AllRegions();
            Assert.True(regions.Count >= input.Length);
            Assert.All(regions, region => Assert.NotEqual(region.Range.Start, region.Range.End));
            for (var index = 1; index < regions.Count; index++)
                Assert.True(regions[index - 1].Range.End <= regions[index].Range.Start);

            foreach (var (range, id) in input)
            {
                var midpoint = (range.Start + range.End) / 2d;
                Assert.Contains(id, space.DataAtPoint(midpoint));
                Assert.Contains(id, space.DataAtPoint(range.End - 0.001d));
                Assert.Contains(id, space.DataInRegion(range));
                Assert.All(space.RegionsInRange(range), region => Assert.Contains(id, region.Data));
            }

            var allData = space.DataInRegion(new Interval1D(0d, 201d));
            Assert.Equal(input.Length, allData.Count);
            Assert.Equal(input.Select(item => item.id).Order(), allData.Order());
        }
    }

    private sealed class MutableDatum(string name)
    {
        public string Name { get; set; } = name;
    }
}
