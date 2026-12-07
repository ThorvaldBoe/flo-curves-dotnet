using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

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
    public void EmptyParabolaInputIsRejected()
        => Assert.Throws<ArgumentException>(() => new MarchingParabolasIterator(Array.Empty<Parabola>(), Array.Empty<double>()));
}
