using System.Collections;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Squared distance from a sample to the nearest parabola source.</summary>
public readonly record struct DistanceSquared(double Value);

/// <summary>A parabola of the form (x - X)² + Y.</summary>
public readonly record struct Parabola(double X, double Y)
{
    public double Intercepts(Parabola other)
    {
        var denominator = 2d * other.X - 2d * X;
        return denominator != 0d
            ? (other.Y - Y - X * X + other.X * other.X) / denominator
            : X;
    }

    public DistanceSquared DistanceSquaredAt(double x) => new((x - X) * (x - X) + Y);
}

/// <summary>Evaluates the lower envelope of x-ordered parabolas at x-ordered sample positions.</summary>
public sealed class MarchingParabolasIterator : IEnumerable<DistanceSquared>
{
    private readonly IReadOnlyList<(double InterceptX, Parabola Parabola)> envelope;
    private readonly IEnumerable<double> samplePositions;

    public MarchingParabolasIterator(IEnumerable<Parabola> orderedParabolas, IEnumerable<double> orderedSamplePositions)
    {
        ArgumentNullException.ThrowIfNull(orderedParabolas);
        ArgumentNullException.ThrowIfNull(orderedSamplePositions);
        samplePositions = orderedSamplePositions;
        var hull = new List<(double InterceptX, Parabola Parabola)>();
        foreach (var parabola in orderedParabolas)
        {
            if (hull.Count == 0)
            {
                hull.Add((double.NegativeInfinity, parabola));
                continue;
            }

            var intercept = parabola.Intercepts(hull[^1].Parabola);
            while (intercept <= hull[^1].InterceptX)
            {
                hull.RemoveAt(hull.Count - 1);
                if (hull.Count == 0) break;
                intercept = parabola.Intercepts(hull[^1].Parabola);
            }
            hull.Add((intercept, parabola));
        }
        if (hull.Count == 0) throw new ArgumentException("At least one parabola is required.", nameof(orderedParabolas));
        envelope = hull;
    }

    public IEnumerator<DistanceSquared> GetEnumerator()
    {
        var current = 0;
        foreach (var x in samplePositions)
        {
            while (current + 1 < envelope.Count && envelope[current + 1].InterceptX < x)
                current++;
            yield return envelope[current].Parabola.DistanceSquaredAt(x);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
