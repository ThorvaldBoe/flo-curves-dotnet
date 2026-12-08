using FloCurves.V0_3_1.Geometry;

using FloCurves.Supplemental.V0_3_1.Geometry;

namespace FloCurves.Supplemental.V0_3_1.Vectorize;

/// <summary>Finds contour edge cells by comparing successive rounded scanlines.</summary>
public sealed class InterceptScanEdgeIterator : IEnumerable<(ContourPosition Position, ContourCell Cell)>
{
    private readonly IEnumerable<IEnumerable<Interval1D>> lineIterator;

    private InterceptScanEdgeIterator(IEnumerable<IEnumerable<Interval1D>> lineIterator)
        => this.lineIterator = lineIterator;

    /// <summary>Creates an edge iterator from one rounded span sequence per scanline.</summary>
    public static InterceptScanEdgeIterator FromIterator(IEnumerable<IEnumerable<Interval1D>> lineIterator)
    {
        ArgumentNullException.ThrowIfNull(lineIterator);
        return new InterceptScanEdgeIterator(lineIterator);
    }

    /// <summary>Scans a sampled contour through its version-specific rounded row spans.</summary>
    public static IEnumerable<(ContourPosition Position, ContourCell Cell)> Scan(ISampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        return FromIterator(new ContourInterceptsIterator(contour));
    }

    public IEnumerator<(ContourPosition Position, ContourCell Cell)> GetEnumerator()
        => Enumerate().GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<(ContourPosition Position, ContourCell Cell)> Enumerate()
    {
        using var lines = lineIterator.GetEnumerator();
        var previous = new List<Interval1D>();
        var current = new List<Interval1D>();
        var finished = false;
        var yPosition = 0d;
        nuint xPosition = 0;
        var previousIndex = 0;
        var currentIndex = 0;

        void LoadLine(double requestedY)
        {
            var y = requestedY;
            while (true)
            {
                (previous, current) = (current, previous);
                current.Clear();

                if (lines.MoveNext())
                    current.AddRange(lines.Current);
                else
                {
                    finished = true;
                    current.Clear();
                }

                nuint? firstX = null;
                if (previous.Count > 0) firstX = ToCoordinate(previous[0].Start);
                if (current.Count > 0)
                {
                    var currentFirstX = ToCoordinate(current[0].Start);
                    firstX = firstX.HasValue ? Min(firstX.Value, currentFirstX) : currentFirstX;
                }

                if (firstX.HasValue)
                {
                    previousIndex = 0;
                    currentIndex = 0;
                    xPosition = firstX.Value;
                    yPosition = y;
                    return;
                }

                y += 1d;
                if (finished)
                {
                    previousIndex = 0;
                    currentIndex = 0;
                    xPosition = 0;
                    yPosition = y;
                    return;
                }
            }
        }

        LoadLine(0d);
        while (true)
        {
            if (finished && previous.Count == 0) yield break;

            while (true)
            {
                var upper = previousIndex < previous.Count ? previous[previousIndex] : (Interval1D?)null;
                var lower = currentIndex < current.Count ? current[currentIndex] : (Interval1D?)null;

                if (upper is { } upperSpan && xPosition > ToCoordinate(upperSpan.End))
                {
                    previousIndex++;
                    continue;
                }

                if (lower is { } lowerSpan && xPosition > ToCoordinate(lowerSpan.End))
                {
                    currentIndex++;
                    continue;
                }

                if (upper is null && lower is null) break;

                var beforeUpper = upper is null || xPosition < ToCoordinate(upper.Value.Start);
                var beforeLower = lower is null || xPosition < ToCoordinate(lower.Value.Start);
                if (beforeUpper && beforeLower)
                {
                    if (upper is { } nextUpper && lower is { } nextLower)
                        xPosition = Min(ToCoordinate(nextUpper.Start), ToCoordinate(nextLower.Start));
                    else if (upper is { } onlyUpper)
                        xPosition = ToCoordinate(onlyUpper.Start);
                    else
                        xPosition = ToCoordinate(lower!.Value.Start);
                    continue;
                }

                if (upper is { } insideUpper && lower is { } insideLower
                    && xPosition > ToCoordinate(insideUpper.Start) && xPosition < ToCoordinate(insideUpper.End)
                    && xPosition > ToCoordinate(insideLower.Start) && xPosition < ToCoordinate(insideLower.End))
                {
                    xPosition = Min(ToCoordinate(insideUpper.End), ToCoordinate(insideLower.End));
                    continue;
                }

                var (topLeft, topRight) = Corners(upper, xPosition);
                var (bottomLeft, bottomRight) = Corners(lower, xPosition);
                var cell = ContourCell.FromCorners(topLeft, topRight, bottomLeft, bottomRight);
                var position = new ContourPosition(xPosition, ToCoordinate(yPosition));
                xPosition = checked(xPosition + 1);
                yield return (position, cell);
            }

            LoadLine(yPosition + 1d);
        }
    }

    private static (bool Left, bool Right) Corners(Interval1D? span, nuint x)
    {
        if (span is not { } range) return (false, false);
        var start = ToCoordinate(range.Start);
        var end = ToCoordinate(range.End);
        return (x > start && x <= end, x >= start && x < end);
    }

    private static nuint Min(nuint first, nuint second) => first < second ? first : second;

    private static nuint ToCoordinate(double value)
        => double.IsNaN(value) || value <= 0d ? 0
            : value >= (double)nuint.MaxValue ? nuint.MaxValue
            : checked((nuint)Math.Truncate(value));
}
