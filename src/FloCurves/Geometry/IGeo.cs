namespace FloCurves.Geometry;

/// <summary>A geometry type associated with a coordinate type.</summary>
public interface IGeo<TPoint> where TPoint : struct, ICoordinate<TPoint>
{
}
