using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>Generic curve factory adapters for the pinned 0.8.0 offset and deformation APIs.</summary>
public static partial class CurveOffset
{
    public static IReadOnlyList<TCurve> Offset<TCurve, TPoint>(TCurve curve, double initialOffset, double finalOffset)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetLmsSamplingCore<TCurve, TPoint>(curve,
            t => (finalOffset - initialOffset) * t + initialOffset, _ => 0d, 32, 0.1d)
            ?? Array.Empty<TCurve>();

    public static IReadOnlyList<TCurve> OffsetScaling<TCurve, TPoint>(TCurve curve, double initialOffset, double finalOffset)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetScalingCore<TCurve, TPoint>(curve, initialOffset, finalOffset);

    public static IReadOnlyList<TCurve>? OffsetLmsSampling<TCurve, TPoint>(TCurve curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        uint subdivisions, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetLmsSamplingCore<TCurve, TPoint>(curve,
            normalOffsetForT, tangentOffsetForT, subdivisions, maxError);

    /// <summary>Adaptively samples and fits a variable offset curve.</summary>
    /// <exception cref="InvalidOperationException">A required refinement metric overflows or the parameter interval cannot be split at binary64 precision.</exception>
    public static IReadOnlyList<TCurve>? OffsetLmsSubdivisions<TCurve, TPoint>(TCurve curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        SubdivisionOffsetOptions options)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetLmsSubdivisionsCore<TCurve, TPoint>(curve,
            normalOffsetForT, tangentOffsetForT, options);

    private static IReadOnlyList<TCurve>? OffsetLmsSamplingCore<TCurve, TPoint>(TCurve curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        uint subdivisions, double maxError)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (subdivisions < 2) return null;

        var parameters = new List<double>();
        foreach (var (start, end) in FeatureSpans<TCurve, TPoint>(curve).Where(span => span.Start != span.End))
        {
            var step = (end - start) / subdivisions;
            for (var index = 0u; index < subdivisions; index++)
                parameters.Add(start + step * index);
        }
        parameters.Add(1d);

        var samples = new List<TPoint>(parameters.Count);
        foreach (var t in parameters)
        {
            var point = curve.PointAtPos(t);
            var tangent = TangentAt<TCurve, TPoint>(curve, t).ToUnitVector();
            var normal = TPoint.ToNormal(point, tangent);
            samples.Add(point + normal * normalOffsetForT(t) + tangent * tangentOffsetForT(t));
        }

        var startTangent = TangentAt<TCurve, TPoint>(curve, 0d).ToUnitVector();
        var endTangent = TangentAt<TCurve, TPoint>(curve, 1d).ToUnitVector() * -1d;
        return CurveFitting.FitCurveCubic<TCurve, TPoint>(samples, startTangent, endTangent, maxError);
    }

    private static IReadOnlyList<TCurve>? OffsetLmsSubdivisionsCore<TCurve, TPoint>(TCurve curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT,
        SubdivisionOffsetOptions options)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var (startPoint, controls, endPoint) = curve.AllPoints();
        var extremities = BezierAlgorithms.FindExtremities(startPoint, controls.Control1,
                controls.Control2, endPoint)
            .Where(t => t >= 0d && t <= 1d)
            .OrderBy(t => t, Comparer<double>.Create(RustFloatMath.TotalCompare)).ToList();
        if (extremities.Count == 0 || extremities[0] != 0d) extremities.Insert(0, 0d);
        if (extremities[^1] != 1d) extremities.Add(1d);

        var samples = extremities.Select(t => (T: t,
            Sample: CalcOffsetPoint<TCurve, TPoint>(curve, normalOffsetForT, tangentOffsetForT, t))).ToList();
        if (options.InitialSubdivisions > 0)
        {
            var subdivided = new List<(double T, (TPoint Point, TPoint Tangent) Sample)>();
            for (var index = 0; index < samples.Count - 1; index++)
            {
                var (t1, p1) = samples[index];
                var (t2, _) = samples[index + 1];
                subdivided.Add((t1, p1));
                for (nuint division = 0; division < options.InitialSubdivisions; division++)
                {
                    var ratio = (double)(division + 1) / (double)(options.InitialSubdivisions + 2);
                    var t = (t2 - t1) * ratio + t1;
                    subdivided.Add((t, CalcOffsetPoint<TCurve, TPoint>(curve,
                        normalOffsetForT, tangentOffsetForT, t)));
                }
            }
            subdivided.Add(samples[^1]);
            samples = subdivided;
        }

        while (true)
        {
            var changed = false;
            var next = new List<(double T, (TPoint Point, TPoint Tangent) Sample)>();
            var index = 0;
            while (index < samples.Count - 1)
            {
                var (t1, (point1, tangent1)) = samples[index];
                var (t2, (point2, _)) = samples[index + 1];
                next.Add((t1, (point1, tangent1)));
                var distance = point1.DistanceTo(point2);
                if (double.IsPositiveInfinity(distance) && distance > options.MaxDistance)
                    throw new InvalidOperationException("Adaptive offset subdivision cannot refine a segment because its sample distance overflowed.");
                if (distance > options.MaxDistance)
                {
                    var midT = (t1 + t2) / 2d;
                    EnsureSubdivisionMidpointProgress(t1, t2, midT);
                    next.Add((midT, CalcOffsetPoint<TCurve, TPoint>(curve,
                        normalOffsetForT, tangentOffsetForT, midT)));
                    changed = true;
                }
                else if (distance > options.MinDistance)
                {
                    var midT = (t1 + t2) / 2d;
                    var mid = CalcOffsetPoint<TCurve, TPoint>(curve,
                        normalOffsetForT, tangentOffsetForT, midT);
                    var estimate = (point1 + point2) * 0.5d;
                    var midpointError = estimate.DistanceTo(mid.Point);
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
            samples = next;
            if (!changed) break;
        }

        var points = samples.Select(sample => sample.Sample.Point).ToArray();
        var startTangent = TangentAt<TCurve, TPoint>(curve, 0d).ToUnitVector();
        var endTangent = TangentAt<TCurve, TPoint>(curve, 1d).ToUnitVector() * -1d;
        return CurveFitting.FitCurveCubic<TCurve, TPoint>(points, startTangent, endTangent, options.MaxError);
    }

    private static IReadOnlyList<TCurve> OffsetScalingCore<TCurve, TPoint>(
        TCurve curve, double initialOffset, double finalOffset)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var results = new List<TCurve>();
        var distance = finalOffset - initialOffset;
        foreach (var (start, end) in ScalingFeatureSpans<TCurve, TPoint>(curve))
        {
            if (start == end) continue;
            var section = curve.Section(start, end);
            var (t1, t2) = section.OriginalCurveTValues();
            results.AddRange(SubdivideScalingGeneric<TCurve, TCurve, TPoint>(
                section, t1 * distance + initialOffset, t2 * distance + initialOffset, 0));
        }
        return results;
    }

    private static IReadOnlyList<TCurveOut> SubdivideScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
        CurveSection<TCurveRoot, TPoint> curve, double initialOffset, double finalOffset, int depth)
        where TCurveRoot : IBezierCurve<TCurveRoot, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        const int maxDepth = 5;
        var start = curve.StartPoint;
        var end = curve.EndPoint;
        var startNormal = CurveGeometryExtensions.NormalAtPos<CurveSection<TCurveRoot, TPoint>, TPoint>(curve, 0d).ToUnitVector();
        var endNormal = CurveGeometryExtensions.NormalAtPos<CurveSection<TCurveRoot, TPoint>, TPoint>(curve, 1d).ToUnitVector();
        var hasIntersection = FloCurves.V0_8_0.Line.LineOperations.TryRayIntersection<TPoint>(
            start, start + startNormal, end, end + endNormal, out var intersection);

        if (!hasIntersection && BezierAlgorithms.CharacterizeCurve<CurveSection<TCurveRoot, TPoint>, TPoint>(curve) != CurveCategory.Linear
            && depth < maxDepth)
            return SplitScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                curve, initialOffset, finalOffset, 0.5d, depth);

        if (hasIntersection)
        {
            var startDistance = intersection.DistanceTo(start);
            var endDistance = intersection.DistanceTo(end);
            var ratio = RustFloatMath.Min(startDistance, endDistance) / RustFloatMath.Max(startDistance, endDistance);
            if (ratio < 0.995d && depth < maxDepth)
            {
                var controls = curve.ControlPoints;
                var extremities = BezierAlgorithms.FindExtremities(
                        curve.StartPoint, controls.Control1, controls.Control2, curve.EndPoint)
                    .Where(t => t > 0.01d && t < 0.99d)
                    .OrderBy(t => t, Comparer<double>.Create(RustFloatMath.PartialCompareOrEqual)).ToArray();
                if (extremities.Length == 0)
                    return SplitScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                        curve, initialOffset, finalOffset, 0.5d, depth);

                var positions = new[] { 0d }.Concat(extremities).Append(1d).ToArray();
                var results = new List<TCurveOut>();
                for (var index = 0; index < positions.Length - 1; index++)
                {
                    var t1 = positions[index];
                    var t2 = positions[index + 1];
                    var sub = curve.Subsection(t1, t2);
                    var subOffset1 = initialOffset + (finalOffset - initialOffset) * t1;
                    var subOffset2 = initialOffset + (finalOffset - initialOffset) * t2;
                    results.AddRange(SubdivideScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                        sub, subOffset1, subOffset2, depth + 1));
                }
                return results;
            }

            return [OffsetByScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                curve, initialOffset, finalOffset, intersection, startNormal, endNormal)];
        }

        return [OffsetByMovingGeneric<TCurveRoot, TCurveOut, TPoint>(
            curve, initialOffset, finalOffset, startNormal, endNormal)];
    }

    private static IReadOnlyList<TCurveOut> SplitScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
        CurveSection<TCurveRoot, TPoint> curve, double initialOffset, double finalOffset, double split, int depth)
        where TCurveRoot : IBezierCurve<TCurveRoot, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var middleOffset = initialOffset + (finalOffset - initialOffset) * split;
        var left = curve.Subsection(0d, split);
        var right = curve.Subsection(split, 1d);
        return SubdivideScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                left, initialOffset, middleOffset, depth + 1)
            .Concat(SubdivideScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
                right, middleOffset, finalOffset, depth + 1)).ToArray();
    }

    private static TCurveOut OffsetByScalingGeneric<TCurveRoot, TCurveOut, TPoint>(
        CurveSection<TCurveRoot, TPoint> curve, double initialOffset, double finalOffset, TPoint intersection,
        TPoint startNormal, TPoint endNormal)
        where TCurveRoot : IBezierCurve<TCurveRoot, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var start = curve.StartPoint;
        var end = curve.EndPoint;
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
        return TCurveOut.FromPoints(newStart, (newControl1, newControl2), newEnd);
    }

    private static TCurveOut OffsetByMovingGeneric<TCurveRoot, TCurveOut, TPoint>(
        CurveSection<TCurveRoot, TPoint> curve, double initialOffset, double finalOffset, TPoint startNormal, TPoint endNormal)
        where TCurveRoot : IBezierCurve<TCurveRoot, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var (control1, control2) = curve.ControlPoints;
        return TCurveOut.FromPoints(curve.StartPoint + startNormal * initialOffset,
            (control1 + startNormal * initialOffset, control2 + endNormal * finalOffset),
            curve.EndPoint + endNormal * finalOffset);
    }

    private static (TPoint Point, TPoint Tangent) CalcOffsetPoint<TCurve, TPoint>(TCurve curve,
        Func<double, double> normalOffsetForT, Func<double, double> tangentOffsetForT, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var point = curve.PointAtPos(t);
        var normalOffset = normalOffsetForT(t);
        var tangentOffset = tangentOffsetForT(t);
        var tangent = TangentAt<TCurve, TPoint>(curve, t).ToUnitVector();
        var normal = TPoint.ToNormal(point, tangent);
        return (point + normal * normalOffset + tangent * tangentOffset, tangent);
    }

    private static TPoint TangentAt<TCurve, TPoint>(TCurve curve, double t)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        const double machineEpsilon = 2.2204460492503131e-16;
        if (t == 0d) t = machineEpsilon;
        else if (t == 1d) t = 1d - machineEpsilon;
        return Tangent<TPoint>.From<TCurve>(curve).At(t);
    }

}

public static partial class CurveDeformation
{
    public static TCurveOut MovePoint<TCurveIn, TCurveOut, TPoint>(TCurveIn curve, double t, TPoint offset)
        where TCurveIn : IBezierCurve<TCurveIn, TPoint>
        where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var controls = CurveDeformationGeometry.MovePoint(curve.StartPoint,
            curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, t, offset);
        return TCurveOut.FromPoints(curve.StartPoint, controls, curve.EndPoint);
    }
}
