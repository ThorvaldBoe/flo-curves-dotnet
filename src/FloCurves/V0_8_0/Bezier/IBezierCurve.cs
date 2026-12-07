using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

/// <summary>A type that represents a cubic Bézier curve over a coordinate type.</summary>
public interface IBezierCurve<TSelf, TPoint> : IGeo<TPoint>
    where TSelf : IBezierCurve<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    TSelf Clone();
    TPoint StartPoint { get; }
    TPoint EndPoint { get; }
    (TPoint Control1, TPoint Control2) ControlPoints { get; }
    TPoint PointAtPos(double t)
        => BezierAlgorithms.Basis(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    double? TForPoint(TPoint point)
        => BezierPointSolver.SolveCurveForT(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint,
            point, t => PointAtPos(t), 0.05d, use031Behavior: false);

    (TPoint Start, (TPoint Control1, TPoint Control2) Controls, TPoint End) AllPoints()
        => (StartPoint, ControlPoints, EndPoint);

    TCurve Reverse<TCurve>()
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        => TCurve.FromPoints(EndPoint, (ControlPoints.Control2, ControlPoints.Control1), StartPoint);

    (TCurve Left, TCurve Right) Subdivide<TCurve>(double t)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
    {
        var pieces = BezierAlgorithms.Subdivide4(t, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return (TCurve.FromPoints(pieces.Left.Start, (pieces.Left.Control1, pieces.Left.Control2), pieces.Left.End),
            TCurve.FromPoints(pieces.Right.Start, (pieces.Right.Control1, pieces.Right.Control2), pieces.Right.End));
    }

    TBounds BoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var bounds = BezierAlgorithms.BoundingBox4(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }

    TBounds FastBoundingBox<TBounds>() where TBounds : IBoundingBox<TBounds, TPoint>
    {
        var min = TPoint.FromSmallestComponents(StartPoint, EndPoint);
        min = TPoint.FromSmallestComponents(min, ControlPoints.Control1);
        min = TPoint.FromSmallestComponents(min, ControlPoints.Control2);
        var max = TPoint.FromBiggestComponents(StartPoint, EndPoint);
        max = TPoint.FromBiggestComponents(max, ControlPoints.Control1);
        max = TPoint.FromBiggestComponents(max, ControlPoints.Control2);
        return TBounds.FromMinMax(min, max);
    }

    IReadOnlyList<double> SearchWithBounds(double maxError, Func<TPoint, TPoint, bool> match)
        => BezierAlgorithms.SearchBounds4(maxError, StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint, match);

    IReadOnlyList<double> FindExtremities()
        => BezierAlgorithms.FindExtremities(StartPoint, ControlPoints.Control1, ControlPoints.Control2, EndPoint);

    double CurveLength(double maxError)
        => new CurveSection<TSelf, TPoint>((TSelf)this, 0d, 1d).EstimateLength(maxError);

    double EstimateLength() => CurveLength(0.01d);

    double EstimateLength(double maxError) => CurveLength(maxError);

    CurveSection<TSelf, TPoint> Section(double tMin, double tMax)
        => new((TSelf)this, tMin, tMax);
}

/// <summary>A Bézier curve that can create new curves of its own type.</summary>
public interface IBezierCurveFactory<TSelf, TPoint> : IBezierCurve<TSelf, TPoint>
    where TSelf : IBezierCurveFactory<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    static abstract TSelf FromPoints(TPoint startPoint, (TPoint Control1, TPoint Control2) controlPoints, TPoint endPoint);

    static virtual TSelf FromCurve<TSource>(TSource curve)
        where TSource : IBezierCurve<TSource, TPoint>
        => TSelf.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);

static virtual IReadOnlyList<TSelf>? FitFromPoints(IReadOnlyList<TPoint> points, double maxError)
        => CurveFitting.FitCurve<TSelf, TPoint>(points, maxError);

    TSelf WithOffset(TPoint offset)
    {
        var points = AllPoints();
        return TSelf.FromPoints(points.Start + offset,
            (points.Controls.Control1 + offset, points.Controls.Control2 + offset), points.End + offset);
    }
}
