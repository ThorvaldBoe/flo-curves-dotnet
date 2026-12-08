using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

using FloCurves.V0_8_0.Rasterize;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A row-major, signed 32-bit floating point distance field.</summary>
public sealed class F32SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F32SampledDistanceField>, IEquatable<F32SampledDistanceField>
{
    public F32SampledDistanceField(ContourSize size, IEnumerable<float> samples)
    {
        DistanceFieldStorage.CopySamples(size, samples, out var values);
        Size = size;
        Samples = values.ToList();
    }

    public ContourSize Size { get; set; }
    public ContourSize FieldSize => Size;
    public F32SampledDistanceField AsContour => this;
    public List<float> Samples { get; set; }

    public bool Equals(F32SampledDistanceField? other)
    {
        if (other is null || Size != other.Size || Samples.Count != other.Samples.Count) return false;
        for (var index = 0; index < Samples.Count; index++)
            if (!(Samples[index] == other.Samples[index])) return false;
        return true;
    }

    public override bool Equals(object? obj) => obj is F32SampledDistanceField other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Size);
        foreach (var sample in Samples) hash.Add(sample);
        return hash.ToHashCode();
    }

    public static bool operator ==(F32SampledDistanceField? left, F32SampledDistanceField? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(F32SampledDistanceField? left, F32SampledDistanceField? right)
        => !(left == right);
    public double DistanceAtPoint(ContourPosition position)
        => position.X < Size.Width && position.Y < Size.Height
            ? Samples[ContourIndexConversions.FlatArrayIndex(position, Size)]
            : double.MaxValue;
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => DistanceFieldStorage.InterceptsOnLine(Size, y, x => DistanceAtPoint(new ContourPosition(x, ToRow(y))));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
    private static int ToRow(double y) => double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
}

/// <summary>A row-major byte distance field where signed distance is sample value minus 127.</summary>
public sealed class U8SampledDistanceField : ISampledContour, ISampledSignedDistanceField<U8SampledDistanceField>, IEquatable<U8SampledDistanceField>
{
    public U8SampledDistanceField(ContourSize size, IEnumerable<byte> samples)
    {
        DistanceFieldStorage.CopySamples(size, samples, out var values);
        Size = size;
        Samples = values.ToList();
    }

    public ContourSize Size { get; set; }
    public ContourSize FieldSize => Size;
    public U8SampledDistanceField AsContour => this;
    public List<byte> Samples { get; set; }

    public bool Equals(U8SampledDistanceField? other)
        => other is not null && Size == other.Size && Samples.SequenceEqual(other.Samples);

    public override bool Equals(object? obj) => obj is U8SampledDistanceField other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Size);
        foreach (var sample in Samples) hash.Add(sample);
        return hash.ToHashCode();
    }

    public static bool operator ==(U8SampledDistanceField? left, U8SampledDistanceField? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(U8SampledDistanceField? left, U8SampledDistanceField? right)
        => !(left == right);
    public double DistanceAtPoint(ContourPosition position)
        => Samples[ContourIndexConversions.FlatArrayIndex(position, Size)] - 127d;
    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
        => DistanceFieldStorage.InterceptsOnLine(Size, y,
            x => DistanceAtPoint(new ContourPosition((nuint)x, ContourIndexConversions.FloorToUnsigned(y))),
            allowRowsPastDeclaredHeight: true);
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
}

internal static class DistanceFieldStorage
{
    public static void CopySamples<T>(ContourSize size, IEnumerable<T> input, out T[] values)
    {
        _ = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        _ = ContourIndexConversions.ToInt32(size.Height, nameof(size));
        ArgumentNullException.ThrowIfNull(input);
        values = input.ToArray();
    }

    public static IReadOnlyList<Interval1D> InterceptsOnLine(ContourSize size, double y, Func<int, double> distanceAtX, bool allowRowsPastDeclaredHeight = false)
    {
        var row = ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(y));
        if (!allowRowsPastDeclaredHeight && (nuint)row >= size.Height) return Array.Empty<Interval1D>();
        var width = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        var spans = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < width; x++)
        {
            var inside = distanceAtX(x) < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, x)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, width));
        return spans;
    }
}
