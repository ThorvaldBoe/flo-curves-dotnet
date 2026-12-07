using System.Numerics;

namespace FloCurves.Geometry;

public interface ICoordinate<TSelf> :
    IAdditionOperators<TSelf, TSelf, TSelf>,
    ISubtractionOperators<TSelf, TSelf, TSelf>,
    IMultiplyOperators<TSelf, double, TSelf>,
    IEqualityOperators<TSelf, TSelf, bool>
    where TSelf : struct, ICoordinate<TSelf>
{
    static abstract int ComponentCount { get; }
    static abstract TSelf Origin { get; }
    static abstract TSelf FromComponents(ReadOnlySpan<double> components);
    static abstract TSelf FromBiggestComponents(TSelf first, TSelf second);
    static abstract TSelf FromSmallestComponents(TSelf first, TSelf second);
    double GetComponent(int index);

    double Dot(TSelf other)
    {
        var result = 0d;
        for (var index = 0; index < TSelf.ComponentCount; index++)
            result += GetComponent(index) * other.GetComponent(index);
        return result;
    }

    double Magnitude() => Math.Sqrt(Dot((TSelf)this));

    double DistanceTo(TSelf other)
    {
        var offset = (TSelf)this - other;
        return Math.Sqrt(offset.Dot(offset));
    }
}

public interface ICoordinate2D<TSelf> : ICoordinate<TSelf>
    where TSelf : struct, ICoordinate2D<TSelf>
{
    double X { get; }
    double Y { get; }

    (double X, double Y) Coords() => (X, Y);
}

/// <summary>A coordinate with three components. It intentionally does not imply the 2D-only interface.</summary>
public interface ICoordinate3D<TSelf> : ICoordinate<TSelf>
    where TSelf : struct, ICoordinate3D<TSelf>
{
    double X { get; }
    double Y { get; }
    double Z { get; }
}
