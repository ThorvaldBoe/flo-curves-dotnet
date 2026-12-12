using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class BezierOverlap
{
    private const double SmallDistance = 0.001d;
    private const double SmallTDistance = 0.000001d;

    internal static ((double Start, double End) First, (double Start, double End) Second)? Find<TPoint>(
        TPoint start1, (TPoint Control1, TPoint Control2) controls1, TPoint end1,
        TPoint start2, (TPoint Control1, TPoint Control2) controls2, TPoint end2,
        bool use080Behavior)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Find(start1, controls1, end1, start2, controls2, end2,
            point => Solve(start1, controls1, end1, point, use080Behavior),
            point => Solve(start2, controls2, end2, point, use080Behavior), use080Behavior);

    internal static ((double Start, double End) First, (double Start, double End) Second)? Find<TPoint>(
        TPoint start1, (TPoint Control1, TPoint Control2) controls1, TPoint end1,
        TPoint start2, (TPoint Control1, TPoint Control2) controls2, TPoint end2,
        Func<TPoint, double?> solveCurve1, Func<TPoint, double?> solveCurve2,
        bool use080Behavior,
        Func<double, double, (TPoint Control1, TPoint Control2)>? sectionCurve1 = null,
        Func<double, double, (TPoint Control1, TPoint Control2)>? sectionCurve2 = null,
        Func<double, TPoint>? evaluateCurve1 = null)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var t2Start = 0d;
        var t2End = 1d;
        var endpointsOverlapOnly = false;
        double t1Start;

        var t2StartPoint = start2;
        var t2EndPoint = end2;
        var t = solveCurve1(t2StartPoint);
        if (t is { } foundStart)
        {
            t1Start = foundStart;
        }
        else if ((t = solveCurve2(start1)) is { } foundOnSecond)
        {
            t2Start = foundOnSecond;
            t1Start = 0d;
        }
        else if (use080Behavior
            && (solveCurve1(t2EndPoint) is { } firstEnd
                && solveCurve2(end1) is { } secondEnd))
        {
            t2Start = 1d;
            t2End = secondEnd;
            t1Start = firstEnd;
            endpointsOverlapOnly = true;
        }
        else
        {
            return null;
        }

        double t1End;
        if (endpointsOverlapOnly)
        {
            t1End = 1d;
        }
        else if ((t = solveCurve1(t2EndPoint)) is { } endOnFirst)
        {
            t1End = endOnFirst;
        }
        else if ((t = solveCurve2(end1)) is { } endOnSecond)
        {
            if (use080Behavior && t1Start > 0.9d && start2.IsNearTo(end1, SmallDistance))
            {
                if ((t = solveCurve2(start1)) is { } firstOnSecond)
                {
                    t2End = firstOnSecond;
                    t1End = 0d;
                }
                else return null;
            }
            else
            {
                t2End = endOnSecond;
                t1End = 1d;
            }
        }
        else if (use080Behavior && (t = solveCurve2(start1)) is { } startOnSecond)
        {
            t2End = startOnSecond;
            t1End = 0d;
        }
        else
        {
            return null;
        }

        if (Math.Abs(t1Start - t1End) < SmallTDistance || Math.Abs(t2Start - t2End) < SmallTDistance)
            return null;

        if (use080Behavior && Math.Abs(t1Start - t1End) < 0.01d
            && (t1Start <= 0d || t1Start >= 1d || t1End <= 0d || t1End >= 1d))
        {
            var firstStartPoint = evaluateCurve1?.Invoke(t1Start) ?? EvaluateSection(start1, controls1, end1, t1Start);
            var firstEndPoint = evaluateCurve1?.Invoke(t1End) ?? EvaluateSection(start1, controls1, end1, t1End);
            if (firstStartPoint.IsNearTo(firstEndPoint, SmallDistance)) return null;
        }

        var line = NormalizedLine(start1, end1);
        if (IsCollinear(controls1.Control1, line) && IsCollinear(controls1.Control2, line)
            && IsCollinear(start2, line) && IsCollinear(end2, line)
            && IsCollinear(controls2.Control1, line) && IsCollinear(controls2.Control2, line))
            return ((t1Start, t1End), (t2Start, t2End));

        var firstSectionControls = sectionCurve1 is null
            ? SectionControls(start1, controls1, end1, t1Start, t1End)
            : sectionCurve1(t1Start, t1End);
        var secondSectionControls = t2Start != 0d || t2End != 1d
            ? sectionCurve2 is null ? SectionControls(start2, controls2, end2, t2Start, t2End) : sectionCurve2(t2Start, t2End)
            : controls2;
        return firstSectionControls.Control1.IsNearTo(secondSectionControls.Control1, SmallDistance)
            && firstSectionControls.Control2.IsNearTo(secondSectionControls.Control2, SmallDistance)
            ? ((t1Start, t1End), (t2Start, t2End))
            : null;
    }

    private static double? Solve<TPoint>(TPoint start, (TPoint Control1, TPoint Control2) controls, TPoint end, TPoint point, bool use080Behavior)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierPointSolver.SolveCurveForT(start, controls.Control1, controls.Control2, end, point,
            t => CubicBezierCore.Basis(t, start, controls.Control1, controls.Control2, end), 0.05d, !use080Behavior);

    private static TPoint EvaluateSection<TPoint>(TPoint start, (TPoint Control1, TPoint Control2) controls, TPoint end, double t)
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierCore.Basis(t, start, controls.Control1, controls.Control2, end);

    private static (TPoint Control1, TPoint Control2) SectionControls<TPoint>(TPoint start, (TPoint Control1, TPoint Control2) controls, TPoint end, double t1, double t2)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (t2 < t1)
        {
            var swapped = SectionControls(start, controls, end, t2, t1);
            return (swapped.Control2, swapped.Control1);
        }
        var right = CubicBezierCore.Subdivide4(t1, start, controls.Control1, controls.Control2, end).Right;
        var relativeEnd = (t2 - t1) / (1d - t1);
        var section = CubicBezierCore.Subdivide4(relativeEnd, right.Start, right.Control1, right.Control2, right.End).Left;
        return (section.Control1, section.Control2);
    }

    private static (double A, double B, double C) NormalizedLine<TPoint>(TPoint start, TPoint end)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        var a = dy / length;
        var b = -dx / length;
        return (a, b, -a * start.X - b * start.Y);
    }

    private static bool IsCollinear<TPoint>(TPoint point, (double A, double B, double C) line)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => Math.Abs(line.A * point.X + line.B * point.Y + line.C) < SmallDistance;
}
