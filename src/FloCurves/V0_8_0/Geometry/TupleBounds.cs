using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>Adapts a pair of coordinates to the 0.8.0 bounding-box contract.</summary>
/// <remarks>
/// Rust implements <c>BoundingBox</c> for <c>(Point, Point)</c>. A .NET tuple cannot implement
/// the self-typed static interface, so this wrapper provides the same generic bounds operations.
/// </remarks>
public readonly struct TupleBounds<TPoint> : IBoundingBox<TupleBounds<TPoint>, TPoint>, IEquatable<TupleBounds<TPoint>>
    where TPoint : struct, ICoordinate<TPoint>
{
    private readonly TPoint first;
    private readonly TPoint second;

    private TupleBounds(TPoint first, TPoint second) => (this.first, this.second) = (first, second);

    public TPoint First => first;
    public TPoint Second => second;
    public TPoint Min => TPoint.FromSmallestComponents(first, second);
    public TPoint Max => TPoint.FromBiggestComponents(first, second);

    public static TupleBounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);
    public static TupleBounds<TPoint> FromTuple((TPoint First, TPoint Second) points) => new(points.First, points.Second);
    public static TupleBounds<TPoint> Empty => new(TPoint.Origin, TPoint.Origin);

    public static TupleBounds<TPoint> FromPoints(IEnumerable<TPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        using var iterator = points.GetEnumerator();
        if (!iterator.MoveNext()) return Empty;

        var min = iterator.Current;
        var max = iterator.Current;
        while (iterator.MoveNext())
        {
            min = TPoint.FromSmallestComponents(min, iterator.Current);
            max = TPoint.FromBiggestComponents(max, iterator.Current);
        }

        return FromMinMax(min, max);
    }

    public bool IsEmpty => Min == Max;

    public TupleBounds<TPoint> UnionBounds(TupleBounds<TPoint> target)
    {
        if (IsEmpty) return target;
        if (target.IsEmpty) return this;
        return FromMinMax(TPoint.FromSmallestComponents(Min, target.Min),
            TPoint.FromBiggestComponents(Max, target.Max));
    }

    public bool Overlaps(TupleBounds<TPoint> target)
    {
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            if (Min.GetComponent(index) > target.Max.GetComponent(index)) return false;
            if (target.Min.GetComponent(index) > Max.GetComponent(index)) return false;
        }
        return true;
    }

    public (TPoint First, TPoint Second) ToTuple() => (first, second);

    public static implicit operator TupleBounds<TPoint>((TPoint First, TPoint Second) points) => FromTuple(points);
    public static implicit operator (TPoint First, TPoint Second)(TupleBounds<TPoint> bounds) => bounds.ToTuple();

    public bool Equals(TupleBounds<TPoint> other) => first == other.first && second == other.second;
    public override bool Equals(object? obj) => obj is TupleBounds<TPoint> other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(first, second);
    public static bool operator ==(TupleBounds<TPoint> left, TupleBounds<TPoint> right) => left.Equals(right);
    public static bool operator !=(TupleBounds<TPoint> left, TupleBounds<TPoint> right) => !left.Equals(right);
}
