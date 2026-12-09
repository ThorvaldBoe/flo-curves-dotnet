using FloCurves.Geometry;
using FloCurves.Internal;

namespace FloCurves.V0_8_0.Bezier;

public static class BezierAlgorithms
{
    public static (double A, double B, double C, double D) BezierCoefficients<TPoint>(nuint dimension, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
        => CubicBezierGeometry.BezierCoefficients(dimension, w1, w2, w3, w4);

    public static (double A, double B, double C, double D) BezierCoefficients<TPoint>(int dimension, TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (dimension < 0) throw new ArgumentOutOfRangeException(nameof(dimension));
        return BezierCoefficients((nuint)dimension, w1, w2, w3, w4);
    }
    public static TPoint Basis<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierCore.Basis(t, w1, w2, w3, w4);
    public static TPoint DeCasteljau2<TPoint>(double t, TPoint w1, TPoint w2) where TPoint : struct, ICoordinate<TPoint> => CubicBezierCore.DeCasteljau2(t, w1, w2);
    public static TPoint DeCasteljau3<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3) where TPoint : struct, ICoordinate<TPoint> => CubicBezierCore.DeCasteljau3(t, w1, w2, w3);
    public static TPoint DeCasteljau4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierCore.DeCasteljau4(t, w1, w2, w3, w4);
    public static double Basis(double t, double w1, double w2, double w3, double w4)
    {
        var oneMinusT = 1d - t;
        return w1 * oneMinusT * oneMinusT * oneMinusT
            + w2 * 3d * oneMinusT * oneMinusT * t
            + w3 * 3d * oneMinusT * t * t
            + w4 * t * t * t;
    }
    public static double DeCasteljau2(double t, double w1, double w2) => w1 * (1d - t) + w2 * t;
    public static double DeCasteljau3(double t, double w1, double w2, double w3)
        => DeCasteljau2(t, DeCasteljau2(t, w1, w2), DeCasteljau2(t, w2, w3));
    public static double DeCasteljau4(double t, double w1, double w2, double w3, double w4)
        => DeCasteljau2(t, DeCasteljau3(t, w1, w2, w3), DeCasteljau3(t, w2, w3, w4));
    public static ((double Start, double Control1, double Control2, double End) Left, (double Start, double Control1, double Control2, double End) Right) Subdivide4(double t, double w1, double w2, double w3, double w4)
    {
        var p01 = DeCasteljau2(t, w1, w2);
        var p12 = DeCasteljau2(t, w2, w3);
        var p23 = DeCasteljau2(t, w3, w4);
        var p012 = DeCasteljau2(t, p01, p12);
        var p123 = DeCasteljau2(t, p12, p23);
        var point = DeCasteljau2(t, p012, p123);
        return ((w1, p01, p012, point), (point, p123, p23, w4));
    }
    public static (double First, double Second, double Third) Derivative4(double w1, double w2, double w3, double w4)
        => (3d * (w2 - w1), 3d * (w3 - w2), 3d * (w4 - w3));
    public static (double First, double Second) Derivative3(double w1, double w2, double w3)
        => (2d * (w2 - w1), 2d * (w3 - w2));
    public static double Derivative2(double w1, double w2) => w2 - w1;
    public static ((TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Left, (TPoint Start, TPoint Control1, TPoint Control2, TPoint End) Right) Subdivide4<TPoint>(double t, TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierCore.Subdivide4(t, w1, w2, w3, w4);
    public static (TPoint First, TPoint Second, TPoint Third) Derivative4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierGeometry.Derivative4(w1, w2, w3, w4);
    public static (TPoint First, TPoint Second) Derivative3<TPoint>(TPoint w1, TPoint w2, TPoint w3) where TPoint : struct, ICoordinate<TPoint> => CubicBezierGeometry.Derivative3(w1, w2, w3);
    public static TPoint Derivative2<TPoint>(TPoint w1, TPoint w2) where TPoint : struct, ICoordinate<TPoint> => CubicBezierGeometry.Derivative2(w1, w2);
    public static double? SolveCurveForTAlongAxis<TPoint>(Curve<TPoint> curve, TPoint point, double accuracy) where TPoint : struct, ICoordinate<TPoint>
        => curve.TForPointAlongAxis(point, accuracy);
    public static IReadOnlyList<double> SolveBasisForT(double w1, double w2, double w3, double w4, double point)
    {
        var roots = BezierPointSolver.SolveBasisForT(w1, w2, w3, w4, point);
        roots.RemoveAll(root => !(root > 0d && root < 1d));
        const double tinyT = 1e-6d;
        if (w1 == point)
        {
            roots.RemoveAll(root => root <= tinyT);
            roots.Insert(0, 0d);
        }
        if (w4 == point)
        {
            roots.RemoveAll(root => root >= 1d - tinyT);
            roots.Add(1d);
        }
        return roots;
    }
    public static TPoint DeCasteljauN<TPoint>(double t, IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
        => BezierArbitraryDegree.DeCasteljau(t, points);
    public static (TPoint[] Left, TPoint[] Right) SubdivideN<TPoint>(double t, IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
        => BezierArbitraryDegree.Subdivide(t, points);
    public static TPoint[] PolynomialToBezier<TPoint>(IReadOnlyList<double> coefficients) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierArbitraryDegree.PolynomialToBezier<TPoint>(coefficients);
    public static double FindXInterceptNewtonRaphson(IReadOnlyList<double> points, double estimatedT)
        => BezierArbitraryDegree.FindXInterceptNewtonRaphson(points, estimatedT);
    public static IReadOnlyList<double> FindBezierRoots<TPoint>(IReadOnlyList<TPoint> controlPoints) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierArbitraryDegree.FindRoots(controlPoints);
    public static IReadOnlyList<TPoint> DerivativeN<TPoint>(IReadOnlyList<TPoint> points) where TPoint : struct, ICoordinate<TPoint>
    {
        var result = new TPoint[points.Count - 1];
        for (var index = 0; index < result.Length; index++) result[index] = (points[index + 1] - points[index]) * result.Length;
        return result;
    }
    public static IReadOnlyList<double> SearchBounds4<TPoint>(double minSize, TPoint w1, TPoint w2, TPoint w3, TPoint w4, Func<TPoint, TPoint, bool> match) where TPoint : struct, ICoordinate<TPoint> => CubicBezierSearch.SearchBounds4(minSize, w1, w2, w3, w4, match);
    public static IReadOnlyList<double> SearchBounds4(double minSize, double w1, double w2, double w3, double w4, Func<double, double, bool> match) => CubicBezierSearch.SearchBounds4(minSize, w1, w2, w3, w4, match);
    public static CurveCategory CharacterizeCubicBezier<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CharacterizeCurve(Curve<TPoint>.FromPoints(w1, (w2, w3), w4));
    public static CurveFeatures FeaturesForCubicBezier<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FeaturesForCurve(Curve<TPoint>.FromPoints(w1, (w2, w3), w4), accuracy);
    public static CurveCategory CharacterizeCurve<TPoint>(Curve<TPoint> curve) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveCharacteristics.Characterize<Curve<TPoint>, TPoint>(curve);
    public static CurveFeatures FeaturesForCurve<TPoint>(Curve<TPoint> curve, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveCharacteristics.Features<Curve<TPoint>, TPoint>(curve, accuracy);
    public static (double FirstT, double SecondT)? FindSelfIntersectionPoint<TPoint>(Curve<TPoint> curve, double accuracy)
        where TPoint : struct, IVectorCoordinate2D<TPoint> => CurveCharacteristics.FindSelfIntersectionPoint<Curve<TPoint>, TPoint>(curve, accuracy);
    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsRay<TPoint>(Curve<TPoint> curve, (TPoint Start, TPoint End) line) where TPoint : struct, IVectorCoordinate2D<TPoint> => BezierLineIntersection.IntersectsRay(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, line.Start, line.End, 0.001d);
    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsLine<TPoint>(Curve<TPoint> curve, (TPoint Start, TPoint End) line) where TPoint : struct, IVectorCoordinate2D<TPoint> => BezierLineIntersection.IntersectsLine(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint, line.Start, line.End, 0.001d);
    public static IReadOnlyList<double> FindExtremities<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierGeometry.FindExtremities(w1, w2, w3, w4);
    public static (TPoint Min, TPoint Max) BoundingBox4<TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4) where TPoint : struct, ICoordinate<TPoint> => CubicBezierGeometry.BoundingBox4(w1, w2, w3, w4);
    public static TBounds BoundingBox4<TBounds, TPoint>(TPoint w1, TPoint w2, TPoint w3, TPoint w4)
        where TBounds : IBoundingBox<TBounds, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        var bounds = CubicBezierGeometry.BoundingBox4(w1, w2, w3, w4);
        return TBounds.FromMinMax(bounds.Min, bounds.Max);
    }
    public static ((double Start, double End) First, (double Start, double End) Second)? OverlappingRegion<TPoint>(Curve<TPoint> curve1, Curve<TPoint> curve2) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierOverlap.Find(curve1.StartPoint, curve1.ControlPoints, curve1.EndPoint, curve2.StartPoint, curve2.ControlPoints, curve2.EndPoint,
            curve1.TForPoint, curve2.TForPoint, use080Behavior: true);
    public static IReadOnlyList<(double FirstT, double SecondT)> CurveIntersectsCurveClip<TPoint>(Curve<TPoint> curve1, Curve<TPoint> curve2, double accuracy) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierCurveCurveIntersection.Intersections(curve1.StartPoint, curve1.ControlPoints.Control1, curve1.ControlPoints.Control2, curve1.EndPoint,
            curve2.StartPoint, curve2.ControlPoints.Control1, curve2.ControlPoints.Control2, curve2.EndPoint, accuracy, use080Behavior: true);

    public static double? SolveCurveForTAlongAxis<TCurve, TPoint>(TCurve curve, TPoint point, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
        => BezierPointSolver.SolveCurveForT(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2,
            curve.EndPoint, point, curve.PointAtPos, accuracy, use031Behavior: false);

    public static CurveCategory CharacterizeCurve<TCurve, TPoint>(TCurve curve)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveCharacteristics.Characterize<TCurve, TPoint>(curve);

    public static CurveFeatures FeaturesForCurve<TCurve, TPoint>(TCurve curve, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveCharacteristics.Features<TCurve, TPoint>(curve, accuracy);

    public static (double FirstT, double SecondT)? FindSelfIntersectionPoint<TCurve, TPoint>(TCurve curve, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveCharacteristics.FindSelfIntersectionPoint<TCurve, TPoint>(curve, accuracy);

    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsRay<TCurve, TPoint>(
        TCurve curve, (TPoint Start, TPoint End) line)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierLineIntersection.IntersectsRay(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2,
            curve.EndPoint, line.Start, line.End, 0.001d);

    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsRay<TCurve, TLine, TPoint>(
        TCurve curve, TLine line)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TLine : FloCurves.V0_8_0.Line.ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveIntersectsRay(curve, line.Points);

    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsLine<TCurve, TPoint>(
        TCurve curve, (TPoint Start, TPoint End) line)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierLineIntersection.IntersectsLine(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2,
            curve.EndPoint, line.Start, line.End, 0.001d);

    public static IReadOnlyList<(double CurveT, double LineT, TPoint Point)> CurveIntersectsLine<TCurve, TLine, TPoint>(
        TCurve curve, TLine line)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TLine : FloCurves.V0_8_0.Line.ILine<TLine, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => CurveIntersectsLine(curve, line.Points);

    public static ((double Start, double End) First, (double Start, double End) Second)? OverlappingRegion<TCurve1, TCurve2, TPoint>(
        TCurve1 curve1, TCurve2 curve2)
        where TCurve1 : IBezierCurve<TCurve1, TPoint>
        where TCurve2 : IBezierCurve<TCurve2, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => BezierOverlap.Find(curve1.StartPoint, curve1.ControlPoints, curve1.EndPoint,
            curve2.StartPoint, curve2.ControlPoints, curve2.EndPoint,
            point => curve1.TForPoint(point), point => curve2.TForPoint(point), use080Behavior: true,
            (t1, t2) => SectionControlPoints<TCurve1, TPoint>(curve1, t1, t2),
            (t1, t2) => SectionControlPoints<TCurve2, TPoint>(curve2, t1, t2));

    private static (TPoint Control1, TPoint Control2) SectionControlPoints<TCurve, TPoint>(TCurve curve, double t1, double t2)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (t2 < t1)
        {
            var controls = curve.Section(t2, t1).ControlPoints;
            return (controls.Control2, controls.Control1);
        }
        return curve.Section(t1, t2).ControlPoints;
    }

    public static IReadOnlyList<(double FirstT, double SecondT)> CurveIntersectsCurveClip<TCurve, TPoint>(
        TCurve curve1, TCurve curve2, double accuracy)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var first = curve1.Section(0d, 1d);
        var second = curve2.Section(0d, 1d);
        return BezierCurveCurveIntersection.Intersections(first.StartPoint, first.ControlPoints.Control1,
            first.ControlPoints.Control2, first.EndPoint, second.StartPoint, second.ControlPoints.Control1,
            second.ControlPoints.Control2, second.EndPoint, accuracy, use080Behavior: true);
    }

    /// <summary>Finds the parameter of the closest point on the curve using the 0.8.0 Bernstein root-finder.</summary>
    public static double NearestPointOnCurve<TPoint>(Curve<TPoint> curve, TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FloCurves.Internal.BezierNearestPoint.Find(
            new(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint), point, curve.PointAtPos);

    /// <summary>Finds the closest point parameter on any compatible curve using the 0.8.0 Bernstein root finder.</summary>
    public static double NearestPointOnCurve<TCurve, TPoint>(TCurve curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => NearestPointOnCurveBezierRootFinder(curve, point);

    /// <summary>Finds a nearby closest-point parameter using Newton-Raphson from endpoint and midpoint seeds.</summary>
    public static double NearestPointOnCurveNewtonRaphson<TPoint>(Curve<TPoint> curve, TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var bestT = 0.5d;
        var bestDistance = double.MaxValue;
        var features = FeaturesForCurve(curve, 0.01d);
        var seeds = features.Kind switch
        {
            CurveFeatureKind.SingleInflectionPoint => new[] { 0d, features.FirstT / 2d, (1d - features.FirstT) / 2d + features.FirstT, 1d },
            CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop => new[]
            {
                0d,
                features.FirstT / 2d,
                (features.SecondT - features.FirstT) / 2d + features.FirstT,
                (1d - features.SecondT) / 2d + features.SecondT,
                1d
            },
            _ => new[] { 0d, 0.5d, 1d }
        };
        foreach (var seed in seeds)
        {
            var t = NearestPointOnCurveNewtonRaphsonWithEstimate(curve, point, seed, 12);
            var offset = point - curve.PointAtPos(t);
            var distance = offset.Dot(offset);
            if (distance < bestDistance) (bestT, bestDistance) = (t, distance);
        }
        return bestT;
    }

    /// <summary>Finds a nearby closest-point parameter on any compatible curve using Newton-Raphson seeds from its features.</summary>
    public static double NearestPointOnCurveNewtonRaphson<TCurve, TPoint>(TCurve curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        var bestT = 0.5d;
        var bestDistance = double.MaxValue;
        var features = FeaturesForCurve<TCurve, TPoint>(curve, 0.01d);
        var seeds = features.Kind switch
        {
            CurveFeatureKind.SingleInflectionPoint => new[] { 0d, features.FirstT / 2d, (1d - features.FirstT) / 2d + features.FirstT, 1d },
            CurveFeatureKind.DoubleInflectionPoint or CurveFeatureKind.Loop => new[]
            {
                0d,
                features.FirstT / 2d,
                (features.SecondT - features.FirstT) / 2d + features.FirstT,
                (1d - features.SecondT) / 2d + features.SecondT,
                1d
            },
            _ => new[] { 0d, 0.5d, 1d }
        };

        foreach (var seed in seeds)
        {
            var t = NearestPointOnCurveNewtonRaphsonWithEstimate<TCurve, TPoint>(curve, point, seed, 12);
            var offset = point - curve.PointAtPos(t);
            var distance = offset.Dot(offset);
            if (distance < bestDistance) (bestT, bestDistance) = (t, distance);
        }
        return bestT;
    }

    /// <summary>Refines a closest-point parameter estimate with Newton-Raphson iterations.</summary>
    public static double NearestPointOnCurveNewtonRaphsonWithEstimate<TPoint>(Curve<TPoint> curve, TPoint point, double estimatedT, nuint numIterations) where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        const double epsilon = 1e-8d;
        var q1 = curve.StartPoint;
        var q2 = curve.ControlPoints.Control1;
        var q3 = curve.ControlPoints.Control2;
        var q4 = curve.EndPoint;
        var qn1 = (q2 - q1) * 3d;
        var qn2 = (q3 - q2) * 3d;
        var qn3 = (q4 - q3) * 3d;
        var qnn1 = (qn2 - qn1) * 2d;
        var qnn2 = (qn3 - qn2) * 2d;
        for (nuint iteration = 0; iteration < numIterations; iteration++)
        {
            var qt = CubicBezierCore.DeCasteljau4(estimatedT, q1, q2, q3, q4);
            var qnt = CubicBezierCore.DeCasteljau3(estimatedT, qn1, qn2, qn3);
            var qnnt = CubicBezierCore.DeCasteljau2(estimatedT, qnn1, qnn2);
            var offset = qt - point;
            var numerator = offset.Dot(qnt);
            var denominator = qnt.Dot(qnt) + offset.Dot(qnnt);
            if (Math.Abs(numerator) < epsilon || denominator == 0d) return RustFloatMath.Min(RustFloatMath.Max(estimatedT, 0d), 1d);
            estimatedT -= numerator / denominator;
        }
        return RustFloatMath.Min(RustFloatMath.Max(estimatedT, 0d), 1d);
    }

    public static double NearestPointOnCurveNewtonRaphsonWithEstimate<TPoint>(Curve<TPoint> curve, TPoint point, double estimatedT, int numIterations)
        where TPoint : struct, IVectorCoordinate2D<TPoint>
    {
        if (numIterations < 0) throw new ArgumentOutOfRangeException(nameof(numIterations));
        return NearestPointOnCurveNewtonRaphsonWithEstimate(curve, point, estimatedT, (nuint)numIterations);
    }

    /// <summary>Refines a closest-point parameter estimate on any compatible curve with Newton-Raphson iterations.</summary>
    public static double NearestPointOnCurveNewtonRaphsonWithEstimate<TCurve, TPoint>(
        TCurve curve, TPoint point, double estimatedT, nuint numIterations)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        const double epsilon = 1e-8d;
        var q1 = curve.StartPoint;
        var q2 = curve.ControlPoints.Control1;
        var q3 = curve.ControlPoints.Control2;
        var q4 = curve.EndPoint;
        var qn1 = (q2 - q1) * 3d;
        var qn2 = (q3 - q2) * 3d;
        var qn3 = (q4 - q3) * 3d;
        var qnn1 = (qn2 - qn1) * 2d;
        var qnn2 = (qn3 - qn2) * 2d;
        for (nuint iteration = 0; iteration < numIterations; iteration++)
        {
            var qt = CubicBezierCore.DeCasteljau4(estimatedT, q1, q2, q3, q4);
            var qnt = CubicBezierCore.DeCasteljau3(estimatedT, qn1, qn2, qn3);
            var qnnt = CubicBezierCore.DeCasteljau2(estimatedT, qnn1, qnn2);
            var offset = qt - point;
            var numerator = offset.Dot(qnt);
            var denominator = qnt.Dot(qnt) + offset.Dot(qnnt);
            if (Math.Abs(numerator) < epsilon || denominator == 0d)
                return RustFloatMath.Min(RustFloatMath.Max(estimatedT, 0d), 1d);
            estimatedT -= numerator / denominator;
        }
        return RustFloatMath.Min(RustFloatMath.Max(estimatedT, 0d), 1d);
    }

    public static double NearestPointOnCurveNewtonRaphsonWithEstimate<TCurve, TPoint>(
        TCurve curve, TPoint point, double estimatedT, int numIterations)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, ICoordinate<TPoint>
    {
        if (numIterations < 0) throw new ArgumentOutOfRangeException(nameof(numIterations));
        return NearestPointOnCurveNewtonRaphsonWithEstimate<TCurve, TPoint>(
            curve, point, estimatedT, (nuint)numIterations);
    }

    /// <summary>Finds the closest point parameter using the pinned Graphics Gems Bézier root finder.</summary>
    public static double NearestPointOnCurveBezierRootFinder<TPoint>(Curve<TPoint> curve, TPoint point) where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FloCurves.Internal.BezierNearestPoint.Find(
            new(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint), point, curve.PointAtPos);

    /// <summary>Finds the closest point parameter on any compatible curve using the pinned Graphics Gems root finder.</summary>
    public static double NearestPointOnCurveBezierRootFinder<TCurve, TPoint>(TCurve curve, TPoint point)
        where TCurve : IBezierCurve<TCurve, TPoint>
        where TPoint : struct, IVectorCoordinate2D<TPoint>
        => FloCurves.Internal.BezierNearestPoint.Find(
            new(curve.StartPoint, curve.ControlPoints.Control1, curve.ControlPoints.Control2, curve.EndPoint), point, curve.PointAtPos);
}
