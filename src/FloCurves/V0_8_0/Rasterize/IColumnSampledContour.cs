namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A sampled contour that can provide filled spans along both rows and columns.</summary>
public interface IColumnSampledContour : ISampledContour
{
    IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> InterceptsOnColumn(double x);
    IReadOnlyList<FloCurves.V0_8_0.Geometry.Interval1D> RoundedInterceptsOnColumn(double x);
}
