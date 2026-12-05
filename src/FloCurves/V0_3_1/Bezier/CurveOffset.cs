using FloCurves.Geometry;
using FloCurves.V0_3_1.Line;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Approximates offsets using the feature-split algorithm from flo_curves 0.3.1.</summary>
public static class CurveOffset
{
    public static IReadOnlyList<Curve<TPoint>> Offset<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset)
        where TPoint : ICoordinate2D<TPoint>
    {
        var sections = FeatureSpans(curve)
            .Where(span => span.Start != span.End)
            .Select(span => new CurveSection<TPoint>(curve, span.Start, span.End))
            .ToList();

        while (true)
        {
            if (sections.Count >= 50) throw new InvalidOperationException("The source offset algorithm exceeded its 50-section safety limit.");
            var allSafe = true;
            for (var index = 0; index < sections.Count; index++)
            {
                if (IsSafe(sections[index])) continue;
                allSafe = false;
                var left = sections[index].Subsection(0d, 0.5d);
                var right = sections[index].Subsection(0.5d, 1d);
                sections[index] = left;
                sections.Insert(index + 1, right);
                index++;
            }
            if (allSafe) break;
        }

        var offsetDistance = finalOffset - initialOffset;
        return sections.Select(section =>
        {
            var (t1, t2) = section.OriginalCurveTValues();
            var offset1 = t1 * offsetDistance + initialOffset;
            var offset2 = t2 * offsetDistance + initialOffset;
            return SimpleOffset(section, offset1, offset2);
        }).ToArray();
    }

    private static IReadOnlyList<(double Start, double End)> FeatureSpans<TPoint>(Curve<TPoint> curve)
        where TPoint : ICoordinate2D<TPoint>
    {
        var features = CurveCharacteristics.Features(curve, 0.01d);
        static double ClampFeature(double t) => t > 0.9999d ? 1d : t < 0.0001d ? 0d : t;
        if (features.Kind is CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop)
        {
            var first = ClampFeature(features.FirstT);
            var second = ClampFeature(features.SecondT);
            // Retain the 0.3.1 span ordering exactly; this baseline uses firstT for its final split span.
            return second > first ? [(0d, first), (first, second), (first, 1d)]
                : [(0d, second), (second, first), (second, 1d)];
        }
        if (features.Kind == CurveFeatureKind.SingleInflectionPoint
            && features.FirstT > 0.0001d && features.FirstT < 0.9999d)
            return [(0d, features.FirstT), (features.FirstT, 1d)];
        return [(0d, 1d)];
    }

    private static bool IsSafe<TPoint>(CurveSection<TPoint> section) where TPoint : ICoordinate2D<TPoint>
    {
        var curve = section.ToCurve();
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var controls = curve.ControlPoints;
        var (a, b, c) = LineOperations.UnnormalizedCoefficients(start, end);
        var firstSide = Math.Sign(a * controls.Control1.X + b * controls.Control1.Y + c);
        var secondSide = Math.Sign(a * controls.Control2.X + b * controls.Control2.Y + c);
        if (firstSide != secondSide) return false;

        var polygonCenter = (start + controls.Control1 + controls.Control2 + end) * 0.25d;
        var maximumDistance = Math.Max(start.DistanceTo(end) * 0.1d, 5d);
        return curve.PointAtPos(0.5d).IsNearTo(polygonCenter, maximumDistance);
    }

    private static Curve<TPoint> SimpleOffset<TPoint>(CurveSection<TPoint> section, double initialOffset, double finalOffset)
        where TPoint : ICoordinate2D<TPoint>
    {
        var curve = section.ToCurve();
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var (control1, control2) = curve.ControlPoints;
        var startNormal = curve.NormalAtPos(0d).ToUnitVector();
        var endNormal = curve.NormalAtPos(1d).ToUnitVector();

        Curve<TPoint> offsetCurve;
        if (LineOperations.TryLineIntersection(start, start + startNormal, end, end + endNormal, out var intersection))
        {
            var newStart = start + startNormal * initialOffset;
            var newEnd = end + endNormal * finalOffset;
            var startScale = intersection.DistanceTo(newStart) / intersection.DistanceTo(start);
            var endScale = intersection.DistanceTo(newEnd) / intersection.DistanceTo(end);
            var newControl1 = (control1 - intersection) * startScale + intersection;
            var newControl2 = (control2 - intersection) * endScale + intersection;
            offsetCurve = Curve<TPoint>.FromPoints(newStart, (newControl1, newControl2), newEnd);
        }
        else
        {
            offsetCurve = Curve<TPoint>.FromPoints(start + startNormal * initialOffset,
                (control1 + startNormal * initialOffset, control2 + endNormal * finalOffset),
                end + endNormal * finalOffset);
        }

        var midOffset = (initialOffset + finalOffset) * 0.5d;
        var midNormal = curve.NormalAtPos(0.5d).ToUnitVector();
        var target = curve.PointAtPos(0.5d) + midNormal * midOffset;
        return CurveDeformation.MovePoint(offsetCurve, 0.5d, target - offsetCurve.PointAtPos(0.5d));
    }
}
