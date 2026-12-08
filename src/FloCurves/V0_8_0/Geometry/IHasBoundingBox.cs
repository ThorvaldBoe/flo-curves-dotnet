using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>A geometry item that can provide its enclosing axis-aligned bounds.</summary>
public interface IHasBoundingBox<TPoint> : IGeo<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
    /// <summary>Creates a bounding box of the caller-selected type around this item.</summary>
    TBounds GetBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>;

    /// <summary>Convenience form that returns the built-in bounds type.</summary>
    Bounds<TPoint> GetBoundingBox() => GetBoundingBox<Bounds<TPoint>>();
}
