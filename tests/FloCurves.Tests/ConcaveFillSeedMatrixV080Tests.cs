using System.Globalization;
using FloCurves.V0_8_0.Bezier.Path;
using FloCurves.V0_8_0.Rasterize;
using FloCurves.V0_8_0.Vectorize;

namespace FloCurves.Tests;

public sealed class ConcaveFillSeedMatrixV080Tests
{
    [Fact]
    public void SeedsAcrossCShapeArmsNotchAndReflexCornerMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_stem"] = new(12d, 50d),
            ["upper_arm"] = new(50d, 10d),
            ["lower_arm"] = new(50d, 90d),
            ["notch"] = new(50d, 50d),
            ["reflex_vertex_top"] = new(25d, 20d),
            ["near_reflex_inside"] = new(24.999d, 20.001d),
            ["near_reflex_notch"] = new(25.001d, 20.001d),
            ["left_exterior"] = new(-1d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
            new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-c-shape-seeds-0.8.0", expectedSeeds, vertices, 9);
    }

    [WindowsLinuxFact]
    public void ReversedBoundaryWindingAcrossCShapeSeedsMatchesPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_stem"] = new(12d, 50d),
            ["upper_arm"] = new(50d, 10d),
            ["lower_arm"] = new(50d, 90d),
            ["notch"] = new(50d, 50d),
            ["reflex_vertex_top"] = new(25d, 20d),
            ["near_reflex_inside"] = new(24.999d, 20.001d),
            ["near_reflex_notch"] = new(25.001d, 20.001d),
            ["left_exterior"] = new(-1d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(25d, 20d),
            new(25d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-c-shape-reversed-seeds-0.8.0",
            expectedSeeds, vertices.Reverse().ToArray(), 9);
    }

    [Fact]
    public void SeedsAcrossSShapeBandsNotchesAndReflexCornersMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["top_band"] = new(50d, 10d),
            ["left_stem"] = new(10d, 30d),
            ["middle_channel"] = new(50d, 50d),
            ["lower_left_stem"] = new(10d, 70d),
            ["bottom_band"] = new(50d, 90d),
            ["upper_notch"] = new(50d, 30d),
            ["middle_notch"] = new(90d, 50d),
            ["lower_notch"] = new(70d, 70d),
            ["top_reflex_inside"] = new(19.999d, 20.001d),
            ["top_reflex_outside"] = new(20.001d, 20.001d),
            ["middle_reflex_inside"] = new(79.999d, 40.001d),
            ["middle_reflex_outside"] = new(80.001d, 39.999d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(20d, 20d),
            new(20d, 40d), new(80d, 40d), new(80d, 60d), new(30d, 60d),
            new(30d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-s-shape-seeds-0.8.0", expectedSeeds, vertices, 12);
    }

    [WindowsLinuxFact]
    public void SeedsAcrossNarrowStaircaseCorridorsAndReflexVerticesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["corridor_right"] = new(90d, 90d),
            ["corridor_1"] = new(72d, 50d),
            ["corridor_2"] = new(57d, 50d),
            ["corridor_3"] = new(42d, 50d),
            ["corridor_4"] = new(27d, 50d),
            ["reflex_1"] = new(80d, 30d),
            ["reflex_2"] = new(65d, 85d),
            ["reflex_3"] = new(50d, 20d),
            ["reflex_4"] = new(35d, 70d),
            ["near_reflex_1_inside"] = new(79.999d, 30.001d),
            ["near_reflex_2_inside"] = new(65.001d, 84.999d),
            ["near_reflex_3_inside"] = new(50.001d, 20.001d),
            ["near_reflex_4_inside"] = new(34.999d, 69.999d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 100d),
            new(80d, 100d), new(80d, 30d), new(65d, 30d),
            new(65d, 85d), new(50d, 85d), new(50d, 20d),
            new(35d, 20d), new(35d, 70d), new(20d, 70d), new(20d, 0d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-staircase-seeds-0.8.0", expectedSeeds, vertices, 12,
            sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossAsymmetricAcuteNotchAndNearBoundaryMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["body_center"] = new(50d, 20d),
            ["left_region"] = new(10d, 50d),
            ["right_region"] = new(90d, 50d),
            ["left_upper"] = new(30d, 95d),
            ["right_upper"] = new(75d, 95d),
            ["notch_exterior"] = new(50d, 95d),
            ["near_notch_inside"] = new(64d, 74d),
            ["near_notch_outside"] = new(62d, 74d),
            ["near_left_reflex_inside"] = new(39d, 66d),
            ["near_left_reflex_outside"] = new(40d, 64d),
            ["left_top_edge"] = new(24d, 99d),
            ["right_top_edge"] = new(76d, 99d),
            ["exact_notch_left"] = new(63d, 73d),
            ["exact_notch_peak"] = new(53d, 90d),
            ["exact_notch_right"] = new(40d, 65d),
            ["exact_notch_mouth"] = new(75d, 100d),
            ["bottom_edge"] = new(50d, 0d),
            ["right_edge"] = new(100d, 50d),
            ["outside_left"] = new(-1d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 100d), new(75d, 100d),
            new(63d, 73d), new(53d, 90d), new(40d, 65d), new(25d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-asymmetric-notch-seeds-0.8.0",
            expectedSeeds, vertices, 12);
    }

    [Fact]
    public void SeedsAcrossSubUnitOpposingNotchNeckAndBoundaryMatchPinnedRust()
    {
        const double neckWidth = 0.05d;
        var leftNeck = 50d - neckWidth / 2d;
        var rightNeck = 50d + neckWidth / 2d;
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["neck_center"] = new(50d, 30d),
            ["neck_near_left"] = new(49.976d, 30d),
            ["neck_near_right"] = new(50.024d, 30d),
            ["exact_left_edge"] = new(leftNeck, 30d),
            ["exact_right_edge"] = new(rightNeck, 30d),
            ["reflex_left"] = new(leftNeck, 22d),
            ["right_notch"] = new(75d, 30d),
            ["left_notch"] = new(25d, 30d),
            ["upper_body"] = new(50d, 50d),
            ["outside_right"] = new(101d, 30d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 19d), new(rightNeck, 19d),
            new(rightNeck, 38d), new(100d, 38d), new(100d, 60d), new(0d, 60d),
            new(0d, 40d), new(leftNeck, 40d), new(leftNeck, 22d), new(0d, 22d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-subunit-opposed-notch-seeds-0.8.0",
            expectedSeeds, vertices, 8, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossOpposingNotchNeckScaleSweepMatchPinnedRust()
    {
        var widths = new (string Id, double Width)[]
        {
            ("w5e-3", 0.005d), ("w5e-5", 0.00005d), ("w5e-7", 0.0000005d),
            ("w5e-9", 0.000000005d), ("w5e-11", 0.00000000005d),
            ("w5e-12", 0.000000000005d), ("w5e-13", 0.0000000000005d),
            ("w5e-14", 0.00000000000005d), ("w5e-15", 0.000000000000005d)
        };
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal);
        var widthBySeedName = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var (id, width) in widths)
        {
            var left = 50d - width / 2d;
            var right = 50d + width / 2d;
            var delta = width * 0.2d;
            var seeds = new (string Name, Coord2 Position)[]
            {
                ("center", new(50d, 30d)),
                ("near_left", new(50d - delta, 30d)),
                ("near_right", new(50d + delta, 30d)),
                ("edge_left", new(left, 30d)),
                ("edge_right", new(right, 30d)),
                ("reflex_left", new(left, 22d)),
                ("reflex_right", new(right, 38d))
            };
            foreach (var (name, position) in seeds)
            {
                var key = $"{id}_{name}";
                expectedSeeds.Add(key, position);
                widthBySeedName.Add(key, width);
            }
        }

        var placeholderVertices = CreateOpposingNotchNeckPolygon(0.005d);
        AssertSeedMatrixMatchesPinnedRust("concave-subunit-neck-scale-sweep-0.8.0",
            expectedSeeds, placeholderVertices, 8, sharedFixture: true,
            verticesForSeed: name => CreateOpposingNotchNeckPolygon(widthBySeedName[name]));
    }

    [Fact]
    public void SeedsAcrossDumbbellLobesNarrowNeckAndReflexCornersMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_lobe"] = new(20d, 50d),
            ["right_lobe"] = new(80d, 40d),
            ["neck_center"] = new(50d, 45d),
            ["neck_upper_inside"] = new(50d, 40.001d),
            ["neck_lower_inside"] = new(50d, 49.999d),
            ["neck_upper_edge"] = new(50d, 40d),
            ["neck_lower_edge"] = new(50d, 50d),
            ["reflex_left_upper"] = new(35d, 40d),
            ["reflex_right_upper"] = new(65d, 40d),
            ["reflex_right_lower"] = new(65d, 50d),
            ["reflex_left_lower"] = new(35d, 50d),
            ["near_left_upper_inside"] = new(35.001d, 40.001d),
            ["near_left_upper_outside"] = new(35.001d, 39.999d),
            ["near_right_upper_inside"] = new(64.999d, 40.001d),
            ["near_right_upper_outside"] = new(64.999d, 39.999d),
            ["near_right_lower_inside"] = new(64.999d, 49.999d),
            ["near_right_lower_outside"] = new(64.999d, 50.001d),
            ["upper_notch"] = new(50d, 30d),
            ["lower_notch"] = new(50d, 60d),
            ["outside_left"] = new(-1d, 50d)
        };
        Coord2[] vertices =
        [
            new(5d, 20d), new(35d, 20d), new(35d, 40d), new(65d, 40d),
            new(65d, 10d), new(95d, 10d), new(95d, 70d), new(65d, 70d),
            new(65d, 50d), new(35d, 50d), new(35d, 80d), new(5d, 80d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-dumbbell-neck-seeds-0.8.0",
            expectedSeeds, vertices, 17, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossThreeArmECombAndReflexVerticesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_spine"] = new(10d, 50d),
            ["bottom_arm_tip"] = new(90d, 10d),
            ["middle_arm_tip"] = new(90d, 50d),
            ["top_arm_tip"] = new(90d, 90d),
            ["lower_gap"] = new(50d, 30d),
            ["upper_gap"] = new(50d, 70d),
            ["reflex_1"] = new(20d, 20d),
            ["reflex_2"] = new(20d, 40d),
            ["reflex_3"] = new(20d, 60d),
            ["reflex_4"] = new(20d, 80d),
            ["near_reflex_1_inside"] = new(19.999d, 20.001d),
            ["near_reflex_1_outside"] = new(20.001d, 20.001d),
            ["left_edge"] = new(0d, 50d),
            ["outside_right"] = new(101d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(20d, 20d),
            new(20d, 40d), new(100d, 40d), new(100d, 60d), new(20d, 60d),
            new(20d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-e-comb-seeds-0.8.0",
            expectedSeeds, vertices, 12, sharedFixture: true);
    }

    [Fact]
    public void ReversedBoundaryWindingAcrossECombSeedsMatchesPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_spine"] = new(10d, 50d),
            ["bottom_arm_tip"] = new(90d, 10d),
            ["middle_arm_tip"] = new(90d, 50d),
            ["top_arm_tip"] = new(90d, 90d),
            ["lower_gap"] = new(50d, 30d),
            ["upper_gap"] = new(50d, 70d),
            ["reflex_1"] = new(20d, 20d),
            ["reflex_2"] = new(20d, 40d),
            ["reflex_3"] = new(20d, 60d),
            ["reflex_4"] = new(20d, 80d),
            ["near_reflex_1_inside"] = new(19.999d, 20.001d),
            ["near_reflex_1_outside"] = new(20.001d, 20.001d),
            ["left_edge"] = new(0d, 50d),
            ["outside_right"] = new(101d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 20d), new(20d, 20d),
            new(20d, 40d), new(100d, 40d), new(100d, 60d), new(20d, 60d),
            new(20d, 80d), new(100d, 80d), new(100d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-e-comb-reversed-seeds-0.8.0",
            expectedSeeds, vertices.Reverse().ToArray(), 12, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossAngledRadialStarLobesAndReflexVerticesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["center"] = new(50d, 50d),
            ["east_lobe"] = new(88d, 50d),
            ["north_lobe"] = new(50d, 10d),
            ["northeast_lobe"] = new(80d, 20d),
            ["northwest_lobe"] = new(20d, 20d),
            ["west_lobe"] = new(10d, 50d),
            ["southeast_lobe"] = new(80d, 80d),
            ["south_lobe"] = new(50d, 90d),
            ["south_west_lobe"] = new(20d, 82d),
            ["reflex_1"] = new(62d, 31d),
            ["reflex_2"] = new(72d, 45d),
            ["reflex_3"] = new(69d, 61d),
            ["reflex_4"] = new(57d, 72d),
            ["reflex_5"] = new(40d, 70d),
            ["reflex_6"] = new(31d, 60d),
            ["reflex_7"] = new(31d, 42d),
            ["reflex_8"] = new(43d, 29d),
            ["near_reflex_1_a"] = new(62.001d, 31.001d),
            ["near_reflex_1_b"] = new(61.999d, 30.999d),
            ["outside_east"] = new(99d, 50d),
            ["outer_vertex_north"] = new(50d, 5d)
        };
        Coord2[] vertices =
        [
            new(50d, 5d), new(62d, 31d), new(88d, 20d), new(72d, 45d),
            new(96d, 53d), new(69d, 61d), new(82d, 88d), new(57d, 72d),
            new(48d, 97d), new(40d, 70d), new(15d, 85d), new(31d, 60d),
            new(4d, 50d), new(31d, 42d), new(18d, 15d), new(43d, 29d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-radial-star-seeds-0.8.0",
            expectedSeeds, vertices, 19, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossThreeAsymmetricTriangularNotchesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["body_center"] = new(50d, 25d),
            ["left_body"] = new(10d, 20d),
            ["right_body"] = new(90d, 20d),
            ["right_upper_body"] = new(90d, 60d),
            ["middle_lobe"] = new(52d, 75d),
            ["left_lobe"] = new(30d, 35d),
            ["reflex_1"] = new(70d, 80d),
            ["reflex_2"] = new(47d, 66d),
            ["reflex_3"] = new(22d, 55d),
            ["near_1_inside"] = new(70d, 79d),
            ["near_1_outside"] = new(70d, 81d),
            ["near_2_inside"] = new(47d, 65d),
            ["near_2_outside"] = new(47d, 67d),
            ["near_3_inside"] = new(22d, 54d),
            ["near_3_outside"] = new(22d, 56d),
            ["outside_above"] = new(50d, 105d),
            ["outside_left"] = new(-1d, 50d),
            ["outside_right"] = new(101d, 50d),
            ["outer_vertex"] = new(0d, 0d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(100d, 0d), new(100d, 100d), new(82d, 100d),
            new(70d, 80d), new(62d, 97d), new(47d, 66d), new(40d, 90d),
            new(22d, 55d), new(10d, 80d), new(0d, 70d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-three-asymmetric-notches-seeds-0.8.0",
            expectedSeeds, vertices, 15);
    }

    [Fact]
    public void SeedsAcrossAsymmetricFourArmConcavityAndReflexVerticesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["center"] = new(55d, 50d),
            ["north_arm"] = new(55d, 20d),
            ["south_arm"] = new(55d, 80d),
            ["west_arm"] = new(20d, 50d),
            ["east_arm"] = new(85d, 50d),
            ["reflex_nw"] = new(45d, 40d),
            ["reflex_ne"] = new(65d, 40d),
            ["reflex_se"] = new(65d, 60d),
            ["reflex_sw"] = new(45d, 60d),
            ["near_nw_inside"] = new(45.001d, 40.001d),
            ["near_nw_outside"] = new(44.999d, 39.999d),
            ["near_ne_inside"] = new(64.999d, 40.001d),
            ["near_ne_outside"] = new(65.001d, 39.999d),
            ["north_boundary"] = new(55d, 0d),
            ["west_boundary"] = new(0d, 50d),
            ["northwest_exterior"] = new(20d, 20d),
            ["southeast_exterior"] = new(80d, 80d)
        };
        Coord2[] vertices =
        [
            new(45d, 0d), new(65d, 0d), new(65d, 40d), new(100d, 40d),
            new(100d, 60d), new(65d, 60d), new(65d, 100d), new(45d, 100d),
            new(45d, 60d), new(0d, 60d), new(0d, 40d), new(45d, 40d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-asymmetric-plus-seeds-0.8.0",
            expectedSeeds, vertices, 13, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossAsymmetricThreeLobeBoundaryAndReflexVerticesMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["center"] = new(50d, 50d),
            ["east_lobe"] = new(84d, 50d),
            ["northwest_lobe"] = new(41d, 69d),
            ["southwest_lobe"] = new(30d, 20d),
            ["reflex_northeast"] = new(60d, 68d),
            ["reflex_west"] = new(33d, 50d),
            ["reflex_southeast"] = new(60d, 32d),
            ["near_ne_inside"] = new(58d, 63d),
            ["near_ne_outside"] = new(62d, 72d),
            ["near_west_inside"] = new(36d, 50d),
            ["near_west_outside"] = new(31d, 50d),
            ["near_se_inside"] = new(57d, 36d),
            ["near_se_outside"] = new(63d, 28d),
            ["outside_east"] = new(101d, 50d),
            ["outer_vertex_east"] = new(100d, 50d)
        };
        Coord2[] vertices =
        [
            new(100d, 50d), new(60d, 68d), new(30d, 88d),
            new(33d, 50d), new(18d, 3d), new(60d, 32d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-three-lobe-seeds-0.8.0",
            expectedSeeds, vertices, 15, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossHBridgeLobesOpenSlotsAndReflexCornerMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["left_lobe"] = new(16d, 50d),
            ["bridge"] = new(50d, 50d),
            ["right_lobe"] = new(84d, 50d),
            ["near_reflex_inside"] = new(32.999d, 30.001d),
            ["near_reflex_slot"] = new(33.001d, 29.999d),
            ["reflex_vertex"] = new(33d, 30d),
            ["upper_slot"] = new(50d, 15d),
            ["exterior"] = new(-1d, 50d)
        };
        Coord2[] vertices =
        [
            new(0d, 0d), new(33d, 0d), new(33d, 30d), new(67d, 30d),
            new(67d, 0d), new(100d, 0d), new(100d, 100d), new(67d, 100d),
            new(67d, 70d), new(33d, 70d), new(33d, 100d), new(0d, 100d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-h-bridge-seeds-0.8.0",
            expectedSeeds, vertices, 12, sharedFixture: true);
    }

    [Fact]
    public void SeedsAcrossWindingSpiralCorridorAndReflexCornersMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["inner_end"] = new(60d, 62d),
            ["first_arm"] = new(60d, 75d),
            ["inner_turn"] = new(45d, 90d),
            ["left_leg"] = new(30d, 60d),
            ["middle_arm"] = new(60d, 30d),
            ["right_leg"] = new(90d, 70d),
            ["outer_arm"] = new(50d, 110d),
            ["outer_bottom_arm"] = new(60d, 10d),
            ["reflex_inner"] = new(25d, 25d),
            ["reflex_outer"] = new(85d, 35d),
            ["near_wall_inside"] = new(29d, 60d),
            ["near_wall_outside"] = new(24d, 60d),
            ["start_cap"] = new(60d, 60d),
            ["outside"] = new(121d, 60d)
        };
        Coord2[] vertices =
        [
            new(65d, 60d), new(65d, 95d), new(25d, 95d), new(25d, 25d),
            new(95d, 25d), new(95d, 115d), new(5d, 115d), new(5d, 5d),
            new(115d, 5d), new(115d, 15d), new(15d, 15d), new(15d, 105d),
            new(85d, 105d), new(85d, 35d), new(35d, 35d), new(35d, 85d),
            new(60d, 85d), new(60d, 60d)
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-spiral-seeds-0.8.0",
            expectedSeeds, vertices, 13, contourSize: 121);
    }

    [WindowsLinuxFact]
    public void SeedsAcrossFourNestedAlternatingContoursMatchPinnedRust()
    {
        var expectedSeeds = new Dictionary<string, Coord2>(StringComparer.Ordinal)
        {
            ["outer_shell"] = new(10d, 10d),
            ["first_hole"] = new(30d, 30d),
            ["island"] = new(45d, 45d),
            ["inner_hole"] = new(60d, 60d),
            ["outer_edge"] = new(0d, 60d),
            ["hole_edge"] = new(20d, 30d),
            ["island_edge"] = new(40d, 45d),
            ["inner_hole_vertex"] = new(50d, 50d)
        };
        Coord2[][] loops =
        [
            [new(0d, 0d), new(120d, 0d), new(120d, 120d), new(0d, 120d)],
            [new(20d, 20d), new(20d, 100d), new(100d, 100d), new(100d, 20d)],
            [new(40d, 40d), new(80d, 40d), new(80d, 80d), new(40d, 80d)],
            [new(50d, 50d), new(50d, 70d), new(70d, 70d), new(70d, 50d)]
        ];

        AssertSeedMatrixMatchesPinnedRust("concave-nested-contours-0.8.0",
            expectedSeeds, loops[0], 9, contourSize: 121, rayCast: MultiLoopRayCast(loops));
    }
    private static void AssertSeedMatrixMatchesPinnedRust(string fixtureBaseName,
        IReadOnlyDictionary<string, Coord2> expectedSeeds, Coord2[] vertices, int topologySampleCount,
        bool sharedFixture = false, Func<string, Coord2[]>? verticesForSeed = null, int contourSize = 101,
        Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>>? rayCast = null)
    {
        var platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        var hostFixtureName = fixtureBaseName + $"-{platform}.csv";
        var hostFixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", hostFixtureName);
        var fixtureName = File.Exists(hostFixturePath)
            ? hostFixtureName
            : sharedFixture ? fixtureBaseName + ".csv" : hostFixtureName;
        var fixturePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName);
        var cases = ReadCases(fixturePath);
        Assert.Equal(expectedSeeds.Keys.OrderBy(name => name), cases.Keys.OrderBy(name => name));

        foreach (var expected in cases.Values)
        {
            Assert.Equal(expectedSeeds[expected.Name], expected.Seed);
            var caseVertices = verticesForSeed?.Invoke(expected.Name) ?? vertices;
            var paths = PathConcaveFillAlgorithms.FloodFillConcave(expected.Seed,
                new FillSettings(), rayCast ?? PolygonRayCast(caseVertices));
            Assert.NotNull(paths);
            Assert.Equal(expected.PathCount, paths!.Count);
            Assert.Equal(expected.Paths.Count, paths.Count);

            for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                var actualCurves = paths[pathIndex].ToCurves().ToArray();
                var expectedPath = expected.Paths[pathIndex];
                Assert.Equal(expectedPath.CurveCount, actualCurves.Length);
                Assert.Equal(expectedPath.Curves.Count, actualCurves.Length);
                foreach (var (curveIndex, wanted) in expectedPath.Curves)
                {
                    Assert.InRange(curveIndex, 0, actualCurves.Length - 1);
                    var curve = actualCurves[curveIndex];
                    var actual = new[]
                    {
                        curve.StartPoint.X, curve.StartPoint.Y,
                        curve.ControlPoints.Control1.X, curve.ControlPoints.Control1.Y,
                        curve.ControlPoints.Control2.X, curve.ControlPoints.Control2.Y,
                        curve.EndPoint.X, curve.EndPoint.Y
                    };
                    for (var coordinate = 0; coordinate < actual.Length; coordinate++)
                        Assert.InRange(Math.Abs(actual[coordinate] - wanted[coordinate]), 0d, 1e-6d);
                }
            }

            var contour = PathContour<Coord2>.FromPath(paths, new ContourSize(contourSize, contourSize));
            Assert.Equal(topologySampleCount, expected.Topology.Count);
            foreach (var (x, y, inside) in expected.Topology)
                Assert.Equal(inside, ContourQueries.PointIsInside(contour, new ContourPosition(x, y)));
        }
    }

    private static Dictionary<string, OracleCase> ReadCases(string fixturePath)
    {
        var cases = new Dictionary<string, OracleCase>(StringComparer.Ordinal);
        OracleCase? current = null;
        foreach (var line in File.ReadLines(fixturePath))
        {
            var fields = line.Split(',');
            switch (fields[0])
            {
                case "case":
                    current = new OracleCase(fields[1],
                        new Coord2(double.Parse(fields[2], CultureInfo.InvariantCulture),
                            double.Parse(fields[3], CultureInfo.InvariantCulture)),
                        int.Parse(fields[4], CultureInfo.InvariantCulture));
                    cases.Add(current.Name, current);
                    break;
                case "path":
                    Assert.NotNull(current);
                    Assert.Equal(current!.Paths.Count, int.Parse(fields[2], CultureInfo.InvariantCulture));
                    current.Paths.Add(new OraclePath(int.Parse(fields[3], CultureInfo.InvariantCulture)));
                    break;
                case "curve":
                    Assert.NotNull(current);
                    var pathIndex = int.Parse(fields[2], CultureInfo.InvariantCulture);
                    var curveIndex = int.Parse(fields[3], CultureInfo.InvariantCulture);
                    var coordinates = fields.Skip(4)
                        .Select(value => double.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                    Assert.Equal(8, coordinates.Length);
                    Assert.Equal(current!.Paths[pathIndex].Curves.Count, curveIndex);
                    current.Paths[pathIndex].Curves.Add((curveIndex, coordinates));
                    break;
                case "topology":
                    Assert.NotNull(current);
                    current!.Topology.Add((int.Parse(fields[2], CultureInfo.InvariantCulture),
                        int.Parse(fields[3], CultureInfo.InvariantCulture),
                        bool.Parse(fields[4])));
                    break;
                default:
                    throw new InvalidDataException($"Unknown concave-fill seed fixture row '{line}'.");
            }
        }

        return cases;
    }

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> PolygonRayCast(
        IReadOnlyList<Coord2> vertices)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<(double Position, RayCollision<Coord2, int> Hit)>();
            for (var index = 0; index < vertices.Count; index++)
            {
                var start = vertices[index];
                var edge = vertices[(index + 1) % vertices.Count] - start;
                var delta = start - from;
                var determinant = ray.X * edge.Y - ray.Y * edge.X;
                if (Math.Abs(determinant) < 1e-12d) continue;
                var rayPosition = (delta.X * edge.Y - delta.Y * edge.X) / determinant;
                var edgePosition = (delta.X * ray.Y - delta.Y * ray.X) / determinant;
                if (edgePosition < -1e-12d || edgePosition > 1d + 1e-12d) continue;
                collisions.Add((rayPosition,
                    new RayCollision<Coord2, int>(from + ray * rayPosition, index)));
            }

            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };

    private static Func<Coord2, Coord2, IEnumerable<RayCollision<Coord2, int>>> MultiLoopRayCast(
        IReadOnlyList<Coord2[]> loops)
        => (from, to) =>
        {
            var ray = to - from;
            var collisions = new List<(double Position, RayCollision<Coord2, int> Hit)>();
            var edgeId = 0;
            foreach (var vertices in loops)
            {
                for (var index = 0; index < vertices.Length; index++, edgeId++)
                {
                    var start = vertices[index];
                    var edge = vertices[(index + 1) % vertices.Length] - start;
                    var delta = start - from;
                    var determinant = ray.X * edge.Y - ray.Y * edge.X;
                    if (Math.Abs(determinant) < 1e-12d) continue;
                    var rayPosition = (delta.X * edge.Y - delta.Y * edge.X) / determinant;
                    var edgePosition = (delta.X * ray.Y - delta.Y * ray.X) / determinant;
                    if (edgePosition < -1e-12d || edgePosition > 1d + 1e-12d) continue;
                    collisions.Add((rayPosition,
                        new RayCollision<Coord2, int>(from + ray * rayPosition, edgeId)));
                }
            }

            return collisions.OrderBy(hit => hit.Position).Select(hit => hit.Hit);
        };
    private static Coord2[] CreateOpposingNotchNeckPolygon(double neckWidth)
    {
        var left = 50d - neckWidth / 2d;
        var right = 50d + neckWidth / 2d;
        return
        [
            new(0d, 0d), new(100d, 0d), new(100d, 19d), new(right, 19d),
            new(right, 38d), new(100d, 38d), new(100d, 60d), new(0d, 60d),
            new(0d, 40d), new(left, 40d), new(left, 22d), new(0d, 22d)
        ];
    }

    private sealed class OracleCase(string name, Coord2 seed, int pathCount)
    {
        public string Name { get; } = name;
        public Coord2 Seed { get; } = seed;
        public int PathCount { get; } = pathCount;
        public List<OraclePath> Paths { get; } = [];
        public List<(int X, int Y, bool Inside)> Topology { get; } = [];
    }

    private sealed class OraclePath(int curveCount)
    {
        public int CurveCount { get; } = curveCount;
        public List<(int Index, double[] Coordinates)> Curves { get; } = [];
    }
}
