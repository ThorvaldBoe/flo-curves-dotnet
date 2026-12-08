using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Enumerates each sampled contour's rounded scanline intercepts from top to bottom.</summary>
public sealed class ContourInterceptsIterator : IEnumerable<IReadOnlyList<Interval1D>>
{
    private readonly ISampledContour contour;

    public ContourInterceptsIterator(ISampledContour contour)
        => this.contour = contour ?? throw new ArgumentNullException(nameof(contour));

    public IEnumerator<IReadOnlyList<Interval1D>> GetEnumerator()
    {
        var height = ContourIndexConversions.ToInt32(contour.Size.Height, nameof(contour));
        for (var y = 0; y < height; y++)
            yield return contour.RoundedInterceptsOnLine(y);
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
