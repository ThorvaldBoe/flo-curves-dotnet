using FloCurves.Geometry;
using FloCurves.Internal;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.Supplemental.V0_3_1.Bezier;

public sealed class EvenWalkIterator<TPoint> : IEnumerable<CurveSection<TPoint>> where TPoint : struct, ICoordinate<TPoint>
{
    private readonly Curve<TPoint> curve;
    private readonly (TPoint First, TPoint Second, TPoint Third) derivative;
    private double lastT;
    private TPoint lastPoint;
    private double lastIncrement;
    private double distance;
    private readonly double maxError;

    internal EvenWalkIterator(Curve<TPoint> curve, double distance, double maxError)
    {
        const double initialIncrement = 0.01d;
        this.curve = curve;
        this.maxError = maxError < 1e-10d ? 1e-10d : maxError;
        this.distance = distance < 1e-10d ? 1e-10d : distance;
        derivative = CubicBezierGeometry.Derivative4(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint);
        lastPoint = curve.StartPoint;

        var speed = CubicBezierCore.DeCasteljau3(0.001d, derivative.First, derivative.Second, derivative.Third).Magnitude();
        if (this.distance / Math.Abs(speed) > 0.25d)
            speed = CubicBezierCore.DeCasteljau3(0.01d, derivative.First, derivative.Second, derivative.Third).Magnitude();
        lastIncrement = Math.Abs(speed) < 1e-8d ? initialIncrement : this.distance / speed;
        if (lastIncrement > 0.25d) lastIncrement = initialIncrement;
    }

    public IEnumerable<CurveSection<TPoint>> VaryBy(IEnumerable<double> distances)
    {
        using var enumerator = distances.GetEnumerator();
        var hasMoreDistances = true;
        while (true)
        {
            if (hasMoreDistances && enumerator.MoveNext())
            {
                var ratio = enumerator.Current / distance;
                distance = enumerator.Current;
                lastIncrement *= ratio;
            }
            else
            {
                hasMoreDistances = false;
            }

            var section = NextSection();
            if (section is null) yield break;
            yield return section;
        }
    }

    public IEnumerator<CurveSection<TPoint>> GetEnumerator()
    {
        CurveSection<TPoint>? section;
        while ((section = NextSection()) is not null) yield return section;
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    private CurveSection<TPoint>? NextSection()
    {
        const int maxIterations = 32;
        if (lastT >= 1d) return null;

        var tIncrement = lastIncrement;
        var nextT = lastT + tIncrement;
        if (nextT >= 1d && lastPoint.DistanceTo(curve.PointAtPos(1d)) < distance)
        {
            var finalSection = curve.Section(lastT, 1d);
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
                var errorRatio = distance / nextDistance;
                tIncrement = errorRatio < 0.5d ? tIncrement * 0.5d
                    : errorRatio > 1.5d ? tIncrement * 1.5d
                    : tIncrement * errorRatio;
            }
            else
            {
                var adjustment = (nextDistance - distance) / speed;
                if (adjustment >= tIncrement) tIncrement *= 0.3333333d;
                else tIncrement -= adjustment;
            }

            nextT = lastT + tIncrement;
            count++;
            if (count >= maxIterations) break;
        }

        if (nextT > 1d)
        {
            var finalSection = curve.Section(lastT, 1d);
            lastT = 1d;
            return finalSection;
        }

        var section = curve.Section(lastT, nextT);
        lastPoint = nextPoint;
        lastIncrement = tIncrement;
        lastT = nextT;
        return section;
    }
}

public static partial class CurveWalking
{
    public static IEnumerable<CurveSection<TPoint>> WalkCurveUnevenly<TPoint>(Curve<TPoint> curve, nuint numSubdivisions)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (numSubdivisions == 0) yield break;
        var step = 1d / (double)numSubdivisions;
        for (nuint subdivision = 0; subdivision < numSubdivisions; subdivision++)
            yield return curve.Section(step * (double)subdivision, step * (double)(subdivision + 1));
    }

    public static IEnumerable<CurveSection<TPoint>> WalkCurveUnevenly<TPoint>(Curve<TPoint> curve, int numSubdivisions)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (numSubdivisions < 0) throw new ArgumentOutOfRangeException(nameof(numSubdivisions));
        return WalkCurveUnevenly(curve, (nuint)numSubdivisions);
    }

    public static EvenWalkIterator<TPoint> WalkCurveEvenly<TPoint>(Curve<TPoint> curve, double distance, double maxError)
        where TPoint : struct, ICoordinate<TPoint> => new(curve, distance, maxError);

    public static IEnumerable<TResult> WalkCurveEvenlyMap<TPoint, TResult>(Curve<TPoint> curve, double distance, double maxError, Func<CurveSection<TPoint>, TResult> map)
        where TPoint : struct, ICoordinate<TPoint>
    {
        foreach (var section in WalkCurveEvenly(curve, distance, maxError))
            yield return map(section);
    }
}
