using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>The winding direction of a path, as exposed by 0.3.1 path arithmetic.</summary>
public enum PathDirection { Clockwise, Anticlockwise }

/// <summary>Identifies the input path set used by 0.3.1 path arithmetic.</summary>
public record struct PathLabel(uint Number, PathDirection Direction);

/// <summary>Conversions from Bézier paths to their 0.3.1 winding direction.</summary>
public static class PathDirectionOperations
{
    public static PathDirection FromPath<TPoint>(IBezierPath<TPoint> path)
        where TPoint : struct, ICoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.IsClockwise() ? PathDirection.Clockwise : PathDirection.Anticlockwise;
    }
}
