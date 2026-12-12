using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_3_1.Bezier;

/// <summary>Generic curve factory adapters for the pinned 0.3.1 offset and deformation APIs.</summary>
public static partial class CurveOffset
{
    /// <summary>Offsets a curve represented by a caller-provided curve factory.</summary>
    /// <exception cref="ArgumentException">The curve contains a non-finite coordinate.</exception>
    public static IReadOnlyList<TCurve> Offset<TCurve, TPoint>(TCurve curve, double initialOffset, double finalOffset)
        where TCurve : IBezierCurveFactory<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => OffsetCore<TCurve, TPoint>(curve, initialOffset, finalOffset);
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
