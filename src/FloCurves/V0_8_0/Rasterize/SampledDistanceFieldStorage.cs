using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A row-major, signed 32-bit floating point distance field.</summary>
public sealed class F32SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F32SampledDistanceField>
{
    private readonly float[] samples;

    public F32SampledDistanceField(ContourSize size, IEnumerable<float> samples)
    {
        DistanceFieldStorage.Validate(size, samples, out this.samples);
        Size = size;
    }

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public F32SampledDistanceField AsContour => this;
    public IReadOnlyList<float> Samples => samples;
    public double DistanceAtPoint(ContourPosition position)
        => position.X >= 0 && position.Y >= 0 && position.X < Size.Width && position.Y < Size.Height
            ? samples[position.X + position.Y * Size.Width]
            : double.MaxValue;
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => DistanceFieldStorage.InterceptsOnLine(Size, y, x => DistanceAtPoint(new ContourPosition(x, ToRow(y))));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
    private static int ToRow(double y) => double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
}

/// <summary>A row-major byte distance field where signed distance is sample value minus 127.</summary>
public sealed class U8SampledDistanceField : ISampledContour, ISampledSignedDistanceField<U8SampledDistanceField>
{
    private readonly byte[] samples;

    public U8SampledDistanceField(ContourSize size, IEnumerable<byte> samples)
    {
        DistanceFieldStorage.Validate(size, samples, out this.samples);
        Size = size;
    }

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public U8SampledDistanceField AsContour => this;
    public IReadOnlyList<byte> Samples => samples;
    public double DistanceAtPoint(ContourPosition position) => samples[position.X + position.Y * Size.Width] - 127d;
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var row = ToRow(y);
        if (row >= Size.Height && Size.Width > 0) throw new IndexOutOfRangeException();
        return DistanceFieldStorage.InterceptsOnLine(Size, row, x => DistanceAtPoint(new ContourPosition(x, row)));
    }
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
    private static int ToRow(double y) => double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
}

internal static class DistanceFieldStorage
{
    public static void Validate<T>(ContourSize size, IEnumerable<T> input, out T[] values)
    {
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        ArgumentNullException.ThrowIfNull(input);
        values = input.ToArray();
        if ((long)size.Width * size.Height != values.Length)
            throw new ArgumentException("Sample count must equal width × height.", nameof(input));
    }

    public static IReadOnlyList<Interval1D> InterceptsOnLine(ContourSize size, double y, Func<int, double> distanceAtX)
    {
        var row = double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
        if (row >= size.Height) return Array.Empty<Interval1D>();
        var spans = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < size.Width; x++)
        {
            var inside = distanceAtX(x) < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, x)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, size.Width));
        return spans;
    }
}
