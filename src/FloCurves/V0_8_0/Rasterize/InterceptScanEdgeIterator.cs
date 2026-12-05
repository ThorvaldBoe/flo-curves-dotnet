using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>Scans a sampled contour in y-major, then x-major order and returns mixed (edge) cells.</summary>
internal static class InterceptScanEdgeIterator
{
    public static IEnumerable<(ContourPosition Position, ContourCell Cell)> Scan(ISampledContour contour)
    {
        var previous = Array.Empty<Interval1D>();
        for (var y = 0; y <= contour.Size.Height; y++)
        {
            var current = y < contour.Size.Height
                ? contour.RoundedInterceptsOnLine(y).ToArray()
                : Array.Empty<Interval1D>();
            if (previous.Length > 0 || current.Length > 0)
            {
                var minX = Math.Min(FirstStart(previous), FirstStart(current));
                var maxX = Math.Max(LastEnd(previous), LastEnd(current));
                for (var x = minX; x <= maxX; x++)
                {
                    var top = CornersAt(previous, x);
                    var bottom = CornersAt(current, x);
                    var cell = ContourCell.FromCorners(top.Left, top.Right, bottom.Left, bottom.Right);
                    if (cell.IsOnEdge) yield return (new ContourPosition(x, y), cell);
                }
            }
            previous = current;
        }
    }

    private static int FirstStart(IReadOnlyList<Interval1D> ranges)
        => ranges.Count == 0 ? int.MaxValue : (int)ranges[0].Start;

    private static int LastEnd(IReadOnlyList<Interval1D> ranges)
        => ranges.Count == 0 ? int.MinValue : (int)ranges[^1].End;

    private static (bool Left, bool Right) CornersAt(IReadOnlyList<Interval1D> ranges, int x)
    {
        foreach (var range in ranges)
        {
            if (x > range.End) continue;
            if (x < range.Start) break;
            return (x > range.Start && x <= range.End, x >= range.Start && x < range.End);
        }
        return (false, false);
    }
}
