using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Vectorize;

/// <summary>Finds mixed edge cells from successive rounded scanline intercepts.</summary>
public sealed class InterceptScanEdgeIterator : IEnumerator<(ContourPosition Position, ContourCell Cell)>, IEnumerable<(ContourPosition Position, ContourCell Cell)>
{
    private readonly IEnumerator<IEnumerable<IndexRange1D>> lineIterator;
    private bool finished;
    private nuint yPosition;
    private List<IndexRange1D> previousLine = [];
    private List<IndexRange1D> currentLine = [];
    private int previousPosition;
    private int currentPosition;
    private nuint xPosition;
    private (ContourPosition Position, ContourCell Cell) current;

    private InterceptScanEdgeIterator(IEnumerable<IEnumerable<IndexRange1D>> lineIterator)
    {
        ArgumentNullException.ThrowIfNull(lineIterator);
        this.lineIterator = lineIterator.GetEnumerator();
        LoadLine(0);
    }

    /// <summary>Creates a consuming edge cursor from rounded x-intercept ranges, one sequence per y row.</summary>
    public static InterceptScanEdgeIterator FromIterator(IEnumerable<IEnumerable<IndexRange1D>> lineIterator)
        => new(lineIterator);

    /// <summary>Scans a sampled contour through its rounded row intercepts.</summary>
    public static IEnumerable<(ContourPosition Position, ContourCell Cell)> Scan(ISampledContour contour)
    {
        ArgumentNullException.ThrowIfNull(contour);
        return FromIterator(RoundedRows(contour));
    }

    private static IEnumerable<IEnumerable<IndexRange1D>> RoundedRows(ISampledContour contour)
    {
        for (nuint y = 0; y < contour.Size.Height; y = checked(y + 1))
            yield return contour.RoundedInterceptsOnLine(ContourIndexConversions.ToDouble(y));
    }

    public (ContourPosition Position, ContourCell Cell) Current => current;
    object System.Collections.IEnumerator.Current => Current;

    public bool MoveNext()
    {
        while (true)
        {
            if (finished && previousLine.Count == 0) return false;

            while (true)
            {
                var x = xPosition;
                var upper = previousPosition < previousLine.Count ? previousLine[previousPosition] : (IndexRange1D?)null;
                if (upper is IndexRange1D upperRange && x > upperRange.End)
                {
                    previousPosition++;
                    continue;
                }

                var lower = currentPosition < currentLine.Count ? currentLine[currentPosition] : (IndexRange1D?)null;
                if (lower is IndexRange1D lowerRange && x > lowerRange.End)
                {
                    currentPosition++;
                    continue;
                }

                if (upper is null && lower is null) break;

                if ((upper is null || x < upper.Value.Start) && (lower is null || x < lower.Value.Start))
                {
                    xPosition = upper is IndexRange1D upperStart && lower is IndexRange1D lowerStart
                        ? Math.Min(upperStart.Start, lowerStart.Start)
                        : upper is IndexRange1D onlyUpper
                            ? onlyUpper.Start
                            : lower!.Value.Start;
                    continue;
                }

                if (upper is IndexRange1D upperFilled && lower is IndexRange1D lowerFilled
                    && x > upperFilled.Start && x < upperFilled.End
                    && x > lowerFilled.Start && x < lowerFilled.End)
                {
                    xPosition = Math.Min(upperFilled.End, lowerFilled.End);
                    continue;
                }

                var (topLeft, topRight) = CornersAt(upper, x);
                var (bottomLeft, bottomRight) = CornersAt(lower, x);
                xPosition = checked(xPosition + 1);
                current = (new ContourPosition(x, yPosition), ContourCell.FromCorners(topLeft, topRight, bottomLeft, bottomRight));
                return true;
            }

            LoadLine(checked(yPosition + 1));
        }
    }

    public void Reset() => throw new NotSupportedException("A consumed edge iterator cannot be reset.");

    public void Dispose() => lineIterator.Dispose();

    public IEnumerator<(ContourPosition Position, ContourCell Cell)> GetEnumerator() => this;
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private void LoadLine(nuint y)
    {
        while (true)
        {
            (previousLine, currentLine) = (currentLine, previousLine);

            if (lineIterator.MoveNext())
                currentLine = lineIterator.Current.ToList();
            else
            {
                finished = true;
                currentLine.Clear();
            }

            nuint? nextX = null;
            if (previousLine.Count > 0) nextX = previousLine[0].Start;
            if (currentLine.Count > 0)
            {
                var currentStart = currentLine[0].Start;
                nextX = nextX is nuint previousStart ? Math.Min(previousStart, currentStart) : currentStart;
            }

            if (nextX is nuint startX)
            {
                previousPosition = 0;
                currentPosition = 0;
                xPosition = startX;
                yPosition = y;
                return;
            }

            y = checked(y + 1);
            if (finished)
            {
                previousPosition = 0;
                currentPosition = 0;
                xPosition = 0;
                yPosition = y;
                return;
            }
        }
    }

    private static (bool Left, bool Right) CornersAt(IndexRange1D? range, nuint x)
        => range is IndexRange1D value
            ? (x > value.Start && x <= value.End,
                x >= value.Start && x < value.End)
            : (false, false);
}
