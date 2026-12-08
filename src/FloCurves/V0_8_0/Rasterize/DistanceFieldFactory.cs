using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Creates a row-major F64 signed distance field from a function of integer sample coordinates.</summary>
public static class DistanceFieldFactory
{
    public static F64SampledDistanceField CreateDistanceField(Func<double, double, double> signedDistanceAtPoint, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(signedDistanceAtPoint);
        var width = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        var height = ContourIndexConversions.ToInt32(size.Height, nameof(size));
        var sampleCount = checked(width * height);
        var samples = new double[sampleCount];
        for (var index = 0; index < samples.Length; index++)
        {
            var x = index % width;
            var y = index / width;
            samples[index] = signedDistanceAtPoint(x, y);
        }
        return new F64SampledDistanceField(size, samples);
    }
}
