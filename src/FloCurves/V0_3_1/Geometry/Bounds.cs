using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Geometry;

/// <summary>A minimum/maximum bounding box with read-only corners, matching the 0.3.1 tuple-field visibility.</summary>
public readonly struct Bounds<TPoint> : IBoundingBox<Bounds<TPoint>, TPoint>, IEquatable<Bounds<TPoint>>
    where TPoint : struct, ICoordinate<TPoint>
{
    private readonly TPoint min;
    private readonly TPoint max;

    private Bounds(TPoint min, TPoint max) => (this.min, this.max) = (min, max);

    public TPoint Min => min;
    public TPoint Max => max;

    public static Bounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);

    public static Bounds<TPoint> Empty => new(TPoint.Origin, TPoint.Origin);

    public static Bounds<TPoint> FromPoints(IEnumerable<TPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        using var iterator = points.GetEnumerator();
        if (!iterator.MoveNext()) return Empty;

        var smallest = iterator.Current;
        var biggest = iterator.Current;
        while (iterator.MoveNext())
        {
            smallest = TPoint.FromSmallestComponents(smallest, iterator.Current);
            biggest = TPoint.FromBiggestComponents(biggest, iterator.Current);
        }

        return FromMinMax(smallest, biggest);
    }

    public bool IsEmpty => Min == Max;

    public Bounds<TPoint> UnionBounds(Bounds<TPoint> target)
    {
        if (IsEmpty) return target;
        if (target.IsEmpty) return this;
        return FromMinMax(TPoint.FromSmallestComponents(Min, target.Min),
            TPoint.FromBiggestComponents(Max, target.Max));
    }

    public bool Overlaps(Bounds<TPoint> target)
    {
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            if (Min.GetComponent(index) > target.Max.GetComponent(index)) return false;
            if (target.Min.GetComponent(index) > Max.GetComponent(index)) return false;
        }

        return true;
    }

    public bool Equals(Bounds<TPoint> other) => Min == other.Min && Max == other.Max;

    public override bool Equals(object? obj) => obj is Bounds<TPoint> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Min, Max);

    public static bool operator ==(Bounds<TPoint> left, Bounds<TPoint> right) => left.Equals(right);
    public static bool operator !=(Bounds<TPoint> left, Bounds<TPoint> right) => !left.Equals(right);
}
