using FloCurves.V0_8_0.Bezier;
using Path080 = FloCurves.V0_8_0.Bezier.Path;

namespace FloCurves.Tests.Path;

public class PathIntersectsRayOracleV080Tests
{
    [Fact]
    public void PathRayTupleMatrixMatchesPublished080RustOutput()
    {
        var zigzag = Path080.BezierPathBuilder<Coord2>.Start(new(-1d, -2d))
            .LineTo(new(0d, 2d))
            .LineTo(new(1d, -2d))
            .LineTo(new(2d, 2d))
            .LineTo(new(3d, -2d))
            .Build();
        var horizontal = Path080.BezierPathBuilder<Coord2>.Start(new(0d, 0d))
            .LineTo(new(4d, 0d))
            .Build();

        var cases = new Dictionary<string, (Path080.IBezierPath<Coord2> Path, Coord2 Start, Coord2 End)>
        {
            ["multi_section_forward"] = (zigzag, new(-2d, 0d), new(4d, 0d)),
            ["multi_section_reversed"] = (zigzag, new(4d, 0d), new(-2d, 0d)),
            ["query_start_endpoint"] = (horizontal, new(0d, 0d), new(0d, 1d)),
            ["query_end_endpoint"] = (horizontal, new(0d, -1d), new(0d, 0d)),
            ["zero_length_query"] = (horizontal, new(2d, 0d), new(2d, 0d))
        };

        var fixture = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "path-intersects-ray-0.8.0.csv"));
        var expected = new Dictionary<string, List<(nuint Section, ulong CurveT, ulong LineT)>>();
        var counts = new Dictionary<string, int>();
        foreach (var row in fixture)
        {
            var fields = row.Split(',');
            if (fields[0] == "case")
            {
                counts.Add(fields[1], int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture));
                expected.Add(fields[1], []);
            }
            else
            {
                Assert.Equal("hit", fields[0]);
                expected[fields[1]].Add((
                    nuint.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                    ulong.Parse(fields[4], System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture),
                    ulong.Parse(fields[5], System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture)));
            }
        }

        Assert.Equal(cases.Keys.Order(), counts.Keys.Order());
        foreach (var (name, (path, start, end)) in cases)
        {
            var actual = Path080.PathAlgorithms.IntersectsRay(path, start, end);
            Assert.Equal(counts[name], actual.Count);
            Assert.Equal(expected[name].Count, actual.Count);
            for (var hitIndex = 0; hitIndex < actual.Count; hitIndex++)
            {
                Assert.Equal(expected[name][hitIndex].Section, actual[hitIndex].SegmentIndex);
                Assert.Equal(expected[name][hitIndex].CurveT, BitConverter.DoubleToUInt64Bits(actual[hitIndex].CurveT));
                Assert.Equal(expected[name][hitIndex].LineT, BitConverter.DoubleToUInt64Bits(actual[hitIndex].LineT));
            }
        }
    }
}
