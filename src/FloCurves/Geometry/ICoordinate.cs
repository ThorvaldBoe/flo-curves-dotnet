using System.Numerics;

namespace FloCurves.Geometry;

public interface ICoordinate<TSelf> :
    IAdditionOperators<TSelf, TSelf, TSelf>,
    ISubtractionOperators<TSelf, TSelf, TSelf>,
    IMultiplyOperators<TSelf, double, TSelf>,
    IEqualityOperators<TSelf, TSelf, bool>
    where TSelf : struct, ICoordinate<TSelf>
{
    static abstract nuint ComponentCount { get; }
    static abstract TSelf Origin { get; }
    static abstract TSelf FromComponents(ReadOnlySpan<double> components);
    static abstract TSelf FromBiggestComponents(TSelf first, TSelf second);
    static abstract TSelf FromSmallestComponents(TSelf first, TSelf second);
    double GetComponent(nuint index);

    /// <summary>Int-index convenience overload for ordinary .NET callers.</summary>
    double GetComponent(int index)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        return GetComponent((nuint)index);
    }

    double Dot(TSelf other)
    {
        var result = 0d;
        for (nuint index = 0; index < TSelf.ComponentCount; index++)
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

public interface ICoordinate2D<TSelf>
    where TSelf : struct, ICoordinate2D<TSelf>
{
    double X { get; }
    double Y { get; }

    (double X, double Y) Coords() => (X, Y);
}

/// <summary>A coordinate with three components. It intentionally does not imply the 2D-only interface.</summary>
public interface ICoordinate3D<TSelf>
    where TSelf : struct, ICoordinate3D<TSelf>
{
    double X { get; }
    double Y { get; }
    double Z { get; }
}

/// <summary>A 2D coordinate that also supports the algebraic operations used by vector algorithms.</summary>
public interface IVectorCoordinate2D<TSelf> : ICoordinate<TSelf>, ICoordinate2D<TSelf>
    where TSelf : struct, IVectorCoordinate2D<TSelf>
{
    /// <summary>Maps a point and tangent to its 2D normal components; implementers may customize this mapping.</summary>
    static virtual TSelf ToNormal(TSelf point, TSelf tangent)
        => TSelf.FromComponents(stackalloc double[2] { -tangent.Y, tangent.X });
}

/// <summary>A 3D coordinate that also supports the algebraic operations used by vector algorithms.</summary>
public interface IVectorCoordinate3D<TSelf> : ICoordinate<TSelf>, ICoordinate3D<TSelf>
    where TSelf : struct, IVectorCoordinate3D<TSelf>
{
}
