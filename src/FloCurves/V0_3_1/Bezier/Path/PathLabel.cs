using FloCurves.Geometry;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>The winding direction of a path, as exposed by 0.3.1 path arithmetic.</summary>
public enum PathDirection { Clockwise, Anticlockwise }

/// <summary>Identifies the input path set used by 0.3.1 path arithmetic.</summary>
public struct PathLabel
{
    public uint Number { get; set; }
    public PathDirection Direction { get; set; }

    public PathLabel(uint number, PathDirection direction) => (Number, Direction) = (number, direction);
}

/// <summary>Conversions from Bézier paths to their 0.3.1 winding direction.</summary>
public static class PathDirectionOperations
{
    public static PathDirection FromPath<TPoint>(IBezierPath<TPoint> path)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.IsClockwise() ? PathDirection.Clockwise : PathDirection.Anticlockwise;
    }
}
