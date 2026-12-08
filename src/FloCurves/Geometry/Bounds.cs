using FloCurves.V0_8_0.Geometry;

namespace FloCurves.Geometry;

/// <summary>A generic axis-aligned bounding box represented by its minimum and maximum coordinates.</summary>
public record struct Bounds<TPoint>(TPoint Min, TPoint Max)
    : IBoundingBox<Bounds<TPoint>, TPoint>, IHasBoundingBox<TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    public bool Equals(Bounds<TPoint> other) => Min == other.Min && Max == other.Max;

    public override int GetHashCode() => HashCode.Combine(Min, Max);

    public static Bounds<TPoint> Empty => new(TPoint.Origin, TPoint.Origin);

    public static Bounds<TPoint> FromMinMax(TPoint min, TPoint max) => new(min, max);

    public static Bounds<TPoint> FromCorners(TPoint first, TPoint second)
        => new(TPoint.FromSmallestComponents(first, second), TPoint.FromBiggestComponents(first, second));

    public static Bounds<TPoint> FromPoints(IEnumerable<TPoint> points)
    {
        using var iterator = points.GetEnumerator();
        if (!iterator.MoveNext()) return Empty;
        var min = iterator.Current;
        var max = iterator.Current;
        while (iterator.MoveNext())
        {
            min = TPoint.FromSmallestComponents(min, iterator.Current);
            max = TPoint.FromBiggestComponents(max, iterator.Current);
        }
        return new(min, max);
    }

    public bool IsEmpty => Min == Max;

    public Bounds<TPoint> GetBoundingBox() => this;

    public TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
        => TBounds.FromMinMax(Min, Max);

    public Bounds<TPoint> UnionBounds(Bounds<TPoint> other)
    {
        if (IsEmpty) return other;
        if (other.IsEmpty) return this;
        return new(TPoint.FromSmallestComponents(Min, other.Min), TPoint.FromBiggestComponents(Max, other.Max));
    }

    public bool Overlaps(Bounds<TPoint> other)
    {
        for (nuint component = 0; component < TPoint.ComponentCount; component++)
        {
            if (Min.GetComponent(component) > other.Max.GetComponent(component)) return false;
            if (other.Min.GetComponent(component) > Max.GetComponent(component)) return false;
        }
        return true;
    }
}
