using FloCurves.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

internal enum ContourEdgeSide { Left = 0, Top = 1, Right = 2, Bottom = 3 }

/// <summary>An encoded horizontal or vertical edge in the contour sample grid.</summary>
public readonly record struct ContourEdge
{
    internal nuint Value { get; }

    internal ContourEdge(nuint value) => Value = value;

    internal static ContourEdge AtCoordinates(ContourEdgeSide side, ContourSize size, ContourPosition position)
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
        if (offset > nuint.MaxValue >> 1) throw new OverflowException("The encoded contour edge exceeds the native unsigned range.");
        return new ContourEdge((offset << 1) | (nuint)((int)side & 1));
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
            ? (new ContourPosition(x, y), new ContourPosition(checked(x + 1), y))
            : (new ContourPosition(x, y), new ContourPosition(x, checked(y + 1)));
    }

    public Coord2 ToCoords(ContourSize size)
        => ToCoords<Coord2>(size);

    /// <summary>Returns the edge midpoint in a caller-selected 2D coordinate type.</summary>
    public TCoord ToCoords<TCoord>(ContourSize size)
        where TCoord : struct, ICoordinate<TCoord>, ICoordinate2D<TCoord>
    {
        var edgeWidth = checked(size.Width + 1);
        var coordinateIndex = Value >> 1;
        var x = coordinateIndex % edgeWidth;
        var y = coordinateIndex / edgeWidth;
        return IsHorizontal
            ? TCoord.FromComponents(stackalloc double[2] { (double)x + 0.5d, (double)y })
            : TCoord.FromComponents(stackalloc double[2] { (double)x, (double)y + 0.5d });
    }
}
