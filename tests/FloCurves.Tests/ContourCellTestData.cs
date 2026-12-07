using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

internal static class ContourCellTestData
{
    public static ContourCell FromValue(byte value)
        => ContourCell.FromCorners((value & 1) != 0, (value & 2) != 0, (value & 4) != 0, (value & 8) != 0);
}
