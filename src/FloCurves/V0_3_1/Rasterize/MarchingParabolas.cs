using System.Collections;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>Squared distance from a sample to the nearest parabola source.</summary>
public record struct DistanceSquared(double Value);

/// <summary>A parabola of the form (x - X)² + Y.</summary>
public record struct ParabolaIntercept(double InterceptXPosition, Parabola Parabola);

public record struct Parabola(double X, double Y)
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
    private readonly IReadOnlyList<ParabolaIntercept> envelope;
    private readonly IEnumerable<double> samplePositions;

    public MarchingParabolasIterator(IEnumerable<Parabola> orderedParabolas, IEnumerable<double> orderedSamplePositions)
    {
        ArgumentNullException.ThrowIfNull(orderedParabolas);
        ArgumentNullException.ThrowIfNull(orderedSamplePositions);
        samplePositions = orderedSamplePositions;
        var hull = new List<ParabolaIntercept>();
        foreach (var parabola in orderedParabolas)
        {
            if (hull.Count == 0)
            {
                hull.Add(new ParabolaIntercept(double.NegativeInfinity, parabola));
                continue;
            }

            var intercept = parabola.Intercepts(hull[^1].Parabola);
            while (intercept <= hull[^1].InterceptXPosition)
            {
                hull.RemoveAt(hull.Count - 1);
                if (hull.Count == 0) break;
                intercept = parabola.Intercepts(hull[^1].Parabola);
            }
            hull.Add(new ParabolaIntercept(intercept, parabola));
        }
        if (hull.Count == 0) throw new ArgumentException("At least one parabola is required.", nameof(orderedParabolas));
        envelope = hull;
    }

    public IEnumerator<DistanceSquared> GetEnumerator()
    {
        var current = 0;
        foreach (var x in samplePositions)
        {
            while (current + 1 < envelope.Count && envelope[current + 1].InterceptXPosition < x)
                current++;
            yield return envelope[current].Parabola.DistanceSquaredAt(x);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
