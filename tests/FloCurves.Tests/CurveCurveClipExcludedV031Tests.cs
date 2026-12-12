using FloCurves;
using V031 = FloCurves.V0_3_1.Bezier;

namespace FloCurves.Tests;

public class CurveCurveClipExcludedV031Tests
{
    [Fact]
    public void ExcludedSourceCasesMatchPinnedReleaseObservations()
    {
        var fixture = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures",
            $"curve-clip-excluded-0.3.1-{(OperatingSystem.IsWindows() ? "windows" : "linux")}.csv");
        var lines = File.ReadAllLines(fixture);
        var cases = new[]
        {
            (Name: "todo_line", First: Line(new Coord2(1d, 5d), new Coord2(3d, 3d)),
                Second: Line(new Coord2(5d, 1d), new Coord2(3d, 3d)), Accuracy: 0.1d),
            (Name: "todo_line_reversed", First: Line(new Coord2(5d, 1d), new Coord2(3d, 3d)),
                Second: Line(new Coord2(1d, 5d), new Coord2(3d, 3d)), Accuracy: 0.1d),
            (Name: "nearby_3", First: V031.Curve<Coord2>.FromPoints(
                    new Coord2(304.6919250488281, 880.6288452148438),
                    (new Coord2(304.2330017089844, 879.1104736328125), new Coord2(301.8935546875, 878.1200561523438)),
                    new Coord2(296.8869323730469, 873.9132690429688)),
                Second: V031.Curve<Coord2>.FromPoints(
                    new Coord2(301.61907958984375, 877.5440673828125),
                    (new Coord2(300.2510986328125, 876.6381225585938), new Coord2(298.3997802734375, 875.2341918945313)),
                    new Coord2(296.0204772949219, 873.1698608398438)), Accuracy: 0.01d),
            (Name: "nearby_3_reversed", First: V031.Curve<Coord2>.FromPoints(
                    new Coord2(301.61907958984375, 877.5440673828125),
                    (new Coord2(300.2510986328125, 876.6381225585938), new Coord2(298.3997802734375, 875.2341918945313)),
                    new Coord2(296.0204772949219, 873.1698608398438)),
                Second: V031.Curve<Coord2>.FromPoints(
                    new Coord2(304.6919250488281, 880.6288452148438),
                    (new Coord2(304.2330017089844, 879.1104736328125), new Coord2(301.8935546875, 878.1200561523438)),
                    new Coord2(296.8869323730469, 873.9132690429688)), Accuracy: 0.01d)
        };

        foreach (var testCase in cases)
        {
            var expectedCase = lines.Single(line => line.StartsWith($"case,{testCase.Name},", StringComparison.Ordinal))
                .Split(',');
            var expectedCount = int.Parse(expectedCase[2], System.Globalization.CultureInfo.InvariantCulture);
            var expectedHits = lines.Where(line => line.StartsWith($"hit,{testCase.Name},", StringComparison.Ordinal))
                .Select(line => line.Split(',')).ToArray();
            Assert.Equal(expectedCount, expectedHits.Length);

            var actual = V031.BezierAlgorithms.CurveIntersectsCurveClip(
                testCase.First, testCase.Second, testCase.Accuracy);
            Assert.Equal(expectedCount, actual.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                var expected = expectedHits[index];
                Assert.Equal(index, int.Parse(expected[2], System.Globalization.CultureInfo.InvariantCulture));
                Assert.InRange(Math.Abs(actual[index].FirstT - Parse(expected[3])), 0d, 1e-6d);
                Assert.InRange(Math.Abs(actual[index].SecondT - Parse(expected[4])), 0d, 1e-6d);
                var firstPoint = testCase.First.PointAtPos(actual[index].FirstT);
                var secondPoint = testCase.Second.PointAtPos(actual[index].SecondT);
                Assert.InRange(Math.Abs(firstPoint.X - Parse(expected[5])), 0d, 1e-6d);
                Assert.InRange(Math.Abs(firstPoint.Y - Parse(expected[6])), 0d, 1e-6d);
                Assert.InRange(Math.Abs(secondPoint.X - Parse(expected[7])), 0d, 1e-6d);
                Assert.InRange(Math.Abs(secondPoint.Y - Parse(expected[8])), 0d, 1e-6d);
                Assert.InRange(firstPoint.DistanceTo(secondPoint), 0d, testCase.Accuracy);
            }

            if (testCase.Name.StartsWith("todo_line", StringComparison.Ordinal))
            {
                var hit = Assert.Single(actual);
                Assert.InRange(testCase.First.PointAtPos(hit.FirstT).DistanceTo(new Coord2(3d, 3d)), 0d, 0.1d);
                Assert.InRange(testCase.Second.PointAtPos(hit.SecondT).DistanceTo(new Coord2(3d, 3d)), 0d, 0.1d);
            }
        }
    }

    private static V031.Curve<Coord2> Line(Coord2 start, Coord2 end)
    {
        var delta = end - start;
        return V031.Curve<Coord2>.FromPoints(start,
            (start + delta * 0.3333d, start + delta * 0.6666d), end);
    }

    private static double Parse(string value)
        => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
