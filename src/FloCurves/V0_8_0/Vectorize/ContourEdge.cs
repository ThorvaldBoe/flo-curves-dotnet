using FloCurves.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

internal enum ContourEdgeSide { Left = 0, Top = 1, Right = 2, Bottom = 3 }

/// <summary>An encoded horizontal or vertical edge in the contour sample grid.</summary>
public readonly record struct ContourEdge
{
    internal int Value { get; }

    internal ContourEdge(int value) => Value = value;

    internal static ContourEdge AtCoordinates(ContourEdgeSide side, ContourSize size, ContourPosition position)
    {
        var width = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        var edgeWidth = checked(width + 1);
        var x = ContourIndexConversions.ToInt32(position.X, nameof(position));
        var y = ContourIndexConversions.ToInt32(position.Y, nameof(position));
        var offset = checked(edgeWidth * y + x);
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
        var edgeWidth = checked(ContourIndexConversions.ToInt32(size.Width, nameof(size)) + 1);
        var coordinateIndex = Value >> 1;
        var x = coordinateIndex % edgeWidth;
        var y = coordinateIndex / edgeWidth;
        return IsHorizontal
            ? (new ContourPosition(x, y), new ContourPosition(x + 1, y))
            : (new ContourPosition(x, y), new ContourPosition(x, y + 1));
    }

    public Coord2 ToCoords(ContourSize size)
        => ToCoords<Coord2>(size);

    /// <summary>Returns the edge midpoint in a caller-selected 2D coordinate type.</summary>
    public TCoord ToCoords<TCoord>(ContourSize size)
        where TCoord : struct, ICoordinate<TCoord>, ICoordinate2D<TCoord>
    {
        var edgeWidth = checked(ContourIndexConversions.ToInt32(size.Width, nameof(size)) + 1);
        var coordinateIndex = Value >> 1;
        var x = coordinateIndex % edgeWidth;
        var y = coordinateIndex / edgeWidth;
        return IsHorizontal
            ? TCoord.FromComponents(stackalloc double[2] { x + 0.5d, y })
            : TCoord.FromComponents(stackalloc double[2] { x, y + 0.5d });
    }
}
