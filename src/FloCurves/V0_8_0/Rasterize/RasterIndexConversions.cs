using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Conversions from Rust raster indices to the target's signed integer coordinates.</summary>
internal static class RasterIndexConversions
{
    /// <summary>Matches Rust's floor-to-usize conversion, saturating to the C# index range.</summary>
    public static int FloorToUnsignedInt(double value)
        => double.IsNaN(value) || value <= 0d ? 0
            : value >= int.MaxValue ? int.MaxValue
            : (int)Math.Floor(value);
}
