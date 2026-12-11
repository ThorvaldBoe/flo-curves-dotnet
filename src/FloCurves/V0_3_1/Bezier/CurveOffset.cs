using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Line;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Approximates offset curves for the 0.3.1 algorithm family.</summary>
public static partial class CurveOffset
{
    /// <summary>Offsets a curve by a constant or linearly varying normal distance.</summary>
    /// <exception cref="ArgumentException">The curve contains a non-finite coordinate.</exception>
    public static IReadOnlyList<Curve<TPoint>> Offset<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetCore<Curve<TPoint>, TPoint>(curve, initialOffset, finalOffset);

    internal static IReadOnlyList<TCurve> OffsetCore<TCurve, TPoint>(TCurve curve, double initialOffset, double finalOffset)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var controls = curve.ControlPoints;
        if (!HasFiniteCoordinates(curve.StartPoint)
            || !HasFiniteCoordinates(controls.Control1)
            || !HasFiniteCoordinates(controls.Control2)
            || !HasFiniteCoordinates(curve.EndPoint))
            throw new ArgumentException("The curve must have finite coordinates.", nameof(curve));

        var sections = LegacyOffsetFeatureSpans<TCurve, TPoint>(curve)
            .Where(span => span.Start != span.End)
            .Select(span => curve.Section(span.Start, span.End))
            .ToList();

        while (true)
        {
            var allSafe = true;
            for (var index = 0; index < sections.Count; index++)
            {
                if (IsSafeCurve<CurveSection<TCurve, TPoint>, TPoint>(sections[index])) continue;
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
        var result = new List<TCurve>(sections.Count);
        foreach (var section in sections)
        {
            var (t1, t2) = section.OriginalCurveTValues();
            var offset1 = t1 * offsetDistance + initialOffset;
            var offset2 = t2 * offsetDistance + initialOffset;
            result.Add(SimpleOffset<CurveSection<TCurve, TPoint>, TCurve, TPoint>(section, offset1, offset2));
        }
        return result;
    }

    private static bool HasFiniteCoordinates<TPoint>(TPoint point)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => double.IsFinite(point.X) && double.IsFinite(point.Y);

    private static IReadOnlyList<(double Start, double End)> LegacyOffsetFeatureSpans<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var features = CurveCharacteristics.Features<TCurve, TPoint>(curve, 0.01d);
        static double ClampFeature(double t) => t > 0.9999d ? 1d : t < 0.0001d ? 0d : t;
        return features.Kind switch
        {
            CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop =>
                LegacyOrderedOffsetSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.SingleInflectionPoint when features.FirstT > 0.0001d && features.FirstT < 0.9999d
                => [(0d, features.FirstT), (features.FirstT, 1d)],
            _ => [(0d, 1d)]
        };
    }

    private static IReadOnlyList<(double Start, double End)> LegacyOrderedOffsetSpans(double first, double second)
        => second > first ? [(0d, first), (first, second), (first, 1d)]
            : [(0d, second), (second, first), (second, 1d)];

    private static bool IsSafeCurve<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var coefficients = LineOperations.UnnormalizedCoefficients(curve.StartPoint, curve.EndPoint);
        var controls = curve.ControlPoints;
        var side1 = RustFloatMath.Signum(coefficients.A * controls.Control1.X
            + coefficients.B * controls.Control1.Y + coefficients.C);
        var side2 = RustFloatMath.Signum(coefficients.A * controls.Control2.X
            + coefficients.B * controls.Control2.Y + coefficients.C);
        if (side1 != side2) return false;

        var polygonMidpoint = (curve.StartPoint + controls.Control1 + controls.Control2 + curve.EndPoint) * 0.25d;
        var maximumMidpointDistance = RustFloatMath.Max(curve.StartPoint.DistanceTo(curve.EndPoint) * 0.1d, 5d);
        return curve.PointAtPos(0.5d).IsNearTo(polygonMidpoint, maximumMidpointDistance);
    }

    private static TCurveOut SimpleOffset<TCurveIn, TCurveOut, TPoint>(
        TCurveIn curve, double initialOffset, double finalOffset)
        where TCurveIn : IBezierCurve<TCurveIn, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var (control1, control2) = curve.ControlPoints;
        var startNormal = CurveGeometryExtensions.NormalAtPos<TCurveIn, TPoint>(curve, 0d).ToUnitVector();
        var endNormal = CurveGeometryExtensions.NormalAtPos<TCurveIn, TPoint>(curve, 1d).ToUnitVector();
        var hasIntersection = LineOperations.TryLineIntersection(start, start + startNormal,
            end, end + endNormal, out var intersection);

        TCurveOut offsetCurve;
        if (hasIntersection)
        {
            var newStart = start + startNormal * initialOffset;
            var newEnd = end + endNormal * finalOffset;
            var startScale = intersection.DistanceTo(newStart) / intersection.DistanceTo(start);
            var endScale = intersection.DistanceTo(newEnd) / intersection.DistanceTo(end);
            var newControl1 = (control1 - intersection) * startScale + intersection;
            var newControl2 = (control2 - intersection) * endScale + intersection;
            offsetCurve = TCurveOut.FromPoints(newStart, (newControl1, newControl2), newEnd);
        }
        else
        {
            var newStart = start + startNormal * initialOffset;
            var newControl1 = control1 + startNormal * initialOffset;
            var newControl2 = control2 + endNormal * finalOffset;
            var newEnd = end + endNormal * finalOffset;
            offsetCurve = TCurveOut.FromPoints(newStart, (newControl1, newControl2), newEnd);
        }

        var midpointOffset = (initialOffset + finalOffset) * 0.5d;
        var midpointNormal = CurveGeometryExtensions.NormalAtPos<TCurveIn, TPoint>(curve, 0.5d).ToUnitVector();
        var currentMidpoint = offsetCurve.PointAtPos(0.5d);
        var targetMidpoint = curve.PointAtPos(0.5d) + midpointNormal * midpointOffset;
        return CurveDeformation.MovePoint<TCurveOut, TCurveOut, TPoint>(
            offsetCurve, 0.5d, targetMidpoint - currentMidpoint);
    }

}
