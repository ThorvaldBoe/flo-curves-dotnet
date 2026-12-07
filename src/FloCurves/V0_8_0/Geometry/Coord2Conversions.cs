using FloCurves;
using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Geometry;

/// <summary>Tuple conversions added for Coord2 in the flo_curves 0.8.0 baseline.</summary>
public static class Coord2Conversions
{
    public static Coord2 FromCoordinate<TCoordinate>(TCoordinate coordinate)
        where TCoordinate : struct, ICoordinate2D<TCoordinate>
        => new(coordinate.X, coordinate.Y);

    public static Coord2 FromTuple((double X, double Y) tuple) => new(tuple.X, tuple.Y);

    public static Coord2 FromTuple((float X, float Y) tuple) => new(tuple.X, tuple.Y);

    public static (double X, double Y) ToDoubleTuple(this Coord2 point) => (point.X, point.Y);

    public static (float X, float Y) ToSinglePrecisionTuple(this Coord2 point) => ((float)point.X, (float)point.Y);
}
