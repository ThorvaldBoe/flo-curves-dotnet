using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Approximates offset curves for the 0.8.0 algorithm family.</summary>
public static partial class CurveOffset
{
    private const int LargeSubdivisionSampleCollectionThreshold = 262_144;

    /// <summary>Offsets a curve by a constant or linearly varying normal distance.</summary>
    public static IReadOnlyList<Curve<TPoint>> Offset<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetLmsSampling(curve, t => (finalOffset - initialOffset) * t + initialOffset,
            _ => 0d, 32, 0.1d) ?? Array.Empty<Curve<TPoint>>();

    /// <summary>Approximates a variable-width offset by scaling each feature section around its normal intersection.</summary>
    public static IReadOnlyList<Curve<TPoint>> OffsetScaling<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var results = new List<Curve<TPoint>>();
        var distance = finalOffset - initialOffset;
        foreach (var (start, end) in ScalingFeatureSpans<Curve<TPoint>, TPoint>(curve))
        {
            if (start == end) continue;
            var section = new CurveSection<TPoint>(curve, start, end);
            var (t1, t2) = section.OriginalCurveTValues();
            results.AddRange(SubdivideScaling(section, t1 * distance + initialOffset,
                t2 * distance + initialOffset, 0));
        }
        return results;
    }

    /// <summary>Fits a cubic sequence to normal and tangential offsets sampled along the source curve.</summary>
    public static IReadOnlyList<Curve<TPoint>>? OffsetLmsSampling<TPoint>(Curve<TPoint> curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        uint subdivisions, double maxError)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (subdivisions < 2) return null;

        var spans = FeatureSpans<Curve<TPoint>, TPoint>(curve);
        var parameters = new List<double>();
        foreach (var (start, end) in spans.Where(span => span.Start != span.End))
        {
            var step = (end - start) / subdivisions;
            for (var index = 0; index < subdivisions; index++)
                parameters.Add(start + step * index);
        }
        parameters.Add(1d);

        var samples = new List<TPoint>(parameters.Count);
        foreach (var t in parameters)
        {
            var point = curve.PointAtPos(t);
            var tangent = curve.TangentAtPos(t).ToUnitVector();
            var normal = TPoint.ToNormal(point, tangent);
            samples.Add(point + normal * normalOffsetForT(t) + tangent * tangentOffsetForT(t));
        }

        var startTangent = curve.TangentAtPos(0d).ToUnitVector();
        var endTangent = curve.TangentAtPos(1d).ToUnitVector() * -1d;
        return CurveFitting.FitCurveCubic(samples, startTangent, endTangent, maxError);
    }

    /// <summary>Samples a normal/tangential offset adaptively before fitting cubic curves.</summary>
    /// <exception cref="InvalidOperationException">A required refinement metric overflows or the parameter interval cannot be split at binary64 precision.</exception>
    public static IReadOnlyList<Curve<TPoint>>? OffsetLmsSubdivisions<TPoint>(Curve<TPoint> curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        SubdivisionOffsetOptions options)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var extremities = curve.FindExtremities().Where(t => t >= 0d && t <= 1d)
            .OrderBy(t => t, Comparer<double>.Create(RustFloatMath.TotalCompare)).ToList();
        if (extremities.Count == 0 || extremities[0] != 0d) extremities.Insert(0, 0d);
        if (extremities[^1] != 1d) extremities.Add(1d);

        // The source carries each sample's tangent through the subdivision loop, but never reads it.
        // Keep only the parameter and point so very deep refinements use less memory.
        var samples = extremities.Select(t => (T: t, Point: CalcOffsetPoint(curve, normalOffsetForT, tangentOffsetForT, t))).ToList();
        if (options.InitialSubdivisions > 0)
        {
            var subdivided = new List<(double T, TPoint Point)>();
            for (var index = 0; index < samples.Count - 1; index++)
            {
                var (t1, p1) = samples[index];
                var (t2, _) = samples[index + 1];
                subdivided.Add((t1, p1));
                for (nuint division = 0; division < options.InitialSubdivisions; division++)
                {
                    var ratio = (double)(division + 1) / (double)(options.InitialSubdivisions + 2);
                    var t = (t2 - t1) * ratio + t1;
                    subdivided.Add((t, CalcOffsetPoint(curve, normalOffsetForT, tangentOffsetForT, t)));
                }
            }
            subdivided.Add(samples[^1]);
            samples = subdivided;
        }

        var next = new List<(double T, TPoint Point)>();
        while (true)
        {
            var previousCapacity = next.Capacity;
            next.Clear();
            var changed = false;
            var index = 0;
            while (index < samples.Count - 1)
            {
                var (t1, point1) = samples[index];
                var (t2, point2) = samples[index + 1];
                next.Add((t1, point1));
                var distance = point1.DistanceTo(point2);
                if (double.IsPositiveInfinity(distance) && distance > options.MaxDistance)
                    throw new InvalidOperationException("Adaptive offset subdivision cannot refine a segment because its sample distance overflowed.");
                if (distance > options.MaxDistance)
                {
                    var midT = (t1 + t2) / 2d;
                    EnsureSubdivisionMidpointProgress(t1, t2, midT);
                    next.Add((midT, CalcOffsetPoint(curve, normalOffsetForT, tangentOffsetForT, midT)));
                    changed = true;
                }
                else if (distance > options.MinDistance)
                {
                    var midT = (t1 + t2) / 2d;
                    var mid = CalcOffsetPoint(curve, normalOffsetForT, tangentOffsetForT, midT);
                    var estimate = (point1 + point2) * 0.5d;
                    var midpointError = estimate.DistanceTo(mid);
                    if (double.IsPositiveInfinity(midpointError) && midpointError > options.MaxError)
                        throw new InvalidOperationException("Adaptive offset subdivision cannot refine a segment because its midpoint error overflowed.");
                    if (midpointError > options.MaxError)
                    {
                        EnsureSubdivisionMidpointProgress(t1, t2, midT);
                        next.Add((midT, mid));
                        changed = true;
                    }
                }
                index++;
            }
            while (index < samples.Count) next.Add(samples[index++]);
            var grew = next.Capacity > previousCapacity;
            var previousSamples = samples;
            samples = next;
            next = previousSamples;
            if (samples.Count > LargeSubdivisionSampleCollectionThreshold && grew)
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            if (!changed) break;
        }

        if (samples.Count > LargeSubdivisionSampleCollectionThreshold)
        {
            next.Clear();
            next.TrimExcess();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
        }

        var points = samples.Select(sample => sample.Point).ToArray();
        var startTangent = curve.TangentAtPos(0d).ToUnitVector();
        var endTangent = curve.TangentAtPos(1d).ToUnitVector() * -1d;
        return CurveFitting.FitCurveCubic(points, startTangent, endTangent, options.MaxError);
    }

    private static void EnsureSubdivisionMidpointProgress(double first, double second, double midpoint)
    {
        if (midpoint == first || midpoint == second)
            throw new InvalidOperationException("Adaptive offset subdivision cannot refine further at binary64 parameter precision.");
    }

    private static TPoint CalcOffsetPoint<TPoint>(Curve<TPoint> curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT, double t)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var point = curve.PointAtPos(t);
        var normalOffset = normalOffsetForT(t);
        var tangentOffset = tangentOffsetForT(t);
        var tangent = curve.TangentAtPos(t).ToUnitVector();
        var normal = TPoint.ToNormal(point, tangent);
        return point + normal * normalOffset + tangent * tangentOffset;
    }

    private static IReadOnlyList<(double Start, double End)> FeatureSpans<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var features = CurveCharacteristics.Features<TCurve, TPoint>(curve, 0.01d);
        static double ClampFeature(double t) => t > 0.9999d ? 1d : t < 0.0001d ? 0d : t;
        return features.Kind switch
        {
            CurveFeatureKind.DoubleInflectionPoint => OrderedSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.Loop => LoopSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.SingleInflectionPoint when features.FirstT > 0.0001d && features.FirstT < 0.9999d
                => [(0d, features.FirstT), (features.FirstT, 1d)],
            _ => [(0d, 1d)]
        };
    }

    private static IReadOnlyList<(double Start, double End)> OrderedSpans(double first, double second)
        => second > first ? [(0d, first), (first, second), (second, 1d)]
            : [(0d, second), (second, first), (first, 1d)];

    private static IReadOnlyList<(double Start, double End)> LoopSpans(double first, double last)
    {
        var middle = (first + last) / 2d;
        return last > first ? [(0d, first), (first, middle), (middle, last), (last, 1d)]
            : [(0d, last), (last, middle), (middle, first), (first, 1d)];
    }

    private static IReadOnlyList<(double Start, double End)> ScalingFeatureSpans<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var features = CurveCharacteristics.Features<TCurve, TPoint>(curve, 0.01d);
        static double ClampFeature(double t) => t > 0.9999d ? 1d : t < 0.0001d ? 0d : t;
        return features.Kind switch
        {
            CurveFeatureKind.DoubleInflectionPoint => OrderedSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.Loop => LoopSpans(ClampFeature(features.FirstT), ClampFeature(features.SecondT)),
            CurveFeatureKind.SingleInflectionPoint when features.FirstT > 0.0001d && features.FirstT < 0.9999d
                => [(0d, features.FirstT), (features.FirstT, 1d)],
            _ => [(0d, 1d)]
        };
    }

    private static IReadOnlyList<Curve<TPoint>> SubdivideScaling<TPoint>(CurveSection<TPoint> section,
        double initialOffset, double finalOffset, int depth) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        const int maxDepth = 5;
        var curve = section.ToCurve();
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var startNormal = curve.NormalAtPos(0d).ToUnitVector();
        var endNormal = curve.NormalAtPos(1d).ToUnitVector();
        var hasIntersection = Line.LineOperations.TryRayIntersection<TPoint>(
            start, start + startNormal, end, end + endNormal, out var intersection);

        if (!hasIntersection && BezierAlgorithms.CharacterizeCurve(curve) != CurveCategory.Linear && depth < maxDepth)
            return SplitAt(section, initialOffset, finalOffset, 0.5d, depth);

        if (hasIntersection)
        {
            var startDistance = intersection.DistanceTo(start);
            var endDistance = intersection.DistanceTo(end);
            var ratio = RustFloatMath.Min(startDistance, endDistance) / RustFloatMath.Max(startDistance, endDistance);
            if (ratio < 0.995d && depth < maxDepth)
            {
                var control = curve.ControlPoints;
                var extremities = BezierAlgorithms.FindExtremities(curve.StartPoint, control.Control1, control.Control2, curve.EndPoint)
                    .Where(t => t > 0.01d && t < 0.99d)
                    .OrderBy(t => t, Comparer<double>.Create(RustFloatMath.PartialCompareOrEqual)).ToArray();
                if (extremities.Length == 0) return SplitAt(section, initialOffset, finalOffset, 0.5d, depth);

                var positions = new[] { 0d }.Concat(extremities).Append(1d).ToArray();
                var results = new List<Curve<TPoint>>();
                for (var index = 0; index < positions.Length - 1; index++)
                {
                    var t1 = positions[index]; var t2 = positions[index + 1];
                    var sub = section.Subsection(t1, t2);
                    var subOffset1 = initialOffset + (finalOffset - initialOffset) * t1;
                    var subOffset2 = initialOffset + (finalOffset - initialOffset) * t2;
                    results.AddRange(SubdivideScaling(sub, subOffset1, subOffset2, depth + 1));
                }
                return results;
            }
            return [OffsetByScaling(curve, initialOffset, finalOffset, intersection, startNormal, endNormal)];
        }

        return [OffsetByMoving(curve, initialOffset, finalOffset, startNormal, endNormal)];
    }

    private static IReadOnlyList<Curve<TPoint>> SplitAt<TPoint>(CurveSection<TPoint> section,
        double initialOffset, double finalOffset, double split, int depth) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var middleOffset = initialOffset + (finalOffset - initialOffset) * split;
        return SubdivideScaling(section.Subsection(0d, split), initialOffset, middleOffset, depth + 1)
            .Concat(SubdivideScaling(section.Subsection(split, 1d), middleOffset, finalOffset, depth + 1)).ToArray();
    }

    private static Curve<TPoint> OffsetByScaling<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset,
        TPoint intersection, TPoint startNormal, TPoint endNormal) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var start = curve.StartPoint; var end = curve.EndPoint;
        var (control1, control2) = curve.ControlPoints;
        var newStart = start + startNormal * initialOffset;
        var newEnd = end + endNormal * finalOffset;
        var startScale = intersection.DistanceTo(newStart) / intersection.DistanceTo(start);
        var endScale = intersection.DistanceTo(newEnd) / intersection.DistanceTo(end);
        var scaleDelta = endScale - startScale;
        var control1Scale = scaleDelta * (1d / 3d) + startScale;
        var control2Scale = scaleDelta * (2d / 3d) + startScale;
        var newControl1 = (control1 - intersection) * control1Scale + intersection;
        var newControl2 = (control2 - intersection) * control2Scale + intersection;
        return Curve<TPoint>.FromPoints(newStart, (newControl1, newControl2), newEnd);
    }

    private static Curve<TPoint> OffsetByMoving<TPoint>(Curve<TPoint> curve, double initialOffset, double finalOffset,
        TPoint startNormal, TPoint endNormal) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (control1, control2) = curve.ControlPoints;
        return Curve<TPoint>.FromPoints(curve.StartPoint + startNormal * initialOffset,
            (control1 + startNormal * initialOffset, control2 + endNormal * finalOffset),
            curve.EndPoint + endNormal * finalOffset);
    }
}
