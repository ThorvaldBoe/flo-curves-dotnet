using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_8_0.Bezier.Path;

/// <summary>Options for ray-cast path outline tracing and flood filling.</summary>
public readonly record struct FillSettings
{
    private readonly double step;
    private readonly double fitError;
    private readonly double? minGap;
    private readonly bool initialized;

    internal double Step => initialized ? step : 2d;
    internal double FitError => initialized ? fitError : 0.5d;
    internal double? MinGap => initialized ? minGap : 5d;

    public FillSettings() => (step, fitError, minGap, initialized) = (2d, 0.5d, 5d, true);

    public bool Equals(FillSettings other)
        => Step == other.Step && FitError == other.FitError
            && MinGap.HasValue == other.MinGap.HasValue
            && (!MinGap.HasValue || MinGap.Value == other.MinGap!.Value);

    public override int GetHashCode() => HashCode.Combine(Step, FitError, MinGap);

    public FillSettings WithStep(double value) => new(value, FitError, MinGap);
    public FillSettings WithFitError(double value) => new(Step, value, MinGap);
    public FillSettings WithMinGap(double? value) => new(Step, FitError, value);

    private FillSettings(double step, double fitError, double? minGap)
        => (this.step, this.fitError, this.minGap, initialized) = (step, fitError, minGap, true);
}

/// <summary>A ray collision and the caller-defined item associated with it.</summary>
public struct RayCollision<TPoint, TItem>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    public TPoint Position { get; set; }
    public TItem What { get; set; }

    public RayCollision(TPoint position, TItem what) => (Position, What) = (position, what);
}

/// <summary>Convex ray outline tracing and flood-fill helpers from flo_curves 0.8.0.</summary>
public static class PathFillAlgorithms
{
    private const double MinAngularStep = 0.02d;

    private readonly record struct RayHit<TPoint, TItem>(RayCollision<TPoint, TItem> Collision, double DistanceSquared)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;
    private readonly record struct TraceEntry<TPoint, TItem>(double StartAngle, double EndAngle,
        RayHit<TPoint, TItem>? Start, TPoint End, bool HasEnd)
        where TPoint : struct, IVectorCoordinate2D<TPoint>;

    /// <summary>Traces a full 2π outline around a center known to lie within the filled area.</summary>
    public static IReadOnlyList<RayCollision<TPoint, TItem>> TraceOutlineConvex<TPoint, TItem>(
        TPoint center, FillSettings settings, Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => TraceOutlineConvexPartial(center, settings, 0d, 2d * Math.PI, castRay);

    /// <summary>Fits the traced convex outline to a closed Bézier path.</summary>
    public static BezierPath<TPoint>? FloodFillConvex<TPoint, TItem>(TPoint center, FillSettings settings,
        Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var result = FloodFillConvex<BezierPath<TPoint>, TPoint, TItem>(center, settings, castRay);
        return result.HasValue ? result.Value : null;
    }

    /// <summary>Fits the traced convex outline into a caller-selected path type.</summary>
    public static OptionalValue<TPath> FloodFillConvex<TPath, TPoint, TItem>(TPoint center, FillSettings settings,
        Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPath : IBezierPathFactory<TPath, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var outline = TraceOutlineConvex(center, settings, castRay);
        var curves = CurveFitting.FitCurveLoop(outline.Select(hit => hit.Position).ToArray(), settings.FitError);
        if (curves is not { Count: > 0 }) return OptionalValue<TPath>.None;
        var first = curves[0];
        var segments = curves.Select(curve => new PathSegment<TPoint>(curve.ControlPoints.Control1,
            curve.ControlPoints.Control2, curve.EndPoint));
        return OptionalValue<TPath>.Some(TPath.FromPoints(first.StartPoint, segments));
    }

    internal static IReadOnlyList<RayCollision<TPoint, TItem>> TraceOutlineConvexPartial<TPoint, TItem>(
        TPoint center, FillSettings settings, double startAngle, double endAngle,
        Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(castRay);
        var stepSize = settings.Step;
        var maxStepSquared = stepSize * stepSize * 4d;
        var collisions = new List<RayCollision<TPoint, TItem>>();
        var stack = new Stack<TraceEntry<TPoint, TItem>>();

        for (var check = 0; check < 4; check++)
        {
            var index = 3 - check;
            var start = startAngle + (endAngle - startAngle) / 4d * index;
            var end = start + (endAngle - startAngle) / 4d;
            var first = PerformRayCast(center, start, castRay);
            var last = PerformRayCast(center, end, castRay);
            stack.Push(new(start, end, first, last is { } hit ? hit.Collision.Position : default!, last is not null));
        }

        while (stack.TryPop(out var entry))
        {
            if (entry.Start is { } first && entry.HasEnd)
            {
                var last = entry.End;
                var offset = last - first.Collision.Position;
                var distanceSquared = offset.Dot(offset);
                if (distanceSquared < maxStepSquared)
                {
                    collisions.Add(first.Collision);
                    continue;
                }

                var middle = (entry.StartAngle + entry.EndAngle) / 2d;
                var middleHit = PerformRayCast(center, middle, castRay);
                var hasMiddlePoint = middleHit.HasValue;
                var middlePoint = hasMiddlePoint ? middleHit.GetValueOrDefault().Collision.Position : default!;
                if (hasMiddlePoint)
                {
                    var toEnd = last - middlePoint;
                    var midToEndSquared = toEnd.Dot(toEnd);
                    if (midToEndSquared < stepSize * stepSize)
                    {
                        var fromStart = middlePoint - first.Collision.Position;
                        if (fromStart.Dot(fromStart) >= 9d * distanceSquared / 16d)
                        {
                            collisions.Add(first.Collision);
                            continue;
                        }
                    }
                }

                stack.Push(new(middle, entry.EndAngle, middleHit, entry.End, entry.HasEnd));
                stack.Push(new(entry.StartAngle, middle, entry.Start, middlePoint, hasMiddlePoint));
            }
            else if (entry.EndAngle - entry.StartAngle > MinAngularStep)
            {
                var middle = (entry.StartAngle + entry.EndAngle) / 2d;
                var middleHit = PerformRayCast(center, middle, castRay);
                var hasMiddlePoint = middleHit.HasValue;
                var middlePoint = hasMiddlePoint ? middleHit.GetValueOrDefault().Collision.Position : default!;
                stack.Push(new(middle, entry.EndAngle, middleHit, entry.End, entry.HasEnd));
                stack.Push(new(entry.StartAngle, middle, entry.Start, middlePoint, hasMiddlePoint));
            }
        }

        return collisions;
    }

    private static RayHit<TPoint, TItem>? PerformRayCast<TPoint, TItem>(TPoint center, double angle,
        Func<TPoint, TPoint, IEnumerable<RayCollision<TPoint, TItem>>> castRay)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var direction = TPoint.FromComponents([Math.Sin(angle), Math.Cos(angle)]);
        var bestDistance = double.MaxValue;
        RayCollision<TPoint, TItem>? best = null;
        foreach (var collision in castRay(center, center + direction))
        {
            var offset = collision.Position - center;
            if (offset.Dot(direction) < 0d) continue;
            var distance = offset.Dot(offset);
            if (distance < bestDistance)
            {
                best = collision;
                bestDistance = distance;
            }
        }
        return best is { } hit ? new(hit, bestDistance) : null;
    }
}
