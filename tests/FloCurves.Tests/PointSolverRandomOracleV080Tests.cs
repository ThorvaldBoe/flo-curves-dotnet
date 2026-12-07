using FloCurves.V0_8_0.Bezier;

namespace FloCurves.Tests;

public class PointSolverRandomOracleV080Tests
{
    [Fact]
    public void RandomNonMonotoneNearThresholdAndEndpointCasesMatchPublishedCrateOracle()
    {
        var fixture = OperatingSystem.IsWindows() ? "point-solver-random-2048-rust-0.8.0-windows.csv" : "point-solver-random-2048-rust-0.8.0.csv";
        var rows = File.ReadLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))
            .Skip(1).Select(line => line.Split(',')).ToArray();
        Assert.Equal(2048, rows.Length);

        var mismatches = new List<string>();
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            Assert.Equal(index, int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture));
            var start = new Coord2(Parse(row[2]), Parse(row[3]));
            var control1 = new Coord2(Parse(row[4]), Parse(row[5]));
            var control2 = new Coord2(Parse(row[6]), Parse(row[7]));
            var end = new Coord2(Parse(row[8]), Parse(row[9]));
            var target = new Coord2(Parse(row[10]), Parse(row[11]));
            var curve = Curve<Coord2>.FromPoints(start, (control1, control2), end);
            var solved = curve.TForPoint(target);
            var caseLabel = $"case={row[0]}, mode={row[1]}";
            if (row[12] == "none")
            {
                if (solved is not null) mismatches.Add($"{caseLabel}: Rust=None, C#={solved.Value:R}");
                continue;
            }

            var rustT = Parse(row[12]);
            if (!solved.HasValue)
            {
                mismatches.Add($"{caseLabel}: Rust={rustT:R}, C#=None");
                continue;
            }

            if (Math.Abs(solved.Value - rustT) > 1e-10d)
                mismatches.Add($"{caseLabel}: Rust={rustT:R}, C#={solved.Value:R}");
        }

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches.Take(30)));
    }

    private static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
