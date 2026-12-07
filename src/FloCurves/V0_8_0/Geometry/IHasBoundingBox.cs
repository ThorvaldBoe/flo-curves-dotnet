using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>A geometry item that can provide its enclosing axis-aligned bounds.</summary>
public interface IHasBoundingBox<TPoint> : IGeo<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    Bounds<TPoint> GetBoundingBox();

    TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = GetBoundingBox();
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }
}
