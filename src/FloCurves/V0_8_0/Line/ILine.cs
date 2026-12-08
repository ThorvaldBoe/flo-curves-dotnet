using FloCurves.Geometry;

namespace FloCurves.V0_8_0.Line;

/// <summary>A dimension-independent line contract corresponding to the pinned Rust Line trait.</summary>
public interface ILine<TSelf, TPoint> : IGeo<TPoint>
    where TSelf : ILine<TSelf, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
{
    static abstract TSelf FromPoints(TPoint startPoint, TPoint endPoint);
    (TPoint Start, TPoint End) Points { get; }

    TPoint PointAtPos(double t)
    {
        var (start, end) = Points;
        return start + (end - start) * t;
    }

    double PosForPoint(TPoint point)
    {
        var (start, end) = Points;
        var lineDelta = end - start;
        var pointDelta = point - start;
        for (nuint index = 0; index < TPoint.ComponentCount; index++)
        {
            var lineComponent = lineDelta.GetComponent(index);
            var pointComponent = pointDelta.GetComponent(index);
            if (Math.Abs(lineComponent) > 0.000001d && Math.Abs(pointComponent) > 0.000001d)
                return pointComponent / lineComponent;
        }
        return 0d;
    }
}
