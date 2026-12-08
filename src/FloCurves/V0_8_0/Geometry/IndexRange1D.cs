namespace FloCurves.V0_8_0.Geometry;

/// <summary>A half-open range of native-width integer sample indices.</summary>
public readonly record struct IndexRange1D(nuint Start, nuint End)
{
    public bool IsEmpty => Start >= End;
    public bool Contains(nuint index) => Start <= index && index < End;
}
