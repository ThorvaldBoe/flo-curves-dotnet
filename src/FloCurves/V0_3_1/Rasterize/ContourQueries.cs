using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>Point queries over a sampled 0.3.1 contour.</summary>
public static class ContourQueries
{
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
