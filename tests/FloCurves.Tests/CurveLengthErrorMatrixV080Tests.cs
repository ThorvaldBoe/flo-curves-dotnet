using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class CurveLengthErrorMatrixV080Tests
{
    [Theory]
    [MemberData(nameof(Cases))]
    public void CurveLengthMatchesPinnedRustAcrossErrorAndScaleCases(int caseId, Curve<Coord2> curve, double maxError)
    {
        var line = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "curve-length-error-matrix-0.8.0.csv"))
            .Single(line =>
            {
                var columns = line.Split(',');
                return columns.Length == 4
                    && columns[0] == "case"
                    && int.Parse(columns[1], System.Globalization.CultureInfo.InvariantCulture) == caseId
                    && double.Parse(columns[2], System.Globalization.CultureInfo.InvariantCulture) == maxError;
            });
        var expected = double.Parse(line.Split(',')[3], System.Globalization.CultureInfo.InvariantCulture);
        var actual = curve.CurveLength(maxError);

        Assert.InRange(Math.Abs(actual - expected), 0d, 1e-8);
    }

    public static IEnumerable<object[]> Cases()
    {
        yield return new object[] { 0, SCurve(1d, 0d, 0d), 1000d };
        yield return new object[] { 0, SCurve(1d, 0d, 0d), 10d };
        yield return new object[] { 0, SCurve(1d, 0d, 0d), 0.5d };
        yield return new object[] { 0, SCurve(1d, 0d, 0d), 0.01d };
        yield return new object[] { 0, SCurve(1d, 0d, 0d), 1e-4d };
        yield return new object[] { 1, SCurve(1d, 0d, 0d).Reverse(), 0.01d };

        var point = new Coord2(3d, 4d);
        yield return new object[] { 2, Curve<Coord2>.FromPoints(point, (point, point), point), 0.1d };
        yield return new object[] { 3, SCurve(1e-8d, 0d, 0d), 1e-12d };
        yield return new object[] { 3, SCurve(1e-8d, 0d, 0d), 1e-10d };
        yield return new object[] { 4, SCurve(1e3d, 1e9d, -2e9d), 0.5d };
    }

    private static Curve<Coord2> SCurve(double scale, double tx, double ty)
        => Curve<Coord2>.FromPoints(
            new Coord2(tx, ty),
            (new Coord2(tx, ty + 10d * scale), new Coord2(tx + 10d * scale, ty - 10d * scale)),
            new Coord2(tx + 10d * scale, ty));
}
