using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A variable-radius brush that scales a sampled distance field to each daub's radius.</summary>
public sealed class ScaledBrush<TDistanceField> : IDaubBrush<ScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<ISampledContour>
{
    private readonly TDistanceField distanceField;
    private readonly double centerX;
    private readonly double centerY;
    private readonly double radiusScale;

    private ScaledBrush(TDistanceField distanceField)
    {
        this.distanceField = distanceField;
        centerX = ContourIndexConversions.ToDouble(distanceField.FieldSize.Width) / 2d;
        centerY = ContourIndexConversions.ToDouble(distanceField.FieldSize.Height) / 2d;
        radiusScale = 1d / ContourIndexConversions.ToDouble(
            distanceField.FieldSize.Width >= distanceField.FieldSize.Height ? distanceField.FieldSize.Width : distanceField.FieldSize.Height);
    }

    public static ScaledBrush<TDistanceField> FromDistanceField(TDistanceField distanceField)
        => new(distanceField);

    public (ScaledDistanceField<TDistanceField> Daub, ContourPosition Position)? CreateDaub(double x, double y, double radius)
    {
        if (!(radius > 0d)) return null;
        var scale = radius * radiusScale;
        x = (x - centerX * scale) - 1d;
        y = (y - centerY * scale) - 1d;
        if (x < 0d || y < 0d) return null;

        var offsetX = x - Math.Floor(x);
        var offsetY = y - Math.Floor(y);
        var field = new ScaledDistanceField<TDistanceField>(distanceField, scale, (offsetX, offsetY));
        return (field, new ContourPosition(ContourIndexConversions.FloorToUnsigned(x), ContourIndexConversions.FloorToUnsigned(y)));
    }
}

/// <summary>A scaled brush adapter for stroke operations that require column-capable daubs.</summary>
public sealed class ColumnScaledBrush<TDistanceField> : IDaubBrush<ColumnScaledDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField<IColumnSampledContour>
{
    private readonly TDistanceField distanceField;
    private readonly double centerX;
    private readonly double centerY;
    private readonly double radiusScale;

    private ColumnScaledBrush(TDistanceField distanceField)
    {
        this.distanceField = distanceField;
        centerX = ContourIndexConversions.ToDouble(distanceField.FieldSize.Width) / 2d;
        centerY = ContourIndexConversions.ToDouble(distanceField.FieldSize.Height) / 2d;
        radiusScale = 1d / ContourIndexConversions.ToDouble(
            distanceField.FieldSize.Width >= distanceField.FieldSize.Height ? distanceField.FieldSize.Width : distanceField.FieldSize.Height);
    }

    public static ColumnScaledBrush<TDistanceField> FromDistanceField(TDistanceField distanceField)
        => new(distanceField);

    public (ColumnScaledDistanceField<TDistanceField> Daub, ContourPosition Position)? CreateDaub(double x, double y, double radius)
    {
        if (!(radius > 0d)) return null;
        var scale = radius * radiusScale;
        x = (x - centerX * scale) - 1d;
        y = (y - centerY * scale) - 1d;
        if (x < 0d || y < 0d) return null;

        var offsetX = x - Math.Floor(x);
        var offsetY = y - Math.Floor(y);
        var field = new ColumnScaledDistanceField<TDistanceField>(distanceField, scale, (offsetX, offsetY));
        return (field, new ContourPosition(ContourIndexConversions.FloorToUnsigned(x), ContourIndexConversions.FloorToUnsigned(y)));
    }
}
