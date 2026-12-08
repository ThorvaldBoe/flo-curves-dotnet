using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;
using FloCurves.Supplemental.V0_8_0.Rasterize;

namespace FloCurves.Tests;

public class MarchingParabolasV080Tests
{
    [Fact]
    public void InterceptsKeepTwoParabolasWhenNeitherOccludesTheOther()
    {
        var values = new[] { new Parabola(4, 0), new Parabola(6, 0) };
        var samples = new MarchingParabolasIterator(values, new[] { 0d }).ToArray();
        Assert.Single(samples);
        Assert.Equal(16d, samples[0].Value);
    }

    [Fact]
    public void LowerEnvelopeRemovesAnOccludedMiddleParabola()
    {
        var values = new[] { new Parabola(4, 0), new Parabola(5, 6), new Parabola(6, 0) };
        Assert.Equal(new[] { 9d, 4d, 1d, 0d, 1d, 0d, 1d, 4d, 9d, 16d },
            new MarchingParabolasIterator(values, Enumerable.Range(1, 10).Select(x => (double)x)).Select(distance => distance.Value));
    }

    [Fact]
    public void LowerEnvelopeRetainsAParabolaThatOccludesItsNeighbors()
    {
        var values = new[] { new Parabola(4, 6), new Parabola(5, 0), new Parabola(6, 6) };
        Assert.Equal(new[] { 15d, 9d, 4d, 1d, 0d, 1d, 4d, 9d, 15d, 22d },
            new MarchingParabolasIterator(values, Enumerable.Range(1, 10).Select(x => (double)x)).Select(distance => distance.Value));
    }

    [Fact]
    public void DuplicateParabolasPreserveTheSameDistanceSamples()
    {
        var values = new[] { new Parabola(4, 0), new Parabola(4, 0), new Parabola(5, 0), new Parabola(5, 0), new Parabola(6, 0), new Parabola(6, 0) };
        Assert.Equal(new[] { 9d, 4d, 1d, 0d, 0d, 0d, 1d, 4d, 9d, 16d },
            new MarchingParabolasIterator(values, Enumerable.Range(1, 10).Select(x => (double)x)).Select(distance => distance.Value));
    }

    [Fact]
    public void DuplicatePositionsWithDifferentHeightsFollowSourceTieBehavior()
    {
        var values = new[] { new Parabola(4, 0), new Parabola(4, 1), new Parabola(5, 2), new Parabola(5, 0), new Parabola(6, 3), new Parabola(6, 0) };
        Assert.Equal(new[] { 9d, 4d, 1d, 0d, 0d, 0d, 1d, 4d, 9d, 16d },
            new MarchingParabolasIterator(values, Enumerable.Range(1, 10).Select(x => (double)x)).Select(distance => distance.Value));
    }

    [Fact]
    public void ThreeEqualHeightSourcesProduceTheExpectedOneDimensionalField()
    {
        var values = new[] { new Parabola(4, 0), new Parabola(5, 0), new Parabola(6, 0) };
        Assert.Equal(new[] { 9d, 4d, 1d, 0d, 0d, 0d, 1d, 4d, 9d, 16d },
            new MarchingParabolasIterator(values, Enumerable.Range(1, 10).Select(x => (double)x)).Select(distance => distance.Value));
    }

    [Fact]
    public void ParabolaIntersectionAndPointDistanceMatchTheirDefinitions()
    {
        var left = new Parabola(4, 0);
        var right = new Parabola(6, 0);
        Assert.Equal(5d, right.Intercepts(left));
        Assert.Equal(new DistanceSquared(9d), left.DistanceSquaredAt(1d));
    }

    [Fact]
    public void DistanceSquaredPartialComparisonMatchesRustFloatOrdering()
    {
        var negative = new DistanceSquared(-1d);
        var positive = new DistanceSquared(1d);
        var zero = new DistanceSquared(0d);
        var negativeZero = new DistanceSquared(-0d);

        Assert.Equal(-1, negative.PartialCompareTo(zero));
        Assert.Equal(1, positive.PartialCompareTo(zero));
        Assert.Equal(0, zero.PartialCompareTo(negativeZero));
        Assert.Equal(zero, negativeZero);

        var nan1 = new DistanceSquared(double.NaN);
        var nan2 = new DistanceSquared(double.NaN);
        Assert.Null(nan1.PartialCompareTo(nan2));
        Assert.Null(nan1.PartialCompareTo(zero));
        Assert.Null(zero.PartialCompareTo(nan1));
        Assert.False(nan1 == nan2);
        Assert.False(nan1 < zero);
        Assert.False(nan1 <= zero);
        Assert.False(nan1 > zero);
        Assert.False(nan1 >= zero);
    }

    [Fact]
    public void EmptyParabolaInputIsRejected()
        => Assert.Throws<ArgumentException>(() => new MarchingParabolasIterator(Array.Empty<Parabola>(), Array.Empty<double>()));
}
