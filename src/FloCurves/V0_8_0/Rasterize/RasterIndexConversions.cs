using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Conversions from floating-point raster coordinates to Rust-compatible unsigned indices.</summary>
internal static class RasterIndexConversions
{
    /// <summary>Floors a coordinate and applies Rust's saturating float-to-usize conversion.</summary>
    public static nuint FloorToUnsignedInt(double value)
        => double.IsNaN(value) || value <= 0d ? 0
            : value >= (double)nuint.MaxValue ? nuint.MaxValue
            : checked((nuint)Math.Floor(value));
}
