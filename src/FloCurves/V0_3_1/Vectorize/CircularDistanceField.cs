using V080CircularBrush = FloCurves.V0_8_0.Vectorize.CircularBrush;
using V080CircularField = FloCurves.V0_8_0.Vectorize.CircularDistanceField;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>A circular signed-distance field sampled on a square grid.</summary>
public sealed class CircularDistanceField : IColumnSampledContour, ISampledSignedDistanceField<CircularDistanceField>
{
    private readonly V080CircularField implementation;

    internal CircularDistanceField(V080CircularField implementation) => this.implementation = implementation;

    public ContourSize Size => VectorizeAdapters.FromV080(implementation.Size);
    public ContourSize FieldSize => Size;
    public CircularDistanceField AsContour => this;
    public double Radius => implementation.Radius;
    public double CenterX => implementation.CenterX;
    public double CenterY => implementation.CenterY;

    public static CircularDistanceField WithRadius(double radius)
        => new(V080CircularField.WithRadius(radius));

    public CircularDistanceField WithCenterOffset(double x, double y)
        => new(implementation.WithCenterOffset(x, y));

    public static (CircularDistanceField Field, ContourPosition Position)? CenteredAtPosition(double x, double y, double radius)
    {
        var result = V080CircularField.CenteredAtPosition(x, y, radius);
        return result is { } value
            ? (new CircularDistanceField(value.Field), new ContourPosition(value.Position.X, value.Position.Y))
            : null;
    }

    public double DistanceAtPoint(ContourPosition position)
        => implementation.DistanceAtPoint(new FloCurves.V0_8_0.Vectorize.ContourPosition(position.X, position.Y));

    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnLine(double y)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnLine(y));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> InterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.InterceptsOnColumn(x));
    public IReadOnlyList<FloCurves.Supplemental.V0_3_1.Geometry.Interval1D> RoundedInterceptsOnColumn(double x)
        => VectorizeAdapters.FromV080(implementation.RoundedInterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => implementation.EdgeCellIterator().Select(item =>
            (new ContourPosition(item.Position.X, item.Position.Y), new ContourCell(item.Cell.Value)));
}

/// <summary>A brush whose daubs are circular signed-distance fields.</summary>
public sealed class CircularBrush : IDaubBrush<CircularDistanceField>
{
    private readonly V080CircularBrush implementation = new();

    public (CircularDistanceField Daub, ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius)
    {
        var result = implementation.CreateDaub(centerX, centerY, radius);
        return result is { } value
            ? (new CircularDistanceField(value.Daub), new ContourPosition(value.Position.X, value.Position.Y))
            : null;
    }
}

/// <summary>Creates signed-distance daubs along a sampled path.</summary>
public interface IDaubBrush<TDistanceField>
    where TDistanceField : ISampledSignedDistanceField
{
    (TDistanceField Daub, ContourPosition Position)? CreateDaub(double centerX, double centerY, double radius);
}
