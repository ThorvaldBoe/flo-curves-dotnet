using FloCurves.Geometry;

namespace FloCurves.Internal;

internal static class CurveDeformationGeometry
{
    internal static (TPoint Control1, TPoint Control2) MovePoint<TPoint>(
        TPoint start, TPoint control1, TPoint control2, TPoint end, double t, TPoint offset)
        where TPoint : struct, ICoordinate<TPoint>
    {
        var oneMinusT = 1d - t;
        var oneMinusTCubed = oneMinusT * oneMinusT * oneMinusT;
        var tCubed = t * t * t;
        var u = oneMinusTCubed / (tCubed + oneMinusTCubed);
        var fixedPoint = start * u + end * (1d - u);

        var n1 = start * oneMinusT + control1 * t;
        var n2 = control1 * oneMinusT + control2 * t;
        var n3 = control2 * oneMinusT + end * t;
        var nn1 = n1 * oneMinusT + n2 * t;
        var nn2 = n2 * oneMinusT + n3 * t;
        var point = nn1 * oneMinusT + nn2 * t;
        var movedPoint = point + offset;
        var movedNn1 = nn1 + offset;
        var movedNn2 = nn2 + offset;

        var ratio = Math.Abs((tCubed + oneMinusTCubed) / (tCubed + oneMinusTCubed - 1d));
        var movedN2 = (movedPoint - fixedPoint) * ratio + movedPoint;
        var movedN1 = (movedN2 * t - movedNn1) * (1d / (t - 1d));
        var movedN3 = (movedN2 * -1d + movedN2 * t + movedNn2) * (1d / t);
        var newControl1 = (start * -1d + start * t + movedN1) * (1d / t);
        var newControl2 = (end * t - movedN3) * (1d / (t - 1d));
        return (newControl1, newControl2);
    }
}
