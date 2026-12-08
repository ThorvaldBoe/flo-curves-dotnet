using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>Point queries over a sampled 0.3.1 contour.</summary>
public static class ContourQueries
{
    public static bool PointIsInside(ISampledContour contour, ContourPosition position)
        => PointIsInside(contour, checked((nuint)position.X), checked((nuint)position.Y));

    /// <summary>Tests an unsigned sample coordinate, matching the Rust usize coordinate domain.</summary>
    public static bool PointIsInside(ISampledContour contour, nuint xPosition, nuint yPosition)
    {
        ArgumentNullException.ThrowIfNull(contour);
        if (xPosition >= checked((nuint)contour.Size.Width)) return false;
        var x = (double)xPosition;
        foreach (var span in contour.InterceptsOnLine((double)yPosition))
        {
            if (span.Start <= x && span.End > x) return true;
            if (span.Start > x) return false;
        }
        return false;
    }
}
