using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>The dimensions of a sampled contour, in pixels.</summary>
public record struct ContourSize(nuint Width, nuint Height)
{
    /// <summary>Creates a contour size from .NET array dimensions, rejecting negative values.</summary>
    public ContourSize(int width, int height) : this(ToUnsigned(width, nameof(width)), ToUnsigned(height, nameof(height))) { }

    private static nuint ToUnsigned(int value, string parameterName)
        => value < 0 ? throw new ArgumentOutOfRangeException(parameterName) : (nuint)value;
}

/// <summary>An integer sample coordinate, with y increasing down the contour.</summary>
public record struct ContourPosition(nuint X, nuint Y)
{
    /// <summary>Creates a contour position from .NET integer coordinates, rejecting negative values.</summary>
    public ContourPosition(int x, int y) : this(ToUnsigned(x, nameof(x)), ToUnsigned(y, nameof(y))) { }

    private static nuint ToUnsigned(int value, string parameterName)
        => value < 0 ? throw new ArgumentOutOfRangeException(parameterName) : (nuint)value;
}

/// <summary>Checked conversions between Rust-sized raster coordinates and .NET's signed array indices.</summary>
internal static class ContourIndexConversions
{
    public static int ToInt32(nuint value, string? parameterName = null)
        => value > int.MaxValue
            ? throw new ArgumentOutOfRangeException(parameterName, value, "The raster coordinate exceeds the supported .NET index range.")
            : checked((int)value);

    public static int FlatArrayIndex(ContourPosition position, ContourSize size)
    {
        var width = ToInt32(size.Width, nameof(size));
        var x = ToInt32(position.X, nameof(position));
        var y = ToInt32(position.Y, nameof(position));
        return checked(x + checked(y * width));
    }

    public static double ToDouble(nuint value) => value;

    public static nuint FloorToUnsigned(double value)
    {
        if (double.IsNaN(value) || value <= 0d) return 0;
        if (value >= (double)nuint.MaxValue) return nuint.MaxValue;
        return checked((nuint)Math.Floor(value));
    }

    public static nuint CeilingToUnsigned(double value)
    {
        if (double.IsNaN(value) || value <= 0d) return 0;
        if (value >= (double)nuint.MaxValue) return nuint.MaxValue;
        return checked((nuint)Math.Ceiling(value));
    }
}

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
    IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
        => SampledContourDefaults.RoundAndMerge(InterceptsOnLine(y));
    IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator()
        => InterceptScanEdgeIterator.Scan(this);
}

internal static class SampledContourDefaults
{
    public static IReadOnlyList<Interval1D> RoundAndMerge(IEnumerable<Interval1D> spans)
    {
        var result = new List<Interval1D>();
        foreach (var span in spans)
        {
            var start = ContourIndexConversions.CeilingToUnsigned(span.Start);
            var end = ContourIndexConversions.CeilingToUnsigned(span.End);
            if (start == end) continue;

            var rounded = new Interval1D(ContourIndexConversions.ToDouble(start), ContourIndexConversions.ToDouble(end));
            if (result.Count > 0 && result[^1].End >= rounded.Start)
                result[^1] = result[^1] with { End = rounded.End };
            else
                result.Add(rounded);
        }

        return result;
    }
}
