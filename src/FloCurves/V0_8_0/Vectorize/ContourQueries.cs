using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Point queries for scan-converted sampled contours.</summary>
public static class ContourQueries
{
    /// <summary>Tests a sample using its row intercepts; scanline queries are more efficient for many points.</summary>
    public static bool PointIsInside(ISampledContour contour, ContourPosition position)
    {
        ArgumentNullException.ThrowIfNull(contour);
        if (position.X < 0 || position.X >= contour.Size.Width) return false;
        var x = (double)position.X;
        foreach (var span in contour.InterceptsOnLine(position.Y))
        {
            if (span.Start <= x && span.End > x) return true;
            if (span.Start > x) return false;
        }
        return false;
    }
}
