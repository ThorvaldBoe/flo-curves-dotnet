namespace FloCurves.Internal;

/// <summary>Floating-point operations whose Rust semantics differ from the default .NET helpers.</summary>
internal static class RustFloatMath
{
    internal static int TotalCompare(double first, double second)
    {
        static long Key(double value)
        {
            var bits = BitConverter.DoubleToInt64Bits(value);
            return bits ^ ((bits >> 63) & long.MaxValue);
        }

        return Key(first).CompareTo(Key(second));
    }

    internal static int PartialCompareOrEqual(double first, double second)
        => double.IsNaN(first) || double.IsNaN(second) ? 0 : first.CompareTo(second);

    internal static double Min(double first, double second)
        => double.IsNaN(first) ? second : double.IsNaN(second) ? first : Math.Min(first, second);

    internal static double Max(double first, double second)
        => double.IsNaN(first) ? second : double.IsNaN(second) ? first : Math.Max(first, second);

    internal static double Signum(double value)
        => double.IsNaN(value) ? double.NaN : double.IsNegative(value) ? -1d : 1d;

    /// <summary>Matches Rust's saturating float-to-integer cast after <c>f64::signum()</c>.</summary>
    internal static int SignumAsInt(double value)
        => double.IsNaN(value) ? 0 : double.IsNegative(value) ? -1 : 1;
}
