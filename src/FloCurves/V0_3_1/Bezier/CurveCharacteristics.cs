using FloCurves.Geometry;
using V080 = FloCurves.V0_8_0.Bezier;

namespace FloCurves.V0_3_1.Bezier;

public enum CurveCategory
{
    Point,
    Linear,
    Arch,
    SingleInflectionPoint,
    DoubleInflectionPoint,
    Parabolic,
    Cusp,
    Loop
}

public enum CurveFeatureKind
{
    Point,
    Linear,
    Arch,
    SingleInflectionPoint,
    DoubleInflectionPoint,
    Parabolic,
    Cusp,
    Loop
}

public readonly record struct CurveFeatures(CurveFeatureKind Kind, double FirstT = 0d, double SecondT = 0d);

internal static class CurveCharacteristics
{
    public static CurveCategory Characterize<TPoint>(Curve<TPoint> curve) where TPoint : ICoordinate2D<TPoint>
        => (CurveCategory)(int)V080.BezierAlgorithms.CharacterizeCurve(ToV080(curve));

    public static CurveFeatures Features<TPoint>(Curve<TPoint> curve, double accuracy) where TPoint : ICoordinate2D<TPoint>
    {
        if (Characterize(curve) == CurveCategory.Loop)
        {
            if (FindSelfIntersectionPoint(curve, accuracy) is { } loop)
                return new(CurveFeatureKind.Loop, loop.FirstT, loop.SecondT);
            return new(CurveFeatureKind.Arch);
        }

        var features = V080.BezierAlgorithms.FeaturesForCurve(ToV080(curve), accuracy);
        return new((CurveFeatureKind)(int)features.Kind, features.FirstT, features.SecondT);
    }

    public static (double FirstT, double SecondT)? FindSelfIntersectionPoint<TPoint>(Curve<TPoint> curve, double accuracy)
        where TPoint : ICoordinate2D<TPoint>
    {
        if (Characterize(curve) != CurveCategory.Loop) return null;
        if (EqualityComparer<TPoint>.Default.Equals(curve.StartPoint, curve.EndPoint)) return (0d, 1d);
        return FindIntersectionPointInLoop(new CurveSection<TPoint>(curve, 0d, 1d), accuracy);
    }

    private static (double FirstT, double SecondT)? FindIntersectionPointInLoop<TPoint>(CurveSection<TPoint> section, double accuracy)
        where TPoint : ICoordinate2D<TPoint>
    {
        var left = section.Subsection(0d, 0.5d);
        var right = section.Subsection(0.5d, 1d);
        var leftType = Characterize(left.ToCurve());
        var rightType = Characterize(right.ToCurve());

        if (leftType == CurveCategory.Loop && rightType == CurveCategory.Loop)
            throw new NotSupportedException("The pinned Rust implementation does not support splitting a loop at its intersection point.");
        if (leftType == CurveCategory.Loop) return FindIntersectionPointInLoop(left, accuracy);
        if (rightType == CurveCategory.Loop) return FindIntersectionPointInLoop(right, accuracy);

        var intersections = BezierAlgorithms.CurveIntersectsCurveClip(left.ToCurve(), right.ToCurve(), accuracy);
        if (intersections.Count == 0 && left.StartPoint.DistanceTo(right.EndPoint) <= Math.Abs(accuracy))
            return (left.TForT(0d), right.TForT(1d));
        if (intersections.Count == 1)
        {
            var intersection = intersections[0];
            return (left.TForT(intersection.FirstT), right.TForT(intersection.SecondT));
        }
        foreach (var intersection in intersections)
            if (intersection.FirstT < 1d && intersection.SecondT > 0d)
                return (left.TForT(intersection.FirstT), right.TForT(intersection.SecondT));
        return null;
    }

    private static V080.Curve<TPoint> ToV080<TPoint>(Curve<TPoint> curve) where TPoint : ICoordinate<TPoint>
        => V080.Curve<TPoint>.FromPoints(curve.StartPoint, curve.ControlPoints, curve.EndPoint);
}
