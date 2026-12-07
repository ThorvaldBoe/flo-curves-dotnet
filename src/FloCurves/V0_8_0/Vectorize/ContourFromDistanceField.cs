using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Views any signed distance field as a sampled contour, using negative distances as inside.</summary>
public sealed class ContourFromDistanceField<TDistanceField> : ISampledContour, IEquatable<ContourFromDistanceField<TDistanceField>>
    where TDistanceField : ISampledSignedDistanceField
{
    public ContourFromDistanceField(TDistanceField distanceField)
        => DistanceField = distanceField ?? throw new ArgumentNullException(nameof(distanceField));

    private TDistanceField distanceField = default!;
    public TDistanceField DistanceField
    {
        get => distanceField;
        set => distanceField = value ?? throw new ArgumentNullException(nameof(value));
    }

    public bool Equals(ContourFromDistanceField<TDistanceField>? other)
        => other is not null && EqualityComparer<TDistanceField>.Default.Equals(DistanceField, other.DistanceField);

    public override bool Equals(object? obj)
        => obj is ContourFromDistanceField<TDistanceField> other && Equals(other);

    public override int GetHashCode() => EqualityComparer<TDistanceField>.Default.GetHashCode(DistanceField);

    public static bool operator ==(ContourFromDistanceField<TDistanceField>? left, ContourFromDistanceField<TDistanceField>? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(ContourFromDistanceField<TDistanceField>? left, ContourFromDistanceField<TDistanceField>? right)
        => !(left == right);
    public ContourSize Size => DistanceField.FieldSize;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var row = ToUnsignedIndex(y);
        var width = Size.Width;
        var spans = new List<Interval1D>();
        int? start = null;

        for (var x = 0; x < width; x++)
        {
            var inside = DistanceField.DistanceAtPoint(new ContourPosition(x, row)) < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside)
            {
                spans.Add(new Interval1D(start.Value, x));
                start = null;
            }
        }

        if (start is not null) spans.Add(new Interval1D(start.Value, width));
        return spans;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => InterceptScanEdgeIterator.Scan(this);

    private static int ToUnsignedIndex(double value)
    {
        if (double.IsNaN(value) || value <= 0d) return 0;
        if (value >= int.MaxValue) return int.MaxValue;
        return (int)Math.Floor(value);
    }
}
