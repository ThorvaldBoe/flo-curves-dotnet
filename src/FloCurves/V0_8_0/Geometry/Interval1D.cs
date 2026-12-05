namespace FloCurves.V0_8_0.Geometry;

/// <summary>A half-open interval in one-dimensional space: Start is included and End is excluded.</summary>
public readonly record struct Interval1D(double Start, double End)
{
    public bool IsEmpty => Start >= End;
    public bool Contains(double point) => Start <= point && point < End;
}
