using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

public sealed class BoolSampledContour : ISampledContour, IEquatable<BoolSampledContour>
{
    public BoolSampledContour(ContourSize size, IEnumerable<bool> samples)
    {
        Size = size;
        Samples = samples.ToList();
        ValidateSize(size);
    }

    public ContourSize Size { get; set; }
    public List<bool> Samples { get; set; }

    public bool Equals(BoolSampledContour? other)
        => other is not null && Size == other.Size && Samples.SequenceEqual(other.Samples);

    public override bool Equals(object? obj) => obj is BoolSampledContour other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Size);
        foreach (var sample in Samples) hash.Add(sample);
        return hash.ToHashCode();
    }

    public static bool operator ==(BoolSampledContour? left, BoolSampledContour? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(BoolSampledContour? left, BoolSampledContour? right)
        => !(left == right);

    public bool PointIsInside(ContourPosition position)
        => Samples[ContourIndexConversions.FlatArrayIndex(position, Size)];

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => BitmapContourOperations.GetIntercepts(Size, y, PointIsInside);

    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => SampledContourDefaults.RoundAndMerge(InterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    internal static void ValidateSize(ContourSize size)
    {
        if (size.Width == 0 || size.Height == 0) return;
        _ = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        _ = ContourIndexConversions.ToInt32(size.Height, nameof(size));
    }
}

public sealed class U8SampledContour : ISampledContour, IEquatable<U8SampledContour>
{
    public U8SampledContour(ContourSize size, IEnumerable<byte> samples)
    {
        Size = size;
        Samples = samples.ToList();
        BoolSampledContour.ValidateSize(size);
    }

    public ContourSize Size { get; set; }
    public List<byte> Samples { get; set; }

    public bool Equals(U8SampledContour? other)
        => other is not null && Size == other.Size && Samples.SequenceEqual(other.Samples);

    public override bool Equals(object? obj) => obj is U8SampledContour other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Size);
        foreach (var sample in Samples) hash.Add(sample);
        return hash.ToHashCode();
    }

    public static bool operator ==(U8SampledContour? left, U8SampledContour? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(U8SampledContour? left, U8SampledContour? right)
        => !(left == right);

    public bool PointIsInside(ContourPosition position)
        => Samples[ContourIndexConversions.FlatArrayIndex(position, Size)] != 0;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => BitmapContourOperations.GetIntercepts(Size, y, PointIsInside);

    public IReadOnlyList<IndexRange1D> RoundedInterceptsOnLine(double y) => SampledContourDefaults.RoundAndMerge(InterceptsOnLine(y));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
}

internal static class BitmapContourOperations
{
    public static IReadOnlyList<Interval1D> GetIntercepts(ContourSize size, double y, Func<ContourPosition, bool> isInside)
    {
        if (size.Width == 0) return Array.Empty<Interval1D>();
        var row = ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(y));
        var width = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        var ranges = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < width; x++)
        {
            var inside = isInside(new ContourPosition(x, row));
            if (start is null && inside) start = x;
            else if (start is not null && !inside)
            {
                ranges.Add(new Interval1D(start.Value, x));
                start = null;
            }
        }
        if (start is not null) ranges.Add(new Interval1D(start.Value, width));
        return ranges;
    }
}
