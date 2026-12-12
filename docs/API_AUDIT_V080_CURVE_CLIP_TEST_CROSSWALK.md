# flo_curves 0.8.0 curve-curve clipping test crosswalk

## Source identity and inventory

The published `flo_curves` 0.8.0 archive has SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; its paired test source is commit `59e235e20cf1d2de919d257a9eead53f49671128`, whose manifest uses `roots` 0.0.8. The archive omits `tests/`, but this commit's `tests/bezier/mod.rs` declares `curve_intersection_clip_tests`. The file contains **40 active tests, 0 ignored tests, and no helper functions**.

## Active tests mapped by assertion intent

| Rust test function(s) | Active assertion intent | C# counterpart |
| --- | --- | --- |
| `find_intersection_on_straight_line_not_middle` | One line-curve crossing near `(5,5)` | `CurveCurveClipTests.FindsThePinnedOffCenterStraightLineIntersection` |
| `find_intersection_on_straight_line_middle` | One midpoint crossing | `CurveCurveClipTests.FindsCrossingStraightLinesInBothBaselines` |
| `find_intersection_on_straight_line_start`, `find_intersection_on_straight_line_end_1`, `find_intersection_on_straight_line_end_to_start_1`, `find_intersection_on_line_end_to_end_2`, `find_intersection_on_line_end_to_start_2` | One hit with expected endpoint parameters and evaluated-point proximity | `CurveCurveClipTests.MatchesPinnedStraightLineEndpointParameters` |
| `find_intersection_on_line_end_to_end_3` | Active despite its TODO comment; one hit near `(3,3)` | `CurveCurveClipTests.FindsThePinnedCollinearRayLineEndpointIntersection` uses the same inputs and asserts one hit near that point |
| `solve_for_end_1`, `solve_for_end_2` | `solve_curve_for_t_along_axis` returns `Some(t)` with `t` within `0.01` of the exact endpoint `1` for two line orientations | `PointSolverV080Tests.StaticAxisSolverFindsLineEndpointAtTOne` directly calls `SolveCurveForTAlongAxis` with accuracy `0.01` on both source line inputs, asserts a non-null result, and checks `|t - 1| < 0.01`. |
| `find_intersection_on_straight_line_near_start`, `find_intersection_on_straight_line_near_end` | Near-endpoint line crossings | `CurveCurveClipTests.FindsPinnedNearEndpointLineIntersections` |
| `find_intersections_on_curve` | Three intersections and evaluated-point proximity | `CurveCurveClipTests.FindsThreeCrossingsBetweenCurvesInBothBaselines` |
| `intersections_with_overlapping_curves_1`, `_2`, `_3` | Two ordered clipping boundaries for identical curves and both curve/section argument arrangements | `CurveCurveClipTests.IdenticalCurvesProduceTheirTwoOverlapBoundariesInBothBaselines`, `PartialCoincidentCurvesReturnBothOverlapBoundariesInBothBaselines`, and `MatchesPinnedIdenticalAndReparameterizedOverlapFixturesInV080` |
| `intersections_with_nearby_curves_1`, `_2`, `_3`, `_4` | Result-count upper bounds for nearby curves; case `_3` has its only count assertion commented out | `CurveCurveClipTests.NearbySourceCurvesStayWithinTheUpstreamIntersectionBoundInBothBaselines`; `_3` adds no active count requirement |
| `intersection_curve_1` through `intersection_curve_11` | Dense/multiple intersections, reversed arguments/direction, loop contact, and close/near-tangent sections | `CurveCurveClipTests.MatchesPinnedDenseAndNearTangentFixtures`; `_11` also maps to `PreservesTheSingleNearTangentCrossingAtSectionBoundariesInV080` |
| `intersection_very_close_to_start_1` | One near-start hit in both operand orders | `CurveCurveClipTests.FindsAnIntersectionVeryCloseToTheStartOfOneCurveInV080` |
| `solve_t_close_to_start` | Linear-fragment classification and point-solving distance bound | `PointSolverV080Tests.SolvesForThePinnedNearStartRoundedFragmentPoint` |
| `intersections_on_curve_sections` | Two section-relative intersections and endpoint parameters | `CurveCurveClipTests.IntersectionsOnSectionsReturnSectionRelativeParametersInBothBaselines` |
| `collinear_lines_1`, `_2`, `_3a`, `_3b`, `_3c`, `_4` | Two ordered overlap-boundary hits across diagonal/vertical, partial/full, reversed, and same-direction line cases | `CurveCurveClipTests.FindsBoundariesForReparameterizedAndVerticalCollinearOverlapsInV080` compares the parameters with pinned Rust fixtures |

The active `find_intersection_on_line_end_to_end_3` assertions and the commented assertion in `intersections_with_nearby_curves_3` are distinct cases: the former remains an active upstream requirement, while the latter has no active count requirement. The API-differences record describes additional Windows/Linux release-oracle probes for both inputs. The exact endpoint-solving requirements are covered by `StaticAxisSolverFindsLineEndpointAtTOne`; no distinct uncovered active assertion or confirmed behavior mismatch was established in this file.
