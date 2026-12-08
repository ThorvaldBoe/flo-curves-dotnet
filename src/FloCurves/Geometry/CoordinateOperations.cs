using FloCurves.Geometry;

namespace FloCurves;

public static class CoordinateOperations
{
    public static (double X, double Y) Coords<TCoordinate>(this TCoordinate point)
        where TCoordinate : struct, ICoordinate2D<TCoordinate> => (point.X, point.Y);

    public static TCoordinate UnitVector<TCoordinate>() where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        if (TCoordinate.ComponentCount == 0) throw new InvalidOperationException("A zero-dimensional coordinate has no unit vector.");
        var componentCount = checked((int)TCoordinate.ComponentCount);
        Span<double> components = componentCount <= 16
            ? stackalloc double[componentCount]
            : new double[componentCount];
        components.Clear();
        components[0] = 1d;
        return TCoordinate.FromComponents(components);
    }

    public static TCoordinate UnitVectorAtAngle<TCoordinate>(double radians) where TCoordinate : struct, IVectorCoordinate2D<TCoordinate>
        => TCoordinate.FromComponents(stackalloc double[2] { Math.Cos(radians), Math.Sin(radians) });

    public static double Dot<TCoordinate>(this TCoordinate point, TCoordinate other)
        where TCoordinate : struct, ICoordinate<TCoordinate>
        => point.Dot(other);

    public static double Magnitude<TCoordinate>(this TCoordinate point)
        where TCoordinate : struct, ICoordinate<TCoordinate> => point.Magnitude();

    public static double DistanceTo<TCoordinate>(this TCoordinate point, TCoordinate other)
        where TCoordinate : struct, ICoordinate<TCoordinate> => point.DistanceTo(other);

    public static TCoordinate ToUnitVector<TCoordinate>(this TCoordinate point)
        where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        var magnitude = point.Magnitude();
        return magnitude == 0d ? TCoordinate.Origin : point * (1d / magnitude);
    }

    public static bool IsNaN<TCoordinate>(this TCoordinate point)
        where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        for (nuint index = 0; index < TCoordinate.ComponentCount; index++)
            if (double.IsNaN(point.GetComponent(index))) return true;
        return false;
    }

    public static TCoordinate Round<TCoordinate>(this TCoordinate point, double accuracy)
        where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        var componentCount = checked((int)TCoordinate.ComponentCount);
        Span<double> components = componentCount <= 16
            ? stackalloc double[componentCount]
            : new double[componentCount];
        for (nuint index = 0; index < TCoordinate.ComponentCount; index++)
            components[checked((int)index)] = Math.Round(point.GetComponent(index) / accuracy, MidpointRounding.AwayFromZero) * accuracy;
        return TCoordinate.FromComponents(components);
    }

    public static bool IsNearTo<TCoordinate>(this TCoordinate point, TCoordinate other, double maxDistance)
        where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        var offset = point - other;
        return offset.Dot(offset) <= maxDistance * maxDistance;
    }

    public static IReadOnlyList<TCoordinate> Smooth<TCoordinate>(IReadOnlyList<TCoordinate> points, IReadOnlyList<double> weights)
        where TCoordinate : struct, ICoordinate<TCoordinate>
    {
        var smoothed = new TCoordinate[points.Count];
        var weightOffset = weights.Count / 2;
        for (var index = 0; index < points.Count; index++)
        {
            var result = TCoordinate.Origin;
            var initialPosition = index - weightOffset;
            for (var weightPosition = 0; weightPosition < weights.Count; weightPosition++)
            {
                var sourcePosition = initialPosition + weightPosition;
                var source = sourcePosition < 0 ? points[0]
                    : sourcePosition >= points.Count ? points[^1]
                    : points[sourcePosition];
                result += source * weights[weightPosition];
            }
            smoothed[index] = result;
        }
        return smoothed;
    }
}
