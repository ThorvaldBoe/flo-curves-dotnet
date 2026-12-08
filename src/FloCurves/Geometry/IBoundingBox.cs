namespace FloCurves.Geometry;

/// <summary>A type representing an axis-aligned bounding box for a coordinate type.</summary>
public interface IBoundingBox<TSelf, TPoint> : IGeo<TPoint>
    where TSelf : IBoundingBox<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    static abstract TSelf FromMinMax(TPoint min, TPoint max);
    TPoint Min { get; }
    TPoint Max { get; }

    static virtual TSelf Empty => TSelf.FromMinMax(TPoint.Origin, TPoint.Origin);

    static virtual TSelf FromPoints(IEnumerable<TPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        using var iterator = points.GetEnumerator();
        if (!iterator.MoveNext()) return TSelf.Empty;
        var min = iterator.Current;
        var max = iterator.Current;
        while (iterator.MoveNext())
        {
            min = TPoint.FromSmallestComponents(min, iterator.Current);
            max = TPoint.FromBiggestComponents(max, iterator.Current);
        }
        return TSelf.FromMinMax(min, max);
    }

    bool IsEmpty => Min == Max;

    TSelf UnionBounds(TSelf target)
    {
        if (IsEmpty) return target;
        if (target.IsEmpty) return (TSelf)this;
        return TSelf.FromMinMax(
            TPoint.FromSmallestComponents(Min, target.Min),
            TPoint.FromBiggestComponents(Max, target.Max));
    }

    bool Overlaps(TSelf target)
    {
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            if (Min.GetComponent(index) > target.Max.GetComponent(index)) return false;
            if (target.Min.GetComponent(index) > Max.GetComponent(index)) return false;
        }
        return true;
    }
}
