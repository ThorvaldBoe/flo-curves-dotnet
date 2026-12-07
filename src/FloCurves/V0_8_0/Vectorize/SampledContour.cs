using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>The dimensions of a sampled contour, in pixels.</summary>
public record struct ContourSize(int Width, int Height);

/// <summary>An integer sample coordinate, with y increasing down the contour.</summary>
public record struct ContourPosition(int X, int Y);

/// <summary>A 2×2 sample cell, with bits ordered TL=1, TR=2, BL=4, BR=8.</summary>
public readonly record struct ContourCell
{
    internal byte Value { get; }

    internal ContourCell(byte value) => Value = value;

    public static ContourCell FromCorners(bool topLeft, bool topRight, bool bottomLeft, bool bottomRight)
        => new((byte)((topLeft ? 1 : 0) | (topRight ? 2 : 0) | (bottomLeft ? 4 : 0) | (bottomRight ? 8 : 0)));

    public bool IsOnEdge => Value != 0 && Value != 15;
    public bool IsEmpty => Value == 0;
    public bool IsFull => Value == 15;
    public ContourCell Merge(ContourCell other) => new((byte)(Value | other.Value));
    public ContourCell ShiftLeft() => new((byte)((Value >> 1) & ~2));
}

/// <summary>A shape represented by ordered horizontal spans at each y sample.</summary>
public interface ISampledContour
{
    ContourSize Size { get; }
    IReadOnlyList<Interval1D> InterceptsOnLine(double y);
    IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y);
    IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator();
}
