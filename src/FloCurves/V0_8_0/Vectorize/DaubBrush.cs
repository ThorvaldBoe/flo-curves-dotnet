using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Creates positioned sampled signed-distance fields for variable-radius brush daubs.</summary>
public interface IDaubBrush<TDaub>
{
    (TDaub Daub, ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius);
}
