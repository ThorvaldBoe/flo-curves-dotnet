namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A variable-radius brush that scales a sampled 0.3.1 distance field for each daub.</summary>
public sealed class ScaledBrush<TDistanceField> : IDaubBrush<ScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<ISampledContour>
{
    private readonly FloCurves.V0_8_0.Vectorize.ScaledBrush<V080DistanceFieldAdapter<TDistanceField>> implementation;

    private ScaledBrush(TDistanceField distanceField)
        => implementation = FloCurves.V0_8_0.Vectorize.ScaledBrush<V080DistanceFieldAdapter<TDistanceField>>
            .FromDistanceField(new V080DistanceFieldAdapter<TDistanceField>(distanceField));

    public static ScaledBrush<TDistanceField> FromDistanceField(TDistanceField distanceField)
        => new(distanceField);

    public (ScaledDistanceField<TDistanceField> Daub, ContourPosition Position)? CreateDaub(
        double centerX, double centerY, double radius)
    {
        var result = implementation.CreateDaub(centerX, centerY, radius);
        return result is { } value
            ? (new ScaledDistanceField<TDistanceField>(value.Daub), new ContourPosition(value.Position.X, value.Position.Y))
            : null;
    }
}

/// <summary>A variable-radius brush for distance fields with row and column contour queries.</summary>
public sealed class ColumnScaledBrush<TDistanceField> : IDaubBrush<ColumnScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly FloCurves.V0_8_0.Vectorize.ColumnScaledBrush<V080ColumnDistanceFieldAdapter<TDistanceField>> implementation;

    private ColumnScaledBrush(TDistanceField distanceField)
        => implementation = FloCurves.V0_8_0.Vectorize.ColumnScaledBrush<V080ColumnDistanceFieldAdapter<TDistanceField>>
            .FromDistanceField(new V080ColumnDistanceFieldAdapter<TDistanceField>(distanceField));

    public static ColumnScaledBrush<TDistanceField> FromDistanceField(TDistanceField distanceField)
        => new(distanceField);

    public (ColumnScaledDistanceField<TDistanceField> Daub, ContourPosition Position)? CreateDaub(
        double centerX, double centerY, double radius)
    {
        var result = implementation.CreateDaub(centerX, centerY, radius);
        return result is { } value
            ? (new ColumnScaledDistanceField<TDistanceField>(value.Daub), new ContourPosition(value.Position.X, value.Position.Y))
            : null;
    }
}
