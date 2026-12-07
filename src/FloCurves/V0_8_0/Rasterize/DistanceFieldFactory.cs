using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Creates a row-major F64 signed distance field from a function of integer sample coordinates.</summary>
public static class DistanceFieldFactory
{
    public static F64SampledDistanceField CreateDistanceField(Func<double, double, double> signedDistanceAtPoint, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(signedDistanceAtPoint);
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        var sampleCount = checked(size.Width * size.Height);
        var samples = new double[sampleCount];
        for (var index = 0; index < samples.Length; index++)
        {
            var x = index % size.Width;
            var y = index / size.Width;
            samples[index] = signedDistanceAtPoint(x, y);
        }
        return new F64SampledDistanceField(size, samples);
    }
}
