using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_8_0.Bezier;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Geometry;

using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.V0_8_0.Rasterize;

/// <summary>A scan-converted contour generated from Bézier paths using an even-odd winding rule.</summary>
public sealed class PathContour<TPoint> : IColumnSampledContour where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private sealed record CurveEntry(Curve<FloCurves.V0_8_0.Geometry.Coord1> XCurve,
        Curve<FloCurves.V0_8_0.Geometry.Coord1> YCurve, double MinX, double MinY, double MaxX, double MaxY);
    private sealed record Intercept(int CurveIndex, double T, double Position);
    private readonly CurveEntry[] curves;

    private PathContour(IEnumerable<CurveEntry> curves, ContourSize size)
        => (this.curves, Size) = (curves.ToArray(), size);

    public ContourSize Size { get; }

    /// <summary>Copies the contour and its stored curve entries.</summary>
    public PathContour<TPoint> Clone() => new(curves, Size);

    public static PathContour<TPoint> FromPath(IEnumerable<IBezierPath<TPoint>> paths, ContourSize size)
    {
        var curves = new List<CurveEntry>();
        foreach (var path in paths)
        {
            var start = path.StartPoint;
            foreach (var segment in path.GetSegments())
            {
                var curve = Curve<TPoint>.FromPoints(start, (segment.Control1, segment.Control2), segment.EndPoint);
                start = segment.EndPoint;
                if (curve.IsTiny()) continue;
                var bounds = curve.BoundingBox();
                var xCurve = Curve<FloCurves.V0_8_0.Geometry.Coord1>.FromPoints(
                    new(curve.StartPoint.X), (new(curve.ControlPoints.Control1.X), new(curve.ControlPoints.Control2.X)), new(curve.EndPoint.X));
                var yCurve = Curve<FloCurves.V0_8_0.Geometry.Coord1>.FromPoints(
                    new(curve.StartPoint.Y), (new(curve.ControlPoints.Control1.Y), new(curve.ControlPoints.Control2.Y)), new(curve.EndPoint.Y));
                curves.Add(new CurveEntry(xCurve, yCurve, bounds.Min.X, bounds.Min.Y, bounds.Max.X, bounds.Max.Y));
            }
        }
        return new PathContour<TPoint>(curves, size);
    }

    /// <summary>Centers the paths into a new contour and returns the offset to add to contour coordinates to restore source coordinates.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath(IReadOnlyList<BezierPath<TPoint>> paths, nuint border)
        => CenterPath<BezierPath<TPoint>>(paths, border);

    /// <summary>Centers the paths using .NET signed border units, rejecting negative values.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath(IReadOnlyList<BezierPath<TPoint>> paths, int border)
    {
        if (border < 0) throw new ArgumentOutOfRangeException(nameof(border));
        return CenterPath(paths, (nuint)border);
    }

    /// <summary>Centers any self-typed path factory into a new contour and returns the offset to restore source coordinates.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath<TPath>(IReadOnlyList<TPath> paths, nuint border)
        where TPath : IBezierPathFactory<TPath, TPoint>
    {
        var allCurves = paths.SelectMany(path => path.ToCurves<Curve<TPoint>>()).ToArray();
        if (allCurves.Length == 0)
        {
            var emptySize = ContourIndexConversions.CeilingToUnsigned(2d * border + 2d);
            var empty = FromPath(paths.Cast<IBezierPath<TPoint>>(), new ContourSize(emptySize, emptySize));
            return (empty, TPoint.FromComponents(stackalloc double[2] { -1d - border, -1d - border }));
        }

        var minimum = TPoint.FromComponents(stackalloc double[2] { double.PositiveInfinity, double.PositiveInfinity });
        var maximum = TPoint.FromComponents(stackalloc double[2] { double.NegativeInfinity, double.NegativeInfinity });
        foreach (var curve in allCurves)
        {
            var bounds = curve.BoundingBox();
            minimum = TPoint.FromSmallestComponents(minimum, bounds.Min);
            maximum = TPoint.FromBiggestComponents(maximum, bounds.Max);
        }

        var minX = minimum.X; var minY = minimum.Y;
        var maxX = maximum.X; var maxY = maximum.Y;
        var offset = TPoint.FromComponents(stackalloc double[2] { minX - border - 1d, minY - border - 1d });
        var width = ContourIndexConversions.CeilingToUnsigned(Math.Ceiling(maxX - minX + 2d * border) + 2d);
        var height = ContourIndexConversions.CeilingToUnsigned(Math.Ceiling(maxY - minY + 2d * border) + 2d);
        var centeredPaths = paths.Select(path => path.MapPoints<TPath>(point => point - offset)).ToArray();
        return (FromPath(centeredPaths.Cast<IBezierPath<TPoint>>(), new ContourSize(width, height)), offset);
    }

    /// <summary>Centers any self-typed path factory using .NET signed border units, rejecting negative values.</summary>
    public static (PathContour<TPoint> Contour, TPoint Offset) CenterPath<TPath>(IReadOnlyList<TPath> paths, int border)
        where TPath : IBezierPathFactory<TPath, TPoint>
    {
        if (border < 0) throw new ArgumentOutOfRangeException(nameof(border));
        return CenterPath<TPath>(paths, (nuint)border);
    }

    public IReadOnlyList<Interval1D> InterceptsOnLine(double y)
    {
        var intersections = new List<Intercept>();
        var singleCurve = curves.Length == 1;
        for (var index = 0; index < curves.Length; index++)
        {
            var entry = curves[index];
            if (y < entry.MinY || y > entry.MaxY) continue;
            var curveY = entry.YCurve;
            var roots = BezierAlgorithms.SolveBasisForT(curveY.StartPoint.Value, curveY.ControlPoints.Control1.Value,
                curveY.ControlPoints.Control2.Value, curveY.EndPoint.Value, y);
            foreach (var t in roots)
            {
                if (!(t >= 0d || singleCurve)) continue;
                intersections.Add(new Intercept(index, t, entry.XCurve.PointAtPos(t).Value));
            }
        }
        intersections.Sort((left, right) => RustFloatMath.TotalCompare(left.Position, right.Position));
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
            var curveX = entry.XCurve;
            foreach (var t in BezierAlgorithms.SolveBasisForT(curveX.StartPoint.Value, curveX.ControlPoints.Control1.Value,
                         curveX.ControlPoints.Control2.Value, curveX.EndPoint.Value, x))
                if (t > 0d) positions.Add(entry.YCurve.PointAtPos(t).Value);
        }
        positions.Sort(RustFloatMath.TotalCompare);
        var spans = new List<Interval1D>(positions.Count / 2);
        for (var index = 0; index + 1 < positions.Count; index += 2)
            spans.Add(new Interval1D(positions[index], positions[index + 1]));
        return Clip(spans, Size.Height);
    }

    public IReadOnlyList<Interval1D> RoundedInterceptsOnLine(double y) => RoundAndMerge(InterceptsOnLine(y));
    public IReadOnlyList<Interval1D> RoundedInterceptsOnColumn(double x) => RoundAndMerge(InterceptsOnColumn(x));
    public IEnumerable<(ContourPosition Position, ContourCell Cell)> EdgeCellIterator() => InterceptScanEdgeIterator.Scan(this);


    private bool AreNeighbors(int first, int second)
        => Math.Abs(first - second) == 1 || (first == 0 && second == curves.Length - 1) || (second == 0 && first == curves.Length - 1);

    private void RemoveDuplicateIntercepts(List<Intercept> intercepts)
    {
        const double minDistance = 1e-6d;
        var index = 0;
        while (index < intercepts.Count)
        {
            var nextIndex = index + 1 < intercepts.Count ? index + 1 : 0;
            var previous = intercepts[index];
            var next = intercepts[nextIndex];
            if (AreNeighbors(previous.CurveIndex, next.CurveIndex) && Math.Abs(previous.Position - next.Position) <= minDistance)
            {
                var previousCurves = curves[previous.CurveIndex];
                var nextCurves = curves[next.CurveIndex];
                var previousXSection = previous.T < 0.5d ? previousCurves.XCurve.Section(0d, previous.T) : previousCurves.XCurve.Section(previous.T, 1d);
                var previousYSection = previous.T < 0.5d ? previousCurves.YCurve.Section(0d, previous.T) : previousCurves.YCurve.Section(previous.T, 1d);
                var nextXSection = next.T < 0.5d ? nextCurves.XCurve.Section(0d, next.T) : nextCurves.XCurve.Section(next.T, 1d);
                var nextYSection = next.T < 0.5d ? nextCurves.YCurve.Section(0d, next.T) : nextCurves.YCurve.Section(next.T, 1d);
                var sectionLength = (previous.T == 0d && next.T == 1d) || (previous.T == 1d && next.T == 0d)
                    ? 0d
                    : ControlPolygonLength(previousXSection, previousYSection) + ControlPolygonLength(nextXSection, nextYSection);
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
        var previousCurve = curves[previous.CurveIndex].YCurve;
        var previousDerivative = CubicBezierGeometry.Derivative4(previousCurve.StartPoint,
            previousCurve.ControlPoints.Control1, previousCurve.ControlPoints.Control2, previousCurve.EndPoint);
        var previousTangent = CubicBezierCore.DeCasteljau3(previous.T,
            previousDerivative.First, previousDerivative.Second, previousDerivative.Third).Value;

        var nextCurve = curves[next.CurveIndex].YCurve;
        var nextDerivative = CubicBezierGeometry.Derivative4(nextCurve.StartPoint,
            nextCurve.ControlPoints.Control1, nextCurve.ControlPoints.Control2, nextCurve.EndPoint);
        var nextTangent = CubicBezierCore.DeCasteljau3(next.T,
            nextDerivative.First, nextDerivative.Second, nextDerivative.Third).Value;
        return SameTangentSide(previousTangent, nextTangent);
    }

    private static double ControlPolygonLength(CurveSection<FloCurves.V0_8_0.Geometry.Coord1> xCurve,
        CurveSection<FloCurves.V0_8_0.Geometry.Coord1> yCurve)
    {
        var startX = xCurve.StartPoint.Value; var startY = yCurve.StartPoint.Value;
        var control1X = xCurve.ControlPoints.Control1.Value; var control1Y = yCurve.ControlPoints.Control1.Value;
        var control2X = xCurve.ControlPoints.Control2.Value; var control2Y = yCurve.ControlPoints.Control2.Value;
        var endX = xCurve.EndPoint.Value; var endY = yCurve.EndPoint.Value;
        static double Distance(double x1, double y1, double x2, double y2)
        {
            var dx = x1 - x2; var dy = y1 - y2;
            return Math.Sqrt(dx * dx + dy * dy);
        }
        return Distance(startX, startY, control1X, control1Y)
            + Distance(control1X, control1Y, control2X, control2Y)
            + Distance(control2X, control2Y, endX, endY);
    }

    internal static bool SameTangentSide(double previousTangent, double nextTangent)
        => RustFloatMath.Signum(previousTangent) == RustFloatMath.Signum(nextTangent)
            || previousTangent == 0d || nextTangent == 0d;

    private static IReadOnlyList<Interval1D> Clip(IEnumerable<Interval1D> spans, nuint limit)
        => spans.Where(span => span.End >= 0d && span.Start < (double)limit)
            .Select(span => new Interval1D(Math.Max(0d, span.Start), Math.Min((double)limit, span.End)))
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
