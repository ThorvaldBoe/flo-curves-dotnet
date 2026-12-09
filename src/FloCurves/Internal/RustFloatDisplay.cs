using System.Globalization;

namespace FloCurves.Internal;

internal static class RustFloatDisplay
{
    public static string Format(double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "inf";
        if (double.IsNegativeInfinity(value)) return "-inf";

        var roundTrip = value.ToString("R", CultureInfo.InvariantCulture);
        var exponentIndex = roundTrip.IndexOfAny(['E', 'e']);
        if (exponentIndex < 0) return roundTrip;

        var mantissa = roundTrip.AsSpan(0, exponentIndex);
        var exponent = int.Parse(roundTrip.AsSpan(exponentIndex + 1), NumberStyles.Integer,
            CultureInfo.InvariantCulture);
        var negative = mantissa[0] == '-';
        if (negative) mantissa = mantissa[1..];

        var decimalIndex = mantissa.IndexOf('.');
        var integerDigits = decimalIndex < 0 ? mantissa.Length : decimalIndex;
        var digitCount = mantissa.Length - (decimalIndex < 0 ? 0 : 1);
        var digits = new string(mantissa).Replace(".", string.Empty, StringComparison.Ordinal);
        var decimalPosition = integerDigits + exponent;
        var sign = negative ? "-" : string.Empty;

        if (decimalPosition <= 0)
            return sign + "0." + new string('0', -decimalPosition) + digits;
        if (decimalPosition >= digitCount)
            return sign + digits + new string('0', decimalPosition - digitCount);

        return sign + digits[..decimalPosition] + "." + digits[decimalPosition..];
    }
}