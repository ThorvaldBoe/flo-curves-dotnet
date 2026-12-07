using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>The winding direction of a Bézier path.</summary>
public enum PathDirection
{
    Clockwise,
    Anticlockwise
}

/// <summary>Converts Bézier paths to their winding direction.</summary>
public static class PathDirectionExtensions
{
    /// <summary>Returns whether the path winds clockwise or anticlockwise.</summary>
    public static PathDirection ToPathDirection<TPoint>(this IBezierPath<TPoint> path)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        return PathAlgorithms.IsClockwise(path) ? PathDirection.Clockwise : PathDirection.Anticlockwise;
    }
}
