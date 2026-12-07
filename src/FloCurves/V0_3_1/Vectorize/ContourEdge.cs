using FloCurves.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

public enum ContourEdgeSide { Left = 0, Top = 1, Right = 2, Bottom = 3 }

/// <summary>An encoded horizontal or vertical sample-grid edge.</summary>
public readonly record struct ContourEdge(int Value)
{
    public static ContourEdge AtCoordinates(ContourEdgeSide side, ContourSize size, ContourPosition position)
    {
        var edgeWidth = checked(size.Width + 1);
        var offset = checked(edgeWidth * position.Y + position.X);
        offset = side switch
        {
            ContourEdgeSide.Left or ContourEdgeSide.Top => offset,
            ContourEdgeSide.Right => checked(offset + 1),
            ContourEdgeSide.Bottom => checked(offset + edgeWidth),
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        return new ContourEdge(checked((offset << 1) | ((int)side & 1)));
    }

    public bool IsHorizontal => (Value & 1) == 1;
    public bool IsVertical => !IsHorizontal;

    public (ContourPosition Start, ContourPosition End) ToContourCoords(ContourSize size)
    {
        var edgeWidth = checked(size.Width + 1);
        var coordinateIndex = Value >> 1;
        var x = coordinateIndex % edgeWidth;
        var y = coordinateIndex / edgeWidth;
        return IsHorizontal
            ? (new ContourPosition(x, y), new ContourPosition(x + 1, y))
            : (new ContourPosition(x, y), new ContourPosition(x, y + 1));
    }

    public Coord2 ToCoords(ContourSize size)
    {
        var edgeWidth = checked(size.Width + 1);
        var coordinateIndex = Value >> 1;
        var x = coordinateIndex % edgeWidth;
        var y = coordinateIndex / edgeWidth;
        return IsHorizontal ? new Coord2(x + 0.5d, y) : new Coord2(x, y + 0.5d);
    }
}
