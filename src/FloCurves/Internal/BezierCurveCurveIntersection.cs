using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class BezierCurveCurveIntersection
{
    private const double SmallDistance = 0.001d;
    private const double CloseEnough = 0.05d;
    private const int MaximumSubdivisionDepth = 64;

    internal readonly record struct Span<TPoint>(TPoint Start, TPoint Control1, TPoint Control2, TPoint End,
        double TMin, double TMax, double TLength)
        where TPoint : struct, ICoordinate<TPoint>
    {
        internal Span(TPoint start, TPoint control1, TPoint control2, TPoint end, double tMin, double tMax)
            : this(start, control1, control2, end, tMin, tMax, tMax - tMin) { }

        private RootCurve<TPoint>? Root { get; init; }

        // Rust CurveSection stores t_c and t_m independently. Keep the interval length
        // instead of recovering it from rounded endpoints at every recursive clip.
        internal double TForT(double t) => t * TLength + TMin;
        internal TPoint PointAtPos(double t)
        {
            var root = Root ?? new RootCurve<TPoint>(Start, Control1, Control2, End);
            return CubicBezierCore.Basis(TForT(t), root.Start, root.Control1, root.Control2, root.End);
        }
        internal double SectionTForOriginalT(double t) => (t - TMin) / TLength;
        internal double OriginalTMax => TLength + TMin;
        internal double HullLengthSquared
        {
            get
            {
                if (Math.Abs(OriginalTMax - TMin) < 0.001d) return 0d;
                var first = Control1 - Start;
                var second = Control2 - Control1;
                var third = Control2 - End;
                return first.Dot(first) + second.Dot(second) + third.Dot(third);
            }
        }

        internal Span<TPoint> Subsection(double t1, double t2)
        {
            var root = Root ?? new RootCurve<TPoint>(Start, Control1, Control2, End);
            var startT = TForT(t1);
            var endT = TForT(t2);
            var tLength = endT - startT;
            var sectionEndT = startT + tLength;
            var right = CubicBezierCore.Subdivide4(startT, root.Start, root.Control1, root.Control2, root.End).Right;
            var relativeEnd = tLength / (1d - startT);
            var section = CubicBezierCore.Subdivide4(relativeEnd, right.Start, right.Control1, right.Control2, right.End).Left;
            var start = CubicBezierCore.Basis(startT, root.Start, root.Control1, root.Control2, root.End);
            var end = CubicBezierCore.Basis(sectionEndT, root.Start, root.Control1, root.Control2, root.End);
            return new(start, section.Control1, section.Control2, end, startT, sectionEndT, tLength) { Root = root };
        }

        internal bool FastBoundsOverlap(Span<TPoint> other)
        {
            var min = TPoint.FromSmallestComponents(TPoint.FromSmallestComponents(Start, Control1), TPoint.FromSmallestComponents(Control2, End));
            var max = TPoint.FromBiggestComponents(TPoint.FromBiggestComponents(Start, Control1), TPoint.FromBiggestComponents(Control2, End));
            var otherMin = TPoint.FromSmallestComponents(TPoint.FromSmallestComponents(other.Start, other.Control1), TPoint.FromSmallestComponents(other.Control2, other.End));
            var otherMax = TPoint.FromBiggestComponents(TPoint.FromBiggestComponents(other.Start, other.Control1), TPoint.FromBiggestComponents(other.Control2, other.End));
            for (nuint component = 0; component < TPoint.ComponentCount; component++)
                if (min.GetComponent(component) > otherMax.GetComponent(component) || otherMin.GetComponent(component) > max.GetComponent(component)) return false;
            return true;
        }
    }

    private sealed record RootCurve<TPoint>(TPoint Start, TPoint Control1, TPoint Control2, TPoint End);

    internal readonly record struct FatLine(double DMin, double DMax, double A, double B, double C)
    {
        internal double Distance<TPoint>(TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint> => A * point.X + B * point.Y + C;
        internal bool IsFlat => Math.Abs(DMin) < SmallDistance && Math.Abs(DMax) < SmallDistance;

        internal static FatLine FromBand<TPoint>(TPoint lineStart, TPoint lineEnd, double dMin, double dMax)
            where TPoint : struct, IVectorCoordinate2D<TPoint>
        {
            var line = Coefficients(lineStart, lineEnd);
            return new(dMin, dMax, line.A, line.B, line.C);
        }

        internal static FatLine FromCurve<TPoint>(Span<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        {
            var end = curve.End;
            if (curve.Start.IsNearTo(curve.End, 1e-7d)) end = curve.Start + (curve.Control2 - curve.Control1);
            var line = Coefficients(curve.Start, end);
            var d1 = line.A * curve.Control1.X + line.B * curve.Control1.Y + line.C;
            var d2 = line.A * curve.Control2.X + line.B * curve.Control2.Y + line.C;
            var scale = d1 * d2 > 0d ? 0.75d : 4d / 9d;
            return new(scale * RustFloatMath.Min(RustFloatMath.Min(d1, d2), 0d), scale * RustFloatMath.Max(RustFloatMath.Max(d1, d2), 0d), line.A, line.B, line.C);
        }

        internal static FatLine FromCurvePerpendicular<TPoint>(Span<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        {
            var end = curve.End;
            if (curve.Start.IsNearTo(curve.End, 1e-7d)) end = curve.Start + (curve.Control2 - curve.Control1);
            var midpoint = curve.Start + (end - curve.Start) * 0.5d;
            var offset = midpoint - curve.Start;
            var target = midpoint + TPoint.FromComponents([offset.Y, offset.X]);
            var line = Coefficients(midpoint, target);
            var d1 = line.A * curve.Start.X + line.B * curve.Start.Y + line.C;
            var d2 = line.A * curve.Control1.X + line.B * curve.Control1.Y + line.C;
            var d3 = line.A * curve.Control2.X + line.B * curve.Control2.Y + line.C;
            var d4 = line.A * end.X + line.B * end.Y + line.C;
            return new(RustFloatMath.Min(RustFloatMath.Min(d1, d2), RustFloatMath.Min(d3, d4)), RustFloatMath.Max(RustFloatMath.Max(d1, d2), RustFloatMath.Max(d3, d4)), line.A, line.B, line.C);
        }

        internal (double Min, double Max)? ClipT<TPoint>(Span<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        {
            var distancePoints = new[]
            {
                new Coord2(Distance(curve.Start), 0d), new Coord2(Distance(curve.Control1), 1d / 3d),
                new Coord2(Distance(curve.Control2), 2d / 3d), new Coord2(Distance(curve.End), 1d)
            };
            var hull = ConvexHull(distancePoints);
            var t1 = double.MaxValue;
            var t2 = double.MinValue;
            for (var index = 0; index < hull.Length; index++)
            {
                var p1 = hull[index];
                var p2 = hull[(index + 1) % hull.Length];
                var (atMin, atMax) = SolveLineY(DMin, DMax, p1, p2);
                Include(atMin, ref t1, ref t2);
                Include(atMax, ref t1, ref t2);
                if (p1.X >= DMin && p1.X <= DMax) { t1 = RustFloatMath.Min(t1, p1.Y); t2 = RustFloatMath.Max(t2, p1.Y); }
                if (p2.X >= DMin && p2.X <= DMax) { t1 = RustFloatMath.Min(t1, p2.Y); t2 = RustFloatMath.Max(t2, p2.Y); }
            }

            if (t1 > t2)
            {
                if (t1 == double.MaxValue)
                {
                    if (t2 != double.MinValue) return (0d, t2);
                    var hullMin = hull.Select(point => point.X).Aggregate(double.PositiveInfinity, RustFloatMath.Min);
                    var hullMax = hull.Select(point => point.X).Aggregate(double.NegativeInfinity, RustFloatMath.Max);
                    return DMin > hullMax || DMax < hullMin ? null : (0d, 1d);
                }
                return (t1, 1d);
            }
            if (t1 < 0d)
            {
                if (t2 < 0d) return null;
                return t2 > 1d ? (0d, 1d) : (0d, t2);
            }
            if (t1 > 1d) return null;
            return (t1, t2);
        }

        private static void Include(double? value, ref double t1, ref double t2)
        {
            if (value is >= 0d and <= 1d) { t1 = RustFloatMath.Min(t1, value.Value); t2 = RustFloatMath.Max(t2, value.Value); }
        }

        private static (double? AtMin, double? AtMax) SolveLineY(double x1, double x2, Coord2 p1, Coord2 p2)
        {
            var minX = RustFloatMath.Min(p1.X, p2.X);
            var maxX = RustFloatMath.Max(p1.X, p2.X);
            var slope = (p2.Y - p1.Y) / (p2.X - p1.X);
            var intercept = p1.Y - slope * p1.X;
            double? y1 = x1 >= minX && x1 <= maxX ? RoundY(slope * x1 + intercept) : null;
            double? y2 = x2 >= minX && x2 <= maxX ? RoundY(slope * x2 + intercept) : null;
            return (y1, y2);
        }

        private static double RoundY(double y)
            => y < 0.00001d && y > -0.001d ? 0d : y > 0.99999d && y < 1.001d ? 1d : y;

        internal static Coord2[] ConvexHull(Coord2[] points)
        {
            var start = points[0];
            var cp1 = points[1];
            var cp2 = points[2];
            var end = points[3];
            var slope = end.X - start.X;
            var intercept = start.X;
            var dx1 = cp1.X - (slope * (1d / 3d) + intercept);
            var dx2 = cp2.X - (slope * (2d / 3d) + intercept);
            if (dx1 * dx2 >= 0d)
            {
                var ratio = dx1 / dx2;
                if (ratio >= 2d) return [start, cp1, end];
                if (ratio <= 0.5d) return [start, cp2, end];
                return [start, cp1, cp2, end];
            }
            return [start, cp1, end, cp2];
        }

        private static (double A, double B, double C) Coefficients<TPoint>(TPoint start, TPoint end) where TPoint : struct, IVectorCoordinate2D<TPoint>
        {
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            if (dx == 0d && dy == 0d) return (0d, 0d, 0d);

            // Match roots' line_coefficients_2d operation order: form an
            // unnormalized equation using the dominant axis, then normalize
            // all three coefficients. Besides being mathematically equivalent
            // to direct perpendicular normalization, the order matters for
            // near-tangent clipping and degenerate endpoint cases.
            double a, b, c;
            if (Math.Abs(dx) > Math.Abs(dy))
            {
                a = dy / dx;
                b = -1d;
                c = -(a * start.X + b * start.Y);
                if (dx > 0d) { a = -a; b = -b; c = -c; }
            }
            else
            {
                a = -1d;
                b = dx / dy;
                c = -(a * start.X + b * start.Y);
                if (dy > 0d) { a = -a; b = -b; c = -c; }
            }

            var length = Math.Sqrt(a * a + b * b);
            return (a / length, b / length, c / length);
        }
    }

    internal static IReadOnlyList<(double FirstT, double SecondT)> Intersections<TPoint>(
        TPoint start1, TPoint control11, TPoint control12, TPoint end1,
        TPoint start2, TPoint control21, TPoint control22, TPoint end2,
        double accuracy, bool use080Behavior)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = new Span<TPoint>(start1, control11, control12, end1, 0d, 1d, 1d);
        var second = new Span<TPoint>(start2, control21, control22, end2, 0d, 1d, 1d);
        return IntersectionsInner(first, second, accuracy, accuracy * accuracy, use080Behavior, 0);
    }

    private static IReadOnlyList<(double FirstT, double SecondT)> IntersectionsInner<TPoint>(Span<TPoint> first, Span<TPoint> second, double accuracy, double accuracySquared, bool use080Behavior, int depth)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (depth > MaximumSubdivisionDepth) return [];
        var overlap = use080Behavior
            ? BezierOverlap.Find(first.Start, (first.Control1, first.Control2), first.End,
                second.Start, (second.Control1, second.Control2), second.End,
                point => BezierPointSolver.SolveCurveForT(first.Start, first.Control1, first.Control2, first.End,
                    point, first.PointAtPos, 0.05d, use031Behavior: false),
                point => BezierPointSolver.SolveCurveForT(second.Start, second.Control1, second.Control2, second.End,
                    point, second.PointAtPos, 0.05d, use031Behavior: false),
                use080Behavior: true,
                (t1, t2) => SectionControls(first, t1, t2),
                (t1, t2) => SectionControls(second, t1, t2),
                first.PointAtPos)
            : BezierOverlap.Find(first.Start, (first.Control1, first.Control2), first.End,
                second.Start, (second.Control1, second.Control2), second.End, use080Behavior: false);
        if (overlap is { } overlapping)
        {
            var f1 = first.TForT(overlapping.First.Start);
            var f2 = first.TForT(overlapping.First.End);
            var s1 = second.TForT(overlapping.Second.Start);
            var s2 = second.TForT(overlapping.Second.End);
            return f1 == f2 || s1 == s2 ? [(f1, s1)] : [(f1, s1), (f2, s2)];
        }

        var firstLastLength = first.HullLengthSquared;
        var secondLastLength = second.HullLengthSquared;
        if (firstLastLength == 0d || secondLastLength == 0d) return [];
        while (true)
        {
            double secondLength;
            if (secondLastLength > accuracySquared)
            {
                var clip = Clip(second, first);
                if (clip.Kind == ClipKind.None) return [];
                if (clip.Kind == ClipKind.Linear)
                {
                    return IntersectionsWithLinear(first, second, accuracy, use080Behavior, linearIsFirst: true);
                }
                second = second.Subsection(clip.Min, clip.Max);
                secondLength = second.HullLengthSquared;
            }
            else secondLength = secondLastLength;

            double firstLength;
            if (firstLastLength > accuracySquared)
            {
                var clip = Clip(first, second);
                if (clip.Kind == ClipKind.None) return [];
                if (clip.Kind == ClipKind.Linear)
                {
                    return IntersectionsWithLinear(second, first, accuracy, use080Behavior, linearIsFirst: false);
                }
                first = first.Subsection(clip.Min, clip.Max);
                firstLength = first.HullLengthSquared;
            }
            else firstLength = firstLastLength;

            if (firstLength <= accuracySquared && secondLength <= accuracySquared)
            {
                if (!first.FastBoundsOverlap(second)) return [];
                return [((first.TMin + first.OriginalTMax) * 0.5d, (second.TMin + second.OriginalTMax) * 0.5d)];
            }

            if (firstLength >= firstLastLength * 0.8d && secondLength >= secondLastLength * 0.8d)
            {
                if (firstLength / firstLastLength > secondLength / secondLastLength)
                {
                    var left = IntersectionsInner(first.Subsection(0d, 0.5d), second, accuracy, accuracySquared, use080Behavior, depth + 1);
                    var right = IntersectionsInner(first.Subsection(0.5d, 1d), second, accuracy, accuracySquared, use080Behavior, depth + 1);
                    return Join(first, left, right, accuracySquared, use080Behavior);
                }
                else
                {
                    var left = IntersectionsInner(first, second.Subsection(0d, 0.5d), accuracy, accuracySquared, use080Behavior, depth + 1);
                    var right = IntersectionsInner(first, second.Subsection(0.5d, 1d), accuracy, accuracySquared, use080Behavior, depth + 1);
                    return Join(first, left, right, accuracySquared, use080Behavior);
                }
            }

            firstLastLength = firstLength;
            secondLastLength = secondLength;
        }
    }

    private enum ClipKind { None, Some, Linear }
    private readonly record struct ClipResult(ClipKind Kind, double Min = 0d, double Max = 0d);

    private static ClipResult Clip<TPoint>(Span<TPoint> clip, Span<TPoint> against) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var fat = FatLine.FromCurve(against);
        var result = fat.ClipT(clip);
        if (fat.IsFlat) return new(ClipKind.Linear);
        if (result is not { } primary) return new(ClipKind.None);
        var perpendicular = FatLine.FromCurvePerpendicular(against).ClipT(clip);
        if (perpendicular is not { } other) return new(ClipKind.None);
        var chosen = primary.Max - primary.Min < other.Max - other.Min ? primary : other;
        if (chosen.Min == chosen.Max) chosen = (Math.Max(chosen.Min - 0.005d, 0d), Math.Min(chosen.Max + 0.005d, 1d));
        return new(ClipKind.Some, chosen.Min, chosen.Max);
    }

    private static (TPoint Control1, TPoint Control2) SectionControls<TPoint>(Span<TPoint> curve, double t1, double t2)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (t2 < t1)
        {
            var controls = curve.Subsection(t2, t1);
            return (controls.Control2, controls.Control1);
        }
        var section = curve.Subsection(t1, t2);
        return (section.Control1, section.Control2);
    }

    private static IReadOnlyList<(double FirstT, double SecondT)> IntersectionsWithLinear<TPoint>(Span<TPoint> linear, Span<TPoint> curved, double accuracy, bool use080Behavior, bool linearIsFirst)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var hits = BezierLineIntersection.IntersectsRay(curved.Start, curved.Control1, curved.Control2, curved.End,
            linear.Start, linear.End, use080Behavior ? SmallDistance : 1e-8d, useRoots008: use080Behavior);
        var results = new List<(double FirstT, double SecondT)>();
        Func<double, TPoint> pointAt = use080Behavior
            ? linear.PointAtPos
            : t => CubicBezierCore.Basis(t, linear.Start, linear.Control1, linear.Control2, linear.End);
        foreach (var hit in hits)
        {
            var tLinear = BezierPointSolver.SolveCurveForT(linear.Start, linear.Control1, linear.Control2, linear.End,
                hit.Point, pointAt,
                use080Behavior ? accuracy : 0.05d, !use080Behavior);
            if (tLinear is { } localLinear)
                results.Add(linearIsFirst
                    ? (linear.TForT(localLinear), curved.TForT(hit.CurveT))
                    : (curved.TForT(hit.CurveT), linear.TForT(localLinear)));
        }

        if (use080Behavior && results.Count == 0 && hits.Count > 0 && linear.Start.IsNearTo(linear.End, 0.1d))
        {
            var midpoint = pointAt(0.5d);
            foreach (var hit in hits)
                if (hit.Point.IsNearTo(midpoint, CloseEnough))
                    results.Add(linearIsFirst
                        ? (linear.TForT(0.5d), curved.TForT(hit.CurveT))
                        : (curved.TForT(hit.CurveT), linear.TForT(0.5d)));
        }
        return results;
    }

    private static IReadOnlyList<(double FirstT, double SecondT)> Join<TPoint>(Span<TPoint> curve, IReadOnlyList<(double FirstT, double SecondT)> left, IReadOnlyList<(double FirstT, double SecondT)> right, double accuracySquared, bool use080Behavior)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (left.Count == 0) return right;
        if (right.Count == 0) return left;
        var leftT = curve.SectionTForOriginalT(left[^1].FirstT);
        var rightT = curve.SectionTForOriginalT(right[0].FirstT);
        var same = Math.Abs(rightT - leftT) < 0.1d;
        if (same)
        {
            var p1 = use080Behavior
                ? curve.PointAtPos(leftT)
                : CubicBezierCore.Basis(leftT, curve.Start, curve.Control1, curve.Control2, curve.End);
            var p2 = use080Behavior
                ? curve.PointAtPos(rightT)
                : CubicBezierCore.Basis(rightT, curve.Start, curve.Control1, curve.Control2, curve.End);
            var delta = p2 - p1;
            same = delta.Dot(delta) <= accuracySquared * 2d;
        }
        return same ? left.Concat(right.Skip(1)).ToArray() : left.Concat(right).ToArray();
    }
}
