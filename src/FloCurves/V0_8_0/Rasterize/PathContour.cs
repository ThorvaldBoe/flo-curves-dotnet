using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A scan-converted contour generated from Bézier paths using an even-odd winding rule.</summary>
public sealed class PathContour<TPoint> : IColumnSampledContour where TPoint : ICoordinate2D<TPoint>
{
    private sealed record CurveEntry(Curve<TPoint> Curve, double MinX, double MinY, double MaxX, double MaxY);
    private sealed record Intercept(int CurveIndex, double T, double Position);
    private readonly CurveEntry[] curves;

    private PathContour(IEnumerable<CurveEntry> curves, ContourSize size)
        => (this.curves, Size) = (curves.ToArray(), size);

    public ContourSize Size { get; }

    public static PathContour<TPoint> FromPath(IEnumerable<IBezierPath<TPoint>> paths, ContourSize size)
    {
        var curves = new List<CurveEntry>();
        foreach (var path in paths)
        {
            var start = path.StartPoint;
            foreach (var segment in path.Segments)
            {
                var curve = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
                start = segment.EndPoint;
                if (IsTiny(curve)) continue;
                var bounds = curve.BoundingBox();
                curves.Add(new CurveEntry(curve, bounds.Min.X, bounds.Min.Y, bounds.Max.X, bounds.Max.Y));
            }
        }
        return new PathContour<TPoint>(curves, size);
    }

    /// <summary>Centers the paths into a new contour and returns the offset to add to contour coordinates to restore source coordinates.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath(IReadOnlyList<BezierPath<TPoint>> paths, int border)
    {
        var allCurves = paths.SelectMany(path => path.ToCurves()).ToArray();
        if (allCurves.Length == 0)
        {
            var empty = FromPath(paths.Cast<IBezierPath<TPoint>>(), new ContourSize(2 * border + 2, 2 * border + 2));
            return (empty, TPoint.FromComponents(stackalloc double[2] { -1d - border, -1d - border }));
        }

        var minX = double.PositiveInfinity;
        var minY = double.PositiveInfinity;
        var maxX = double.NegativeInfinity;
        var maxY = double.NegativeInfinity;
        foreach (var curve in allCurves)
        {
            var bounds = curve.BoundingBox();
            minX = Math.Min(minX, bounds.Min.X); minY = Math.Min(minY, bounds.Min.Y);
            maxX = Math.Max(maxX, bounds.Max.X); maxY = Math.Max(maxY, bounds.Max.Y);
        }

        var offset = TPoint.FromComponents(stackalloc double[2] { minX - border - 1d, minY - border - 1d });
        var width = checked((int)Math.Ceiling(maxX - minX + 2d * border) + 2);
        var height = checked((int)Math.Ceiling(maxY - minY + 2d * border) + 2);
        var centeredPaths = paths.Select(path => path.MapPoints(point => point - offset)).ToArray();
        return (FromPath(centeredPaths.Cast<IBezierPath<TPoint>>(), new ContourSize(width, height)), offset);
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var intersections = new List<Intercept>();
        var singleCurve = curves.Length == 1;
        for (var index = 0; index < curves.Length; index++)
        {
            var entry = curves[index];
            if (y < entry.MinY || y > entry.MaxY) continue;
            var curve = entry.Curve;
            var roots = BezierAlgorithms.SolveBasisForT(curve.StartPoint.Y, curve.ControlPoints.Control1.Y,
                curve.ControlPoints.Control2.Y, curve.EndPoint.Y, y);
            foreach (var t in roots)
            {
                if (t < 0d && !singleCurve) continue;
                intersections.Add(new Intercept(index, t, curve.PointAtPos(t).X));
            }
        }
        intersections.Sort((left, right) => left.Position.CompareTo(right.Position));
        RemoveDuplicateIntercepts(intersections);

        var spans = new List<Interval1D>(intersections.Count / 2);
        for (var index = 0; index + 1 < intersections.Count; index += 2)
            spans.Add(new Interval1D(intersections[index].Position, intersections[index + 1].Position));
        return Clip(spans, Size.Width);
    }

    public IReadOnlyList<Interval1D> InterceptsOnColumn(double x)
    {
        var positions = new List<double>();
        foreach (var entry in curves)
        {
            if (x < entry.MinX || x > entry.MaxX) continue;
            var curve = entry.Curve;
            foreach (var t in BezierAlgorithms.SolveBasisForT(curve.StartPoint.X, curve.ControlPoints.Control1.X,
                         curve.ControlPoints.Control2.X, curve.EndPoint.X, x))
                if (t > 0d) positions.Add(curve.PointAtPos(t).Y);
        }
        positions.Sort();
        var spans = new List<Interval1D>(positions.Count / 2);
        for (var index = 0; index + 1 < positions.Count; index += 2)
            spans.Add(new Interval1D(positions[index], positions[index + 1]));
        return Clip(spans, Size.Height);
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundAndMerge(InterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);

    private static bool IsTiny(Curve<TPoint> curve)
        => curve.StartPoint.DistanceTo(curve.EndPoint) <= 1e-6d && curve.ControlPolygonLength() <= 1e-6d;

    private bool AreNeighbors(int first, int second)
        => Math.Abs(first - second) == 1 || (first == 0 && second == curves.Length - 1) || (second == 0 && first == curves.Length - 1);

    private void RemoveDuplicateIntercepts(List<Intercept> intercepts)
    {
        const double minDistance = 1e-6d;
        var index = 0;
        while (intercepts.Count > 1 && index < intercepts.Count)
        {
            var nextIndex = index + 1 < intercepts.Count ? index + 1 : 0;
            var previous = intercepts[index];
            var next = intercepts[nextIndex];
            if (AreNeighbors(previous.CurveIndex, next.CurveIndex) && Math.Abs(previous.Position - next.Position) <= minDistance)
            {
                var previousCurve = curves[previous.CurveIndex].Curve;
                var nextCurve = curves[next.CurveIndex].Curve;
                var previousSection = previous.T < 0.5d ? previousCurve.Section(0d, previous.T) : previousCurve.Section(previous.T, 1d);
                var nextSection = next.T < 0.5d ? nextCurve.Section(0d, next.T) : nextCurve.Section(next.T, 1d);
                var sectionLength = (previous.T == 0d && next.T == 1d) || (previous.T == 1d && next.T == 0d)
                    ? 0d
                    : previousSection.ControlPolygonLength() + nextSection.ControlPolygonLength();
                if (sectionLength <= minDistance && SameSideHorizontally(previous, next))
                    intercepts.RemoveAt(index);
                else
                    index++;
            }
            else index++;
        }
    }

    private bool SameSideHorizontally(Intercept previous, Intercept next)
    {
        var previousTangent = curves[previous.CurveIndex].Curve.TangentAtPos(previous.T).Y;
        var nextTangent = curves[next.CurveIndex].Curve.TangentAtPos(next.T).Y;
        return Math.Sign(previousTangent) == Math.Sign(nextTangent) || previousTangent == 0d || nextTangent == 0d;
    }

    private static IReadOnlyList<Interval1D> Clip(IEnumerable<Interval1D> spans, int limit)
        => spans.Where(span => span.End >= 0d && span.Start < limit)
            .Select(span => new Interval1D(Math.Max(0d, span.Start), Math.Min(limit, span.End)))
            .Where(span => span.Start < span.End)
            .ToArray();

    private static IReadOnlyList<Interval1D> RoundAndMerge(IEnumerable<Interval1D> spans)
    {
        var rounded = spans.Select(span => new Interval1D(Math.Ceiling(span.Start), Math.Ceiling(span.End)))
            .Where(span => !span.IsEmpty).ToList();
        if (rounded.Count <= 1) return rounded;
        var merged = new List<Interval1D>();
        var current = rounded[0];
        foreach (var next in rounded.Skip(1))
        {
            if (current.End >= next.Start) current = current with { End = next.End };
            else { merged.Add(current); current = next; }
        }
        merged.Add(current);
        return merged;
    }
}
