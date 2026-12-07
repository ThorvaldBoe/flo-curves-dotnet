using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Tests;

public class Space1DV080Tests
{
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
}
