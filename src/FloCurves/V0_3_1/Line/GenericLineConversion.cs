using FloCurves.Geometry;
using FloCurves.V0_3_1.Bezier;

namespace FloCurves.V0_3_1.Line;

/// <summary>Generic line-to-curve factory adapters for the pinned 0.3.1 API.</summary>
public static partial class LineOperations
{
    public static TCurve ToBezierCurve<TCurve, TPoint>((TPoint Start, TPoint End) line)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => ToBezierCurve<TCurve, TupleLine<TPoint>, TPoint>(new TupleLine<TPoint>(line));
    public static TCurve ToBezierCurve<TCurve, TLine, TPoint>(TLine line)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TLine : ILine<TLine, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var (start, end) = line.Points;
        var delta = end - start;
        return TCurve.FromPoints(start, (start + delta * 0.3333d, start + delta * 0.6666d), end);
    }
}
