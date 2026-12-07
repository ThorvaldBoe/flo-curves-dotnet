using FloCurves.Supplemental.V0_3_1.Vectorize;

namespace FloCurves.Supplemental.V0_3_1.Rasterize;

/// <summary>Creates a sampled signed-distance field from a coordinate function.</summary>
public static class DistanceFieldFactory
{
    public static F64SampledDistanceField CreateDistanceField(
        Func<double, double, double> signedDistanceAtPoint, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(signedDistanceAtPoint);
        var field = FloCurves.V0_8_0.Rasterize.DistanceFieldFactory.CreateDistanceField(
            signedDistanceAtPoint, RasterizeAdapters.ToV080(size));
        return new F64SampledDistanceField(size, field.Samples);
    }
}
