using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class BezierPathRayCollisions
{
    private const double SmallDistance = 0.001d;
    private const double CloseDistance = 0.01d;

    internal readonly record struct Segment<TPoint>(TPoint Start, TPoint Control1, TPoint Control2, TPoint End)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;

    internal readonly record struct Hit<TPoint>(int SegmentIndex, double CurveT, double LineT, TPoint Position)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;

    internal static IReadOnlyList<Hit<TPoint>> Find<TPoint>(
        IReadOnlyList<Segment<TPoint>> segments,
        TPoint rayStart,
        TPoint rayEnd,
        Func<int, IReadOnlyList<(double CurveT, double LineT, TPoint Point)>> findIntersections,
        Func<int, double, TPoint> tangentAt,
        bool useTotalLineTOrdering)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var count = segments.Count;
        if (count == 0) return Array.Empty<Hit<TPoint>>();

        var a = rayEnd.Y - rayStart.Y;
        var b = rayStart.X - rayEnd.X;
        var c = rayStart.X * (rayStart.Y - rayEnd.Y) + rayStart.Y * (rayEnd.X - rayStart.X);
        var coefficientMagnitude = Math.Sqrt(a * a + b * b);
        if (coefficientMagnitude != 0d) (a, b, c) = (a / coefficientMagnitude, b / coefficientMagnitude, c / coefficientMagnitude);
        double Side(TPoint point) => a * point.X + b * point.Y + c;
        bool IsCollinear(Segment<TPoint> curve)
            => Math.Abs(Side(curve.Start)) < SmallDistance
                && Math.Abs(Side(curve.Control1)) < SmallDistance
                && Math.Abs(Side(curve.Control2)) < SmallDistance
                && Math.Abs(Side(curve.End)) < SmallDistance;

        var collinear = new bool[count];
        var rawBySegment = new List<(double CurveT, double LineT, TPoint Point)>[count];
        var raw = new List<Hit<TPoint>>();
        for (var index = 0; index < count; index++)
        {
            var curve = segments[index];
            collinear[index] = IsCollinear(curve);
            rawBySegment[index] = new();
            if (collinear[index]) continue;

            var sideSum = RustFloatMath.Signum(Side(curve.Start)) + RustFloatMath.Signum(Side(curve.Control1))
                + RustFloatMath.Signum(Side(curve.Control2)) + RustFloatMath.Signum(Side(curve.End));
            if (sideSum < -3.99d || sideSum > 3.99d) continue;

            var hits = findIntersections(index);
            rawBySegment[index].AddRange(hits);
            raw.AddRange(hits.Select(hit => new Hit<TPoint>(index, hit.CurveT, hit.LineT, hit.Point)));
        }

        var collinearHits = new List<Hit<TPoint>>();
        for (var runStart = 0; runStart < count; runStart++)
        {
            if (!collinear[runStart] || collinear[Previous(runStart, count)]) continue;
            var runEnd = runStart;
            while (collinear[Next(runEnd, count)] && Next(runEnd, count) != runStart)
                runEnd = Next(runEnd, count);

            var incomingIndex = Previous(runStart, count);
            var leavingIndex = Next(runEnd, count);
            if (leavingIndex == runStart) continue;
            var incomingSide = Side(segments[incomingIndex].Control2);
            var leavingSide = Side(segments[leavingIndex].Control1);
            if (RustFloatMath.Signum(incomingSide) == RustFloatMath.Signum(leavingSide)) continue;

            var point = segments[leavingIndex].Start;
            var lineT = LineParameter(rayStart, rayEnd, point, a, b);
            collinearHits.Add(new(leavingIndex, 0d, lineT, point));
        }

        var candidates = new List<Hit<TPoint>>(collinearHits);
        foreach (var hit in raw)
        {
            var index = hit.SegmentIndex;
            var endIndex = Next(index, count);
            var atStart = hit.CurveT <= 0.1d && hit.Position.DistanceTo(segments[index].Start) <= SmallDistance;
            var atEnd = !atStart && hit.CurveT >= 0.9d && hit.Position.DistanceTo(segments[index].End) <= SmallDistance;

            if (hit.CurveT > 0.9d && hit.Position.DistanceTo(segments[index].End) <= CloseDistance && collinear[endIndex]) continue;
            if (hit.CurveT < 0.1d && hit.Position.DistanceTo(segments[index].Start) <= CloseDistance && collinear[Previous(index, count)]) continue;

            if (atStart || atEnd)
            {
                var previousIndex = atStart ? Previous(index, count) : index;
                var followingIndex = atStart ? index : Next(index, count);
                var previousSide = Side(segments[previousIndex].Control2);
                var followingSide = Side(segments[followingIndex].Control1);
                var glancing = SignWithTolerance(previousSide) == SignWithTolerance(followingSide);

                if (glancing)
                {
                    var otherIndex = atStart ? previousIndex : followingIndex;
                    var otherIsAtVertex = rawBySegment[otherIndex].Any(other =>
                        atStart
                            ? other.CurveT >= 0.9d && other.Point.DistanceTo(segments[previousIndex].End) <= SmallDistance
                            : other.CurveT <= 0.1d && other.Point.DistanceTo(segments[followingIndex].Start) <= SmallDistance);
                    if (otherIsAtVertex) continue;
                    candidates.Add(hit);
                }
                else
                {
                    candidates.Add(new(followingIndex, 0d, hit.LineT, hit.Position));
                }
            }
            else
            {
                candidates.Add(hit);
            }
        }

        var rayDirection = (rayEnd - rayStart).ToUnitVector();
        var filtered = new List<Hit<TPoint>>();
        var visitedStarts = new HashSet<int>();
        foreach (var candidate in candidates)
        {
            if (candidate.CurveT == 0d && !visitedStarts.Add(candidate.SegmentIndex)) continue;
            var tangent = tangentAt(candidate.SegmentIndex, candidate.CurveT).ToUnitVector();
            var tangentDot = FloCurves.CoordinateOperations.Dot(rayDirection, tangent);
            var tangentDifference = Math.Abs(tangentDot) - 1d;
            if (tangentDifference > -1e-8d && tangentDifference < 1e-8d) continue;
            filtered.Add(candidate);
        }

        var comparer = Comparer<Hit<TPoint>>.Create((first, second) =>
        {
            var dx = first.Position.X - second.Position.X;
            var dy = first.Position.Y - second.Position.Y;
            if (Math.Abs(dx) > SmallDistance || Math.Abs(dy) > SmallDistance
                || !EdgesOverlap(segments, first.SegmentIndex, second.SegmentIndex))
                return CompareLineT(first.LineT, second.LineT, useTotalLineTOrdering);

            // For a simple path, edge_idx is always zero. Once reversed duplicate
            // edges have been confirmed to overlap, Rust orders by their start index.
            return first.SegmentIndex.CompareTo(second.SegmentIndex);
        });
        return filtered.OrderBy(hit => hit, comparer).ToArray();
    }

    private static int CompareLineT(double first, double second, bool useTotalOrdering)
        => useTotalOrdering
            ? RustFloatMath.TotalCompare(first, second)
            : RustFloatMath.PartialCompareOrEqual(first, second);

    private static bool EdgesOverlap<TPoint>(IReadOnlyList<Segment<TPoint>> segments, int firstIndex, int secondIndex)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var count = segments.Count;
        if (count == 0) return false;
        var firstEnd = (firstIndex + 1) % count;
        var secondEnd = (secondIndex + 1) % count;

        if (firstIndex == secondIndex && firstEnd == secondEnd)
            return ControlPointsOverlap(segments[firstIndex], segments[secondIndex], reverseSecond: false);
        if (firstIndex == secondEnd && firstEnd == secondIndex)
            return ControlPointsOverlap(segments[firstIndex], segments[secondIndex], reverseSecond: true);
        return false;
    }

    private static bool ControlPointsOverlap<TPoint>(Segment<TPoint> first, Segment<TPoint> second, bool reverseSecond)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var secondControl1 = reverseSecond ? second.Control2 : second.Control1;
        var secondControl2 = reverseSecond ? second.Control1 : second.Control2;
        var control1Delta = first.Control1 - secondControl1;
        var control2Delta = first.Control2 - secondControl2;
        var smallDistanceSquared = SmallDistance * SmallDistance;
        if (FloCurves.CoordinateOperations.Dot(control1Delta, control1Delta) <= smallDistanceSquared
            && FloCurves.CoordinateOperations.Dot(control2Delta, control2Delta) <= smallDistanceSquared)
            return true;

        // The Rust source also treats two straight, collinear curves sharing endpoints
        // as overlapping even when their control points use different parameterizations.
        var line = FloCurves.V0_3_1.Line.LineOperations.Coefficients(first.Start, reverseSecond ? second.Start : second.End);
        var firstControl1Distance = line.A * first.Control1.X + line.B * first.Control1.Y + line.C;
        var firstControl2Distance = line.A * first.Control2.X + line.B * first.Control2.Y + line.C;
        var secondControl1Distance = line.A * secondControl1.X + line.B * secondControl1.Y + line.C;
        var secondControl2Distance = line.A * secondControl2.X + line.B * secondControl2.Y + line.C;
        return firstControl1Distance <= SmallDistance
            && secondControl1Distance <= SmallDistance
            && firstControl2Distance <= SmallDistance
            && secondControl2Distance < SmallDistance;
    }

    private static int Previous(int index, int count) => (index + count - 1) % count;
    private static int Next(int index, int count) => (index + 1) % count;

    private static double SignWithTolerance(double value)
        => Math.Abs(value) < SmallDistance ? 0d : RustFloatMath.Signum(value);

    private static double LineParameter<TPoint>(TPoint start, TPoint end, TPoint point, double a, double b)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Math.Abs(b) > Math.Abs(a)
            ? (point.X - start.X) / (end.X - start.X)
            : (point.Y - start.Y) / (end.Y - start.Y);
}
