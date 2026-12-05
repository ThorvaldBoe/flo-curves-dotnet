using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A row-major, signed 64-bit floating point distance field.</summary>
public sealed class F64SampledDistanceField : ISampledContour, ISampledSignedDistanceField<F64SampledDistanceField>
{
    private readonly double[] samples;

    public F64SampledDistanceField(ContourSize size, IEnumerable<double> samples)
    {
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        ArgumentNullException.ThrowIfNull(samples);
        this.samples = samples.ToArray();
        if ((long)size.Width * size.Height != this.samples.Length)
            throw new ArgumentException("Sample count must equal width × height.", nameof(samples));
        Size = size;
    }

    public ContourSize Size { get; }
    public ContourSize FieldSize => Size;
    public F64SampledDistanceField AsContour => this;
    public IReadOnlyList<double> Samples => samples;

    public double DistanceAtPoint(ContourPosition position)
    {
        if (position.X < 0 || position.Y < 0 || position.X >= Size.Width || position.Y >= Size.Height)
            return double.MaxValue;
        return samples[position.X + position.Y * Size.Width];
    }

    public bool PointIsInside(ContourPosition position) => DistanceAtPoint(position) < 0d;

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var row = double.IsNaN(y) || y <= 0d ? 0 : y >= int.MaxValue ? int.MaxValue : (int)Math.Floor(y);
        if (row >= Size.Height) return Array.Empty<Interval1D>();
        var spans = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < Size.Width; x++)
        {
            var inside = samples[x + row * Size.Width] < 0d;
            if (start is null && inside) start = x;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, x)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, Size.Width));
        return spans;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);
}

/// <summary>Creates a row-major F64 signed distance field from a function of integer sample coordinates.</summary>
public static class DistanceFieldFactory
{
    public static F64SampledDistanceField CreateDistanceField(Func<double, double, double> signedDistanceAtPoint, ContourSize size)
    {
        ArgumentNullException.ThrowIfNull(signedDistanceAtPoint);
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        var sampleCount = checked(size.Width * size.Height);
        var samples = new double[sampleCount];
        for (var index = 0; index < samples.Length; index++)
        {
            var x = index % size.Width;
            var y = index / size.Width;
            samples[index] = signedDistanceAtPoint(x, y);
        }
        return new F64SampledDistanceField(size, samples);
    }
}
