using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Options for convex outline tracing and flood filling in flo_curves 0.3.1.</summary>
public readonly record struct FillOptions
{
    private readonly double step;
    private readonly double fitError;
    private readonly bool initialized;

    internal double Step => initialized ? step : 2d;
    internal double FitError => initialized ? fitError : 1d;

    public FillOptions() => (step, fitError, initialized) = (2d, 1d, true);

    public bool Equals(FillOptions other) => Step == other.Step && FitError == other.FitError;

    public override int GetHashCode() => HashCode.Combine(Step, FitError);

    public FillOptions WithStep(double value) => new(value, FitError);
    public FillOptions WithFitError(double value) => new(Step, value);

    private FillOptions(double step, double fitError)
        => (this.step, this.fitError, initialized) = (step, fitError, true);
}

/// <summary>Incremental ray tracing and flood filling from flo_curves 0.3.1.</summary>
public static class PathFillAlgorithms
{
    /// <summary>Samples the full convex outline using the pinned 0.3.1 adaptive angular step.</summary>
    public static IReadOnlyList<TPoint> TraceOutlineConvex<TPoint>(TPoint center, FillOptions options,
        Func<TPoint, TPoint, IEnumerable<TPoint>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(castRay);

        var theta = 0d;
        var lastStep = 0.1d;
        var stepSize = options.Step;
        var collisions = new List<TPoint>();

        while (theta < 2d * Math.PI)
        {
            var rayVector = TPoint.FromComponents([Math.Sin(theta), Math.Cos(theta)]);
            var nearestDistanceSquared = double.MaxValue;
            TPoint? nearest = null;

            foreach (var candidate in castRay(center, center + rayVector))
            {
                var offset = candidate - center;
                if (offset.Dot(rayVector) < 0d) continue;

                var distanceSquared = offset.Dot(offset);
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearest = candidate;
                    nearestDistanceSquared = distanceSquared;
                }
            }

            if (nearest is { } point)
            {
                collisions.Add(point);
                if (nearestDistanceSquared > 0.01d)
                {
                    var nearestDistance = Math.Sqrt(nearestDistanceSquared);
                    lastStep = Math.Atan(stepSize / nearestDistance);
                }
            }

            theta += lastStep;
        }

        return collisions;
    }

    /// <summary>Fits the traced convex outline to a closed Bézier path.</summary>
    public static BezierPath<TPoint>? FloodFillConvex<TPoint>(TPoint center, FillOptions options,
        Func<TPoint, TPoint, IEnumerable<TPoint>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = FloodFillConvex<BezierPath<TPoint>, TPoint>(center, options, castRay);
        return result.HasValue ? result.Value : null;
    }

    /// <summary>Fits the traced convex outline into a caller-selected path type.</summary>
    public static OptionalValue<TPath> FloodFillConvex<TPath, TPoint>(TPoint center, FillOptions options,
        Func<TPoint, TPoint, IEnumerable<TPoint>> castRay)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var outline = TraceOutlineConvex(center, options, castRay);
        var curves = CurveFitting.FitCurve<Curve<TPoint>, TPoint>(outline, options.FitError);
        if (curves is not { Count: > 0 }) return OptionalValue<TPath>.None;

        var first = curves[0];
        var segments = curves.Select(curve => new PathSegment<TPoint>(curve.ControlPoints.Control1,
            curve.ControlPoints.Control2, curve.EndPoint));
        return OptionalValue<TPath>.Some(TPath.FromPoints(first.StartPoint, segments));
    }
}
