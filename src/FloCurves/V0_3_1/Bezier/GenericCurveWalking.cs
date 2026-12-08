using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Supplemental.V0_3_1.Bezier;

public sealed class EvenWalkIterator<TCurve, TPoint> : IEnumerable<CurveSection<TCurve, TPoint>>
    where TCurve : IBezierCurve<TCurve, TPoint>
    where TPoint : struct, IVectorCoordinate2D<TPoint>
{
    private readonly TCurve curve;
    private readonly (TPoint First, TPoint Second, TPoint Third) derivative;
    private double lastT;
    private TPoint lastPoint;
    private double lastIncrement;
    private double distance;
    private readonly double maxError;

    internal EvenWalkIterator(TCurve curve, double distance, double maxError)
    {
        const double initialIncrement = 0.01d;
        this.curve = curve;
        this.maxError = maxError < 1e-10d ? 1e-10d : maxError;
        this.distance = distance < 1e-10d ? 1e-10d : distance;
        derivative = CubicBezierGeometry.Derivative4(curve.StartPoint, curve.ControlPoints.Control1,
            curve.ControlPoints.Control2, curve.EndPoint);
        lastPoint = curve.StartPoint;
        var speed = CubicBezierCore.DeCasteljau3(0.001d, derivative.First, derivative.Second, derivative.Third).Magnitude();
        if (this.distance / Math.Abs(speed) > 0.25d)
            speed = CubicBezierCore.DeCasteljau3(0.01d, derivative.First, derivative.Second, derivative.Third).Magnitude();
        lastIncrement = Math.Abs(speed) < 1e-8d ? initialIncrement : this.distance / speed;
        if (lastIncrement > 0.25d) lastIncrement = initialIncrement;
    }

    public IEnumerable<CurveSection<TCurve, TPoint>> VaryBy(IEnumerable<double> distances)
    {
        using var enumerator = distances.GetEnumerator();
        var hasMore = true;
        while (true)
        {
            if (hasMore && enumerator.MoveNext())
            {
                var ratio = enumerator.Current / distance;
                distance = enumerator.Current;
                lastIncrement *= ratio;
            }
            else hasMore = false;
            var section = NextSection();
            if (section is null) yield break;
            yield return section;
        }
    }

    public IEnumerator<CurveSection<TCurve, TPoint>> GetEnumerator()
    {
        CurveSection<TCurve, TPoint>? section;
        while ((section = NextSection()) is not null) yield return section;
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private CurveSection<TCurve, TPoint>? NextSection()
    {
        const int maxIterations = 32;
        if (lastT >= 1d) return null;
        var increment = lastIncrement;
        var nextT = lastT + increment;
        if (nextT >= 1d && lastPoint.DistanceTo(curve.PointAtPos(1d)) < distance)
        {
            var finalSection = new CurveSection<TCurve, TPoint>(curve, lastT, 1d);
            lastT = 1d;
            return finalSection;
        }

        TPoint nextPoint = default!;
        var count = 0;
        while (true)
        {
            nextPoint = curve.PointAtPos(nextT);
            var nextDistance = lastPoint.DistanceTo(nextPoint);
            var error = distance - nextDistance;
            if (Math.Abs(error) < maxError) break;
            var tangent = CubicBezierCore.DeCasteljau3(nextT, derivative.First, derivative.Second, derivative.Third);
            var speed = tangent.Magnitude();
            if (Math.Abs(speed) < 1e-8d)
            {
                var ratio = distance / nextDistance;
                increment = ratio < 0.5d ? increment * 0.5d : ratio > 1.5d ? increment * 1.5d : increment * ratio;
            }
            else
            {
                var adjustment = (nextDistance - distance) / speed;
                if (adjustment >= increment) increment *= 0.3333333d;
                else increment -= adjustment;
            }
            nextT = lastT + increment;
            if (++count >= maxIterations) break;
        }

        if (nextT > 1d)
        {
            var finalSection = new CurveSection<TCurve, TPoint>(curve, lastT, 1d);
            lastT = 1d;
            return finalSection;
        }

        var section = new CurveSection<TCurve, TPoint>(curve, lastT, nextT);
        lastPoint = nextPoint;
        lastIncrement = increment;
        lastT = nextT;
        return section;
    }
}

public static partial class CurveWalking
{
    public static IEnumerable<CurveSection<TCurve, TPoint>> WalkCurveUnevenly<TCurve, TPoint>(TCurve curve, nuint numSubdivisions)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (numSubdivisions == 0) yield break;
        var step = 1d / (double)numSubdivisions;
        for (nuint index = 0; index < numSubdivisions; index++)
            yield return new(curve, step * (double)index, step * (double)(index + 1));
    }

    public static IEnumerable<CurveSection<TCurve, TPoint>> WalkCurveUnevenly<TCurve, TPoint>(TCurve curve, int numSubdivisions)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (numSubdivisions < 0) throw new ArgumentOutOfRangeException(nameof(numSubdivisions));
        return WalkCurveUnevenly<TCurve, TPoint>(curve, (nuint)numSubdivisions);
    }

    public static EvenWalkIterator<TCurve, TPoint> WalkCurveEvenly<TCurve, TPoint>(TCurve curve,
        double distance, double maxError)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint> => new(curve, distance, maxError);

    public static IEnumerable<TResult> WalkCurveEvenlyMap<TCurve, TPoint, TResult>(TCurve curve,
        double distance, double maxError, Func<CurveSection<TCurve, TPoint>, TResult> map)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        foreach (var section in WalkCurveEvenly<TCurve, TPoint>(curve, distance, maxError))
            yield return map(section);
    }
}
