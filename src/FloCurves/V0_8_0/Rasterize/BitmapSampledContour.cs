using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

public sealed class BoolSampledContour : ISampledContour
{
    private readonly bool[] samples;

    public BoolSampledContour(ContourSize size, IEnumerable<bool> samples)
    {
        Size = size;
        this.samples = samples.ToArray();
        ValidateSampleCount(size, this.samples.Length);
    }

    public ContourSize Size { get; }
    public IReadOnlyList<bool> Samples => samples;

    public bool PointIsInside(ContourPosition position)
        => position.X < 0 || position.Y < 0 || position.X >= Size.Width || position.Y >= Size.Height
            ? false
            : samples[position.X + position.Y * Size.Width];

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => BitmapContourOperations.GetIntercepts(Size, y, PointIsInside);

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    internal static void ValidateSampleCount(ContourSize size, int count)
    {
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        if ((long)size.Width * size.Height != count) throw new ArgumentException("Sample count must equal width × height.", nameof(count));
    }
}

public sealed class U8SampledContour : ISampledContour
{
    private readonly byte[] samples;

    public U8SampledContour(ContourSize size, IEnumerable<byte> samples)
    {
        Size = size;
        this.samples = samples.ToArray();
        BoolSampledContour.ValidateSampleCount(size, this.samples.Length);
    }

    public ContourSize Size { get; }
    public IReadOnlyList<byte> Samples => samples;

    public bool PointIsInside(ContourPosition position)
        => position.X >= 0 && position.Y >= 0 && position.X < Size.Width && position.Y < Size.Height
            && samples[position.X + position.Y * Size.Width] != 0;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => BitmapContourOperations.GetIntercepts(Size, y, PointIsInside);

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
}

internal static class BitmapContourOperations
{
    public static IReadOnlyList<Interval1D> GetIntercepts(ContourSize size, double y, Func<ContourPosition, bool> isInside)
    {
        var row = double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
        var ranges = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < size.Width; x++)
        {
            var inside = isInside(new ContourPosition(x, row));
            if (start is null && inside) start = x;
            else if (start is not null && !inside)
            {
                ranges.Add(new Interval1D(start.Value, x));
                start = null;
            }
        }
        if (start is not null) ranges.Add(new Interval1D(start.Value, size.Width));
        return ranges;
    }
}
