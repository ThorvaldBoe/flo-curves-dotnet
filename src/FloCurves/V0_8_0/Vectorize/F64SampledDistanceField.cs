using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>A row-major, signed 64-bit floating point distance field.</summary>
public sealed class F64SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F64SampledDistanceField>, IEquatable<F64SampledDistanceField>
{
    public F64SampledDistanceField(ContourSize size, IEnumerable<double> samples)
    {
        _ = ContourIndexConversions.ToInt32(size.Width, nameof(size));
        _ = ContourIndexConversions.ToInt32(size.Height, nameof(size));
        ArgumentNullException.ThrowIfNull(samples);
        Samples = samples.ToList();
        Size = size;
    }

    public ContourSize Size { get; set; }
    public ContourSize FieldSize => Size;
    public F64SampledDistanceField AsContour => this;
    public List<double> Samples { get; set; }

    public bool Equals(F64SampledDistanceField? other)
    {
        if (other is null || Size != other.Size || Samples.Count != other.Samples.Count) return false;
        for (var index = 0; index < Samples.Count; index++)
            if (!(Samples[index] == other.Samples[index])) return false;
        return true;
    }

    public override bool Equals(object? obj) => obj is F64SampledDistanceField other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Size);
        foreach (var sample in Samples) hash.Add(sample);
        return hash.ToHashCode();
    }

    public static bool operator ==(F64SampledDistanceField? left, F64SampledDistanceField? right)
        => left is null ? right is null : left.Equals(right);

    public static bool operator !=(F64SampledDistanceField? left, F64SampledDistanceField? right)
        => !(left == right);

    public double DistanceAtPoint(ContourPosition position)
    {
        if (position.X >= Size.Width || position.Y >= Size.Height)
            return double.MaxValue;
        return Samples[ContourIndexConversions.FlatArrayIndex(position, Size)];
    }

    public bool PointIsInside(ContourPosition position) => DistanceAtPoint(position) < 0d;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var row = ContourIndexConversions.ToInt32(ContourIndexConversions.FloorToUnsigned(y));
        if ((nuint)row >= Size.Height) return Array.Empty<Interval1D>();
        var width = ContourIndexConversions.ToInt32(Size.Width, nameof(Size));
        var spans = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < width; x++)
        {
            var inside = Samples[checked(x + checked(row * width))] < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, x)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, width));
        return spans;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
}
