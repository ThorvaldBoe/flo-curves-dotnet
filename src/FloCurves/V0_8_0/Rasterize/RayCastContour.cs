using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A sampled contour defined by a function that returns its filled x spans at each y position.</summary>
public sealed class RayCastContour : ISampledContour
{
    private readonly Func<double, IReadOnlyList<Interval1D>> interceptFunction;
    private readonly double scaleFactor;

    public RayCastContour(Func<double, IReadOnlyList<Interval1D>> interceptFunction, ContourSize size)
        : this(interceptFunction, size, 1d) { }

    private RayCastContour(Func<double, IReadOnlyList<Interval1D>> interceptFunction, ContourSize size, double scaleFactor)
    {
        ArgumentNullException.ThrowIfNull(interceptFunction);
        if (size.Width < 0 || size.Height < 0) throw new ArgumentOutOfRangeException(nameof(size));
        this.interceptFunction = interceptFunction;
        Size = size;
        this.scaleFactor = scaleFactor;
    }

    public ContourSize Size { get; }

    /// <summary>Creates a contour wrapper that shares the intercept delegate.</summary>
    public RayCastContour Clone() => new(interceptFunction, Size, scaleFactor);

    /// <summary>Creates a contour copy using a caller-supplied clone of the intercept delegate.</summary>
    public RayCastContour Clone(
        Func<Func<double, IReadOnlyList<Interval1D>>, Func<double, IReadOnlyList<Interval1D>>> cloneInterceptFunction)
    {
        ArgumentNullException.ThrowIfNull(cloneInterceptFunction);
        var clonedFunction = cloneInterceptFunction(interceptFunction);
        ArgumentNullException.ThrowIfNull(clonedFunction);
        return new(clonedFunction, Size, scaleFactor);
    }

    /// <summary>Returns a copy that evaluates the intercept function at y multiplied by <paramref name="scale"/>.</summary>
    public RayCastContour WithScale(double scale)
        => new(interceptFunction, Size, scale);

    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var source = interceptFunction(y * scaleFactor);
        var result = new List<Interval1D>(source.Count);
        foreach (var interval in source)
        {
            if (interval.End < 0d || interval.Start >= Size.Width) continue;
            var start = interval.Start < 0d ? 0d : interval.Start;
            var end = interval.End >= Size.Width ? Size.Width : interval.End;
            if (start < end) result.Add(new Interval1D(start, end));
        }
        return result;
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y)
    {
        var rounded = InterceptsOnLine(y)
            .Select(interval => new Interval1D(SaturatingUnsigned(interval.Start), SaturatingUnsigned(interval.End)))
            .Where(interval => interval.Start != interval.End)
            .ToList();
        if (rounded.Count <= 1) return rounded;

        var merged = new List<Interval1D>(rounded.Count);
        var current = rounded[0];
        for (var index = 1; index < rounded.Count; index++)
        {
            var next = rounded[index];
            if (current.End >= next.Start)
                current = new Interval1D(current.Start, next.End);
            else
            {
                merged.Add(current);
                current = next;
            }
        }
        merged.Add(current);
        return merged;
    }

    private static double SaturatingUnsigned(double value)
    {
        var rounded = Math.Ceiling(value);
        if (double.IsNaN(rounded) || rounded <= 0d) return 0d;
        return rounded >= ulong.MaxValue ? ulong.MaxValue : rounded;
    }
}
