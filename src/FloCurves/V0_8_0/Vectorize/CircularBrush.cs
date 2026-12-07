using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A brush whose daubs are circular signed-distance fields.</summary>
public sealed class CircularBrush : IDaubBrush<CircularDistanceField>
{
    public (CircularDistanceField Daub, ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius)
        => CircularDistanceField.CenteredAtPosition(centerX, centerY, radius);
}
