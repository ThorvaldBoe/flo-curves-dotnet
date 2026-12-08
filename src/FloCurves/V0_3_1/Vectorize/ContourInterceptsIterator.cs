using FloCurves.V0_3_1.Geometry;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>Enumerates a sampled contour's rounded intercept spans from top to bottom.</summary>
public sealed class ContourInterceptsIterator : IEnumerable<IReadOnlyList<Interval1D>>
{
    private readonly ISampledContour contour;

    public ContourInterceptsIterator(ISampledContour contour)
        => this.contour = contour ?? throw new ArgumentNullException(nameof(contour));

    public IEnumerator<IReadOnlyList<Interval1D>> GetEnumerator()
    {
        var height = checked((int)contour.Size.Height);
        for (var y = 0; y < height; y++)
            yield return contour.RoundedInterceptsOnLine(y);
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
