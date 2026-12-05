namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Creates positioned sampled signed-distance fields for variable-radius brush daubs.</summary>
public interface IDaubBrush<TDaub> where TDaub : ISampledSignedDistanceField<IColumnSampledContour>
{
    (TDaub Daub, ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius);
}
