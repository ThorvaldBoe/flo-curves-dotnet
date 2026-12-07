using FloCurves.Geometry;
using FloCurves.V0_8_0.Geometry;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

using FloCurves.Supplemental.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class RectRegionV080Tests
{
    [Fact]
    public void EmptyAndSingleRectangleProduceExpectedBoundsAndIntercepts()
    {
        var empty = RectRegion.FromBounds(Array.Empty<Bounds<Coord2>>());
        Assert.Empty(empty.InterceptsOnLine(0d));
        Assert.Empty(empty.InterceptsOnLine(5d));
        Assert.Empty(empty.Slices);

        var region = RectRegion.FromBounds([Box(10d, 20d, 50d, 80d)]);
        Assert.Equal(new Coord2(10d, 20d), region.Bounds<Coord2>().Min);
        Assert.Equal(new Coord2(50d, 80d), region.Bounds<Coord2>().Max);
        Assert.Equal(new[] { new Interval1D(10d, 50d) }, region.InterceptsOnLine(50d));
        Assert.Empty(region.InterceptsOnLine(10d));
        Assert.Empty(region.InterceptsOnLine(80d));
        Assert.Equal(new ContourSize(50, 80), region.Size);
    }

    [Fact]
    public void SameRowRectanglesMergeOverlapsAndPreserveGaps()
    {
        var disjoint = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(20d, 0d, 30d, 10d), Box(40d, 0d, 50d, 10d)]);
        Assert.Equal(new[] { new Interval1D(0d, 10d), new Interval1D(20d, 30d), new Interval1D(40d, 50d) }, disjoint.InterceptsOnLine(5d));

        var overlapping = RectRegion.FromBounds([Box(0d, 0d, 15d, 10d), Box(10d, 0d, 30d, 10d), Box(25d, 0d, 35d, 10d)]);
        Assert.Equal(new[] { new Interval1D(0d, 35d) }, overlapping.InterceptsOnLine(5d));
    }

    [Fact]
    public void DifferentVerticalExtentsProduceCorrectSlicesAndHalfOpenRows()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 10d, 20d), Box(20d, 0d, 30d, 10d)]);
        Assert.Equal(new[] { new Interval1D(0d, 10d), new Interval1D(20d, 30d) }, region.InterceptsOnLine(5d));
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, region.InterceptsOnLine(15d));
        Assert.Empty(region.InterceptsOnLine(20d));
        Assert.Equal(2, region.Slices.Count);
        Assert.Equal(new Interval1D(0d, 10d), region.Slices[0].YRange);
        Assert.Equal(new Interval1D(10d, 20d), region.Slices[1].YRange);
    }

    [Fact]
    public void VerticalGapsStayEmptyAndAdjacentRectanglesKeepSlices()
    {
        var separated = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(0d, 20d, 10d, 30d)]);
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, separated.InterceptsOnLine(5d));
        Assert.Empty(separated.InterceptsOnLine(15d));
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, separated.InterceptsOnLine(25d));

        var touching = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(0d, 10d, 10d, 20d)]);
        Assert.Equal(2, touching.Slices.Count);
        Assert.Equal(new Interval1D(0d, 10d), touching.Slices[0].YRange);
        Assert.Equal(new Interval1D(10d, 20d), touching.Slices[1].YRange);
    }

    [Fact]
    public void MergeWithCombinesAdjacentIdenticalSlices()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d)]);
        region.MergeWith(RectRegion.FromBounds([Box(0d, 10d, 10d, 20d)]));

        Assert.Single(region.Slices);
        Assert.Equal(new Interval1D(0d, 20d), region.Slices[0].YRange);
    }

    [Fact]
    public void FractionalBoundsRoundContourSizeUp()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 10.5d, 20.3d)]);
        Assert.Equal(new ContourSize(11, 21), region.Size);
        Assert.Equal(new[] { new Interval1D(0d, 10.5d) }, region.InterceptsOnLine(5d));
    }

    [Fact]
    public void MergeHandlesEmptyInputsAndSeparatedVerticalRanges()
    {
        var empty = RectRegion.FromBounds(Array.Empty<Bounds<Coord2>>());
        empty.MergeWith(RectRegion.FromBounds(Array.Empty<Bounds<Coord2>>()));
        Assert.Empty(empty.Slices);
        var first = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d)]);
        var second = RectRegion.FromBounds([Box(0d, 20d, 10d, 30d), Box(0d, 40d, 10d, 50d)]);

        empty.MergeWith(first);
        first.MergeWith(empty);
        first.MergeWith(second);

        Assert.Equal(3, first.Slices.Count);
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, first.InterceptsOnLine(5d));
        Assert.Empty(first.InterceptsOnLine(15d));
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, first.InterceptsOnLine(25d));
        Assert.Equal(new[] { new Interval1D(0d, 10d) }, first.InterceptsOnLine(45d));
        Assert.Equal(new Coord2(0d, 0d), first.Bounds<Coord2>().Min);
        Assert.Equal(new Coord2(10d, 50d), first.Bounds<Coord2>().Max);

        var orderedLast = RectRegion.FromBounds([Box(0d, 20d, 10d, 30d)]);
        orderedLast.MergeWith(RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(0d, 40d, 10d, 50d)]));
        Assert.Equal(new[] { new Interval1D(0d, 10d), new Interval1D(20d, 30d), new Interval1D(40d, 50d) },
            orderedLast.Slices.Select(slice => slice.YRange));
    }

    [Fact]
    public void MergeUnionsOverlappingRectanglesAcrossDifferentYBreaks()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 10d, 20d)]);
        region.MergeWith(RectRegion.FromBounds([Box(5d, 10d, 15d, 30d)]));

        Assert.Equal(new[] { new Interval1D(0d, 10d) }, region.InterceptsOnLine(5d));
        Assert.Equal(new[] { new Interval1D(0d, 15d) }, region.InterceptsOnLine(15d));
        Assert.Equal(new[] { new Interval1D(5d, 15d) }, region.InterceptsOnLine(25d));
        Assert.Equal(3, region.Slices.Count);
    }

    [Fact]
    public void MergeSameYRegionsCombinesTouchingAndOverlappingRangesButKeepsGaps()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(20d, 0d, 30d, 10d)]);
        region.MergeWith(RectRegion.FromBounds([Box(10d, 0d, 15d, 10d), Box(25d, 0d, 35d, 10d)]));

        Assert.Equal(new[] { new Interval1D(0d, 15d), new Interval1D(20d, 35d) }, region.InterceptsOnLine(5d));

        var overlapping = RectRegion.FromBounds([Box(0d, 0d, 15d, 10d)]);
        overlapping.MergeWith(RectRegion.FromBounds([Box(10d, 0d, 25d, 10d)]));
        Assert.Equal(new[] { new Interval1D(0d, 25d) }, overlapping.InterceptsOnLine(5d));
    }

    [Fact]
    public void MergeSortsInterleavedSpansAndHandlesContainmentAndBridgingRanges()
    {
        var interleaved = RectRegion.FromBounds([Box(1d, 0d, 2d, 10d), Box(5d, 0d, 6d, 10d)]);
        interleaved.MergeWith(RectRegion.FromBounds([Box(3d, 0d, 4d, 10d), Box(7d, 0d, 8d, 10d)]));
        Assert.Equal(new[]
        {
            new Interval1D(1d, 2d), new Interval1D(3d, 4d), new Interval1D(5d, 6d), new Interval1D(7d, 8d)
        }, interleaved.InterceptsOnLine(5d));

        var contained = RectRegion.FromBounds([Box(1d, 0d, 10d, 10d)]);
        contained.MergeWith(RectRegion.FromBounds([Box(3d, 0d, 7d, 10d)]));
        Assert.Equal(new[] { new Interval1D(1d, 10d) }, contained.InterceptsOnLine(5d));

        var bridge = RectRegion.FromBounds([Box(1d, 0d, 4d, 10d), Box(6d, 0d, 8d, 10d)]);
        bridge.MergeWith(RectRegion.FromBounds([Box(3d, 0d, 7d, 10d)]));
        Assert.Equal(new[] { new Interval1D(1d, 8d) }, bridge.InterceptsOnLine(5d));
    }

    [Fact]
    public void MergeIsCommutativeForOverlappingVerticalBands()
    {
        var first = new[] { Box(0d, 0d, 10d, 20d) };
        var second = new[] { Box(5d, 10d, 25d, 30d) };
        var ab = RectRegion.FromBounds(first);
        ab.MergeWith(RectRegion.FromBounds(second));
        var ba = RectRegion.FromBounds(second);
        ba.MergeWith(RectRegion.FromBounds(first));

        foreach (var y in new[] { 5d, 15d, 25d })
            Assert.Equal(ab.InterceptsOnLine(y), ba.InterceptsOnLine(y));
        Assert.Equal(ab.Slices.Select(slice => slice.YRange), ba.Slices.Select(slice => slice.YRange));
    }

    [Fact]
    public void ManyShortOverlapsSplitAndRejoinTheTallRegion()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 15d, 100d)]);
        region.MergeWith(RectRegion.FromBounds([
            Box(10d, 10d, 25d, 15d), Box(10d, 20d, 25d, 25d), Box(10d, 30d, 25d, 35d)
        ]));

        Assert.Equal(new[]
        {
            new Interval1D(0d, 10d), new Interval1D(10d, 15d), new Interval1D(15d, 20d),
            new Interval1D(20d, 25d), new Interval1D(25d, 30d), new Interval1D(30d, 35d), new Interval1D(35d, 100d)
        }, region.Slices.Select(slice => slice.YRange));
        Assert.Equal(new[]
        {
            new[] { new Interval1D(0d, 15d) }, new[] { new Interval1D(0d, 25d) }, new[] { new Interval1D(0d, 15d) },
            new[] { new Interval1D(0d, 25d) }, new[] { new Interval1D(0d, 15d) }, new[] { new Interval1D(0d, 25d) }, new[] { new Interval1D(0d, 15d) }
        }, region.Slices.Select(slice => slice.XRanges.ToArray()));
    }

    [Fact]
    public void OverlapEndingBeyondTheOriginalBoundsRetainsTheTailBand()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 15d, 100d)]);
        region.MergeWith(RectRegion.FromBounds([
            Box(10d, 10d, 25d, 15d), Box(10d, 20d, 25d, 25d), Box(10d, 30d, 25d, 105d)
        ]));

        Assert.Equal(new Interval1D(30d, 100d), region.Slices[^2].YRange);
        Assert.Equal(new[] { new Interval1D(10d, 25d) }, region.Slices[^1].XRanges);
        Assert.Equal(new Interval1D(100d, 105d), region.Slices[^1].YRange);
        Assert.Equal(new Coord2(25d, 105d), region.Bounds<Coord2>().Max);
    }

    [Fact]
    public void OverlapEndingAtTheOriginalBoundsDoesNotCreateAnExtraSlice()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 15d, 100d)]);
        region.MergeWith(RectRegion.FromBounds([
            Box(10d, 10d, 25d, 15d), Box(10d, 20d, 25d, 25d), Box(10d, 30d, 25d, 100d)
        ]));

        Assert.Equal(6, region.Slices.Count);
        Assert.Equal(new Interval1D(30d, 100d), region.Slices[^1].YRange);
        Assert.Equal(new[] { new Interval1D(0d, 25d) }, region.Slices[^1].XRanges);
    }

    [Fact]
    public void IncomingOverlapsBeginningAtTheOriginalBoundsPreserveAllBands()
    {
        var region = RectRegion.FromBounds([Box(0d, 0d, 15d, 100d)]);
        region.MergeWith(RectRegion.FromBounds([
            Box(10d, 0d, 25d, 15d), Box(10d, 20d, 25d, 25d), Box(10d, 30d, 25d, 35d)
        ]));

        Assert.Equal(new[]
        {
            new Interval1D(0d, 15d), new Interval1D(15d, 20d), new Interval1D(20d, 25d),
            new Interval1D(25d, 30d), new Interval1D(30d, 35d), new Interval1D(35d, 100d)
        }, region.Slices.Select(slice => slice.YRange));
        Assert.Equal(new[] { new Interval1D(0d, 25d) }, region.Slices[0].XRanges);
        Assert.Equal(new[] { new Interval1D(0d, 15d) }, region.Slices[^1].XRanges);
    }

    [Fact]
    public void BoundingBoxesRoundTripTheDisjointSliceGeometry()
    {
        var empty = RectRegion.FromBounds(Array.Empty<Bounds<Coord2>>());
        Assert.Empty(empty.ToBoundingBoxes<Coord2>());

        var single = RectRegion.FromBounds([Box(10d, 20d, 50d, 80d)]).ToBoundingBoxes<Coord2>().Single();
        Assert.Equal(Box(10d, 20d, 50d, 80d), single);

        var sameY = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(20d, 0d, 30d, 10d)]).ToBoundingBoxes<Coord2>().ToArray();
        Assert.Equal(new[] { Box(0d, 0d, 10d, 10d), Box(20d, 0d, 30d, 10d) }, sameY);

        var merged = RectRegion.FromBounds([Box(0d, 0d, 15d, 10d), Box(10d, 0d, 30d, 10d)]).ToBoundingBoxes<Coord2>().ToArray();
        Assert.Equal(new[] { Box(0d, 0d, 30d, 10d) }, merged);

        var stacked = RectRegion.FromBounds([Box(0d, 0d, 10d, 10d), Box(0d, 20d, 10d, 30d)]).ToBoundingBoxes<Coord2>().ToArray();
        Assert.Equal(new[] { Box(0d, 0d, 10d, 10d), Box(0d, 20d, 10d, 30d) }, stacked);

        var region = RectRegion.FromBounds([Box(0d, 0d, 10d, 20d), Box(20d, 0d, 30d, 10d)]);
        var boxes = region.ToBoundingBoxes<Coord2>().ToArray();

        Assert.Equal(3, boxes.Length);
        Assert.Contains(Box(0d, 0d, 10d, 10d), boxes);
        Assert.Contains(Box(20d, 0d, 30d, 10d), boxes);
        Assert.Contains(Box(0d, 10d, 10d, 20d), boxes);
    }

    [Fact]
    public void AxisAlignedTransformsRebuildTheRegionFromTransformedBounds()
    {
        var region = RectRegion.FromBounds([Box(10d, 20d, 50d, 80d)]);
        var translated = region.TransformAxisAligned<Coord2>(point => new Coord2(point.X + 5d, point.Y - 7d));
        Assert.Equal(new Coord2(15d, 13d), translated.Bounds<Coord2>().Min);
        Assert.Equal(new Coord2(55d, 73d), translated.Bounds<Coord2>().Max);
        Assert.Equal(new[] { new Interval1D(15d, 55d) }, translated.InterceptsOnLine(53d));
        Assert.Empty(translated.InterceptsOnLine(10d));

        var rotated = region.TransformAxisAligned<Coord2>(point => new Coord2(-point.Y, point.X));
        Assert.Equal(new Coord2(-80d, 10d), rotated.Bounds<Coord2>().Min);
        Assert.Equal(new Coord2(-20d, 50d), rotated.Bounds<Coord2>().Max);
        Assert.Equal(new[] { new Interval1D(-80d, -20d) }, rotated.InterceptsOnLine(30d));
    }

    private static Bounds<Coord2> Box(double x1, double y1, double x2, double y2)
        => new(new Coord2(x1, y1), new Coord2(x2, y2));
}
