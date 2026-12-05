using System.Numerics;

namespace FloCurves.Geometry;

public interface ICoordinate<TSelf> :
    IAdditionOperators<TSelf, TSelf, TSelf>,
    ISubtractionOperators<TSelf, TSelf, TSelf>,
    IMultiplyOperators<TSelf, double, TSelf>,
    IEqualityOperators<TSelf, TSelf, bool>
    where TSelf : ICoordinate<TSelf>
{
    static abstract int ComponentCount { get; }
    static abstract TSelf Origin { get; }
    static abstract TSelf FromComponents(ReadOnlySpan<double> components);
    static abstract TSelf FromBiggestComponents(TSelf first, TSelf second);
    static abstract TSelf FromSmallestComponents(TSelf first, TSelf second);
    double GetComponent(int index);
}

public interface ICoordinate2D<TSelf> : ICoordinate<TSelf>
    where TSelf : ICoordinate2D<TSelf>
{
    double X { get; }
    double Y { get; }
}

/// <summary>A coordinate with three components. It intentionally does not imply the 2D-only interface.</summary>
public interface ICoordinate3D<TSelf> : ICoordinate<TSelf>
    where TSelf : ICoordinate3D<TSelf>
{
    double X { get; }
    double Y { get; }
    double Z { get; }
}
