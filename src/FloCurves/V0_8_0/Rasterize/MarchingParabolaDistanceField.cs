using FloCurves.V0_8_0.Bezier;
using FloCurves.Internal;
using FloCurves.Geometry;
using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A signed squared-distance raster produced by the two-pass marching-parabolas transform.</summary>
public sealed class MarchingParabolaDistanceField : ISampledContour
{
    private readonly double[] squaredDistances;

    private MarchingParabolaDistanceField(int width, int height, double[] squaredDistances)
        => (Size, this.squaredDistances) = (new ContourSize(width, height), squaredDistances);

    public ContourSize Size { get; }
    public IReadOnlyList<double> SquaredDistances => squaredDistances;

    /// <summary>Builds a signed distance field from ordered vertical and horizontal shape spans.</summary>
    public static MarchingParabolaDistanceField FromIntercepts(
        int width,
        int height,
        Func<double, IEnumerable<Interval1D>> interceptsForX,
        Func<double, IEnumerable<Interval1D>> interceptsForY)
    {
        ArgumentNullException.ThrowIfNull(interceptsForX);
        ArgumentNullException.ThrowIfNull(interceptsForY);
        if (width < 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height < 0) throw new ArgumentOutOfRangeException(nameof(height));

        var area = checked(width * height);
        var xDistances = Enumerable.Repeat(double.PositiveInfinity, area).ToArray();
        for (var x = 0; x < width; x++)
        {
            var intervals = interceptsForX(x).ToArray();
            if (intervals.Length == 0) continue;
            var currentIndex = 0;
            for (var y = 0; y < height; y++)
            {
                var position = (double)y;
                while (true)
                {
                    var current = intervals[currentIndex];
                    if (position >= current.Start)
                    {
                        if (position > current.End)
                        {
                            var distanceToEnd = Square(position - current.End);
                            if (currentIndex + 1 < intervals.Length)
                            {
                                var next = intervals[currentIndex + 1];
                                var distanceToNext = Square(position - next.Start);
                                if (distanceToNext <= distanceToEnd)
                                {
                                    currentIndex++;
                                    continue;
                                }
                            }
                            xDistances[y * width + x] = distanceToEnd;
                            break;
                        }

                        var toStart = Square(position - current.Start);
                        var toEnd = Square(position - current.End);
                        xDistances[y * width + x] = -RustFloatMath.Min(toStart, toEnd);
                        break;
                    }

                    xDistances[y * width + x] = Square(position - current.Start);
                    break;
                }
            }
        }

        var signedSquaredDistances = new double[area];
        for (var y = 0; y < height; y++)
        {
            var rowOffset = y * width;
            var originalRow = xDistances.AsSpan(rowOffset, width).ToArray();
            var xSources = new List<Parabola>();
            for (var x = 0; x < width; x++)
                if (!double.IsInfinity(originalRow[x])) xSources.Add(new Parabola(x, Math.Abs(originalRow[x])));

            var edgeSources = interceptsForY(y).SelectMany(span => new[]
            {
                new Parabola(span.Start, 0d), new Parabola(span.End, 0d)
            }).ToArray();
            var orderedSources = MergeSources(xSources, edgeSources);
            var distances = new MarchingParabolasIterator(orderedSources, Enumerable.Range(0, width).Select(x => (double)x));
            var outputIndex = 0;
            foreach (var distance in distances)
            {
                signedSquaredDistances[rowOffset + outputIndex] = originalRow[outputIndex] < 0d ? -distance.Value : distance.Value;
                outputIndex++;
            }
        }

        return new MarchingParabolaDistanceField(width, height, signedSquaredDistances);
    }

    /// <summary>Builds a distance field for a path set sampled inside a caller-selected world-coordinate region.</summary>
    public static MarchingParabolaDistanceField FromPathRegion<TPoint>(double xOrigin, double yOrigin, int width, int height, IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var contour = PathContour<TPoint>.FromPath(paths, new ContourSize(width, height));
        return FromIntercepts(width, height,
            x => contour.InterceptsOnColumn(x + yOrigin).Select(span => new Interval1D(span.Start - yOrigin, span.End - yOrigin)),
            y => contour.InterceptsOnLine(y + xOrigin).Select(span => new Interval1D(span.Start - xOrigin, span.End - xOrigin)));
    }

    /// <summary>Calculates a path bounding region with a four-pixel border and returns its world-coordinate origin.</summary>
    public static (MarchingParabolaDistanceField Field, Coord2 Origin) FromPath<TPoint>(IEnumerable<IBezierPath<TPoint>> paths)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var pathArray = paths.ToArray();
        var curves = pathArray.SelectMany(path =>
        {
            var start = path.StartPoint;
            var pathCurves = new List<Curve<TPoint>>(path.Segments.Count);
            foreach (var segment in path.Segments)
            {
                pathCurves.Add(Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint));
                start = segment.EndPoint;
            }
            return pathCurves;
        }).ToArray();
        if (curves.Length == 0) throw new ArgumentException("At least one non-empty path is required.", nameof(paths));
        var minimum = TPoint.FromComponents(stackalloc double[2] { double.PositiveInfinity, double.PositiveInfinity });
        var maximum = TPoint.FromComponents(stackalloc double[2] { double.NegativeInfinity, double.NegativeInfinity });
        foreach (var curve in curves)
        {
            var bounds = curve.BoundingBox();
            minimum = TPoint.FromSmallestComponents(minimum, bounds.Min);
            maximum = TPoint.FromBiggestComponents(maximum, bounds.Max);
        }
        var originX = minimum.X - 4d; var originY = minimum.Y - 4d;
        var width = checked((int)Math.Ceiling(maximum.X - originX) + 4);
        var height = checked((int)Math.Ceiling(maximum.Y - originY) + 4);
        var field = FromPathRegion(originX, originY, width, height, pathArray);
        return (field, new Coord2(originX, originY));
    }

    /// <summary>Returns the signed distance at a sample, clamping coordinates past the final row or column as upstream does.</summary>
    public double DistanceAtPoint(ContourPosition position)
    {
        if (Size.Width == 0 || Size.Height == 0) return double.PositiveInfinity;
        var x = Math.Min(position.X, Size.Width - 1);
        var y = Math.Min(position.Y, Size.Height - 1);
        if (x < 0 || y < 0) return double.PositiveInfinity;
        var distanceSquared = squaredDistances[y * Size.Width + x];
        return distanceSquared >= 0d ? Math.Sqrt(distanceSquared) : -Math.Sqrt(-distanceSquared);
    }

    public bool PointIsInside(ContourPosition position)
    {
        if (position.X < 0 || position.Y < 0 || position.X >= Size.Width || position.Y >= Size.Height) return false;
        return squaredDistances[position.Y * Size.Width + position.X] <= 0d;
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y) => SpansOnRow(RasterIndexConversions.FloorToUnsignedInt(y));
    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x) => SpansOnColumn(RasterIndexConversions.FloorToUnsignedInt(x));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => InterceptsOnLine(y);
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private IReadOnlyList<Interval1D> SpansOnRow(int y)
    {
        var spans = new List<Interval1D>();
        int? start = null;
        for (var x = 0; x < Size.Width; x++)
        {
            var inside = IsInsideUnchecked(x, y);
            if (start is null && inside) start = x;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, x)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, Size.Width));
        return spans;
    }

    private IReadOnlyList<Interval1D> SpansOnColumn(int x)
    {
        var spans = new List<Interval1D>();
        int? start = null;
        for (var y = 0; y < Size.Height; y++)
        {
            var inside = IsInsideUnchecked(x, y);
            if (start is null && inside) start = y;
            else if (start is not null && !inside) { spans.Add(new Interval1D(start.Value, y)); start = null; }
        }
        if (start is not null) spans.Add(new Interval1D(start.Value, Size.Height));
        return spans;
    }

    private bool IsInsideUnchecked(int x, int y)
        => x >= 0 && y >= 0 && x < Size.Width && y < Size.Height && squaredDistances[y * Size.Width + x] <= 0d;

    private static double Square(double value) => value * value;

    private static IReadOnlyList<Parabola> MergeSources(IReadOnlyList<Parabola> xSources, IReadOnlyList<Parabola> edgeSources)
    {
        var merged = new List<Parabola>(xSources.Count + edgeSources.Count);
        var xIndex = 0;
        var edgeIndex = 0;
        while (xIndex < xSources.Count && edgeIndex < edgeSources.Count)
        {
            if (xSources[xIndex].X < edgeSources[edgeIndex].X) merged.Add(xSources[xIndex++]);
            else merged.Add(edgeSources[edgeIndex++]);
        }
        while (xIndex < xSources.Count) merged.Add(xSources[xIndex++]);
        while (edgeIndex < edgeSources.Count) merged.Add(edgeSources[edgeIndex++]);
        return merged;
    }
}
