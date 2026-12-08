using System.Collections;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Supplemental.V0_8_0.Rasterize;

/// <summary>Squared distance from a sample to the nearest parabola source.</summary>
public record struct DistanceSquared(double Value)
{
    public bool Equals(DistanceSquared other) => Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();
    public static bool operator <(DistanceSquared left, DistanceSquared right) => left.Value < right.Value;
    public static bool operator <=(DistanceSquared left, DistanceSquared right) => left.Value <= right.Value;
    public static bool operator >(DistanceSquared left, DistanceSquared right) => left.Value > right.Value;
    public static bool operator >=(DistanceSquared left, DistanceSquared right) => left.Value >= right.Value;

    public int? PartialCompareTo(DistanceSquared other)
    {
        if (Value < other.Value) return -1;
        if (Value > other.Value) return 1;
        if (Value == other.Value) return 0;
        return null;
    }
}

/// <summary>A parabola of the form (x - X)² + Y.</summary>
public struct ParabolaIntercept
{
    public double InterceptXPosition { get; set; }
    public Parabola Parabola { get; set; }

    public ParabolaIntercept(double interceptXPosition, Parabola parabola)
        => (InterceptXPosition, Parabola) = (interceptXPosition, parabola);
}

public struct Parabola
{
    public double X { get; set; }
    public double Y { get; set; }

    public Parabola(double x, double y) => (X, Y) = (x, y);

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
public sealed class MarchingParabolasIterator : IEnumerable<DistanceSquared>, IEnumerator<DistanceSquared>
{
    private readonly IReadOnlyList<ParabolaIntercept> envelope;
    private readonly IEnumerator<double> samplePositions;
    private int currentEnvelopeIndex;
    private DistanceSquared current;
    private bool hasCurrent;

    public MarchingParabolasIterator(IEnumerable<Parabola> orderedParabolas, IEnumerable<double> orderedSamplePositions)
    {
        ArgumentNullException.ThrowIfNull(orderedParabolas);
        ArgumentNullException.ThrowIfNull(orderedSamplePositions);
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
        samplePositions = orderedSamplePositions.GetEnumerator();
    }

    public DistanceSquared Current => hasCurrent
        ? current
        : throw new InvalidOperationException("The iterator is not positioned on a sample.");

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (!samplePositions.MoveNext())
        {
            hasCurrent = false;
            return false;
        }

        var x = samplePositions.Current;
        while (currentEnvelopeIndex + 1 < envelope.Count && envelope[currentEnvelopeIndex + 1].InterceptXPosition < x)
            currentEnvelopeIndex++;
        current = envelope[currentEnvelopeIndex].Parabola.DistanceSquaredAt(x);
        hasCurrent = true;
        return true;
    }

    public void Reset() => throw new NotSupportedException("A consumed parabola iterator cannot be reset.");

    public void Dispose() => samplePositions.Dispose();

    public IEnumerator<DistanceSquared> GetEnumerator() => this;

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
