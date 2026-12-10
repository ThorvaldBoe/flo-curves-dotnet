# flo_curves 0.3.1 curve-curve clipping test crosswalk

## Source identity and inventory

The baseline is tag `0.3.1` at commit `fccd933942532562557be2a61a706ebc0a1f1888`. The declared module `tests/bezier/curve_intersection_clip.rs` contains **28 active tests and 0 ignored tests**. The crosswalk below follows the active `#[test]` declarations and their assertions; helper functions and commented-out assertions are not counted as active behavioral requirements.

## Active tests mapped by assertion intent

| Rust test function(s) | Active assertion intent | C# counterpart |
| --- | --- | --- |
| `find_intersection_on_straight_line_not_middle`, `find_intersection_on_straight_line_middle` | One hit at approximately `(5,5)` for the two straight-line crossing arrangements | `CurveCurveClipTests.FindsCrossingStraightLinesInBothBaselines`, `FindsThePinned031OffCenterStraightLineIntersection` |
| `find_intersection_on_straight_line_start`, `find_intersection_on_straight_line_end_1` | One hit at the shared point, with both curve parameters near the expected endpoint (`0` or `1`) | `CurveCurveClipTests.MatchesPinned031StraightLineEndpointParameters` |
| `find_intersection_on_straight_line_end_to_start_1`, `find_intersection_on_line_end_to_end_2`, `find_intersection_on_line_end_to_end_3`, `find_intersection_on_line_end_to_start_2` | Endpoint and reversed-endpoint intersections; the TODO case still has active point and count assertions | Endpoint cases in `MatchesPinned031StraightLineEndpointParameters` and host-specific Rust edge oracle cases in `CurveCurveClipCorpusRustOracleTests.MatchesPinned031RustRandomizedAndEdgeResults`; `API_DIFFERENCES.md` records that the tagged TODO case was separately queried against release-mode Rust on Windows and Linux |
| `solve_for_end_1`, `solve_for_end_2` | `solve_curve_for_t` returns a parameter within `0.01` of the line endpoint `t=1` for two line orientations | **Gap:** `PointSolverV031Tests.GenericSolverMatchesThePinnedFixedToleranceApi` exercises the direct `SolveCurveForT` call at interior `t=0.37` and for an off-curve null result, but not at `t=1`. `FindsParametersForCurvePointsAndRejectsDistantPoints` checks the `(3,3)` endpoints through the distinct `TForPoint` API. Tracked under FLO-005; no behavior mismatch is established. |
| `find_intersection_on_straight_line_near_end` | Exactly one near-endpoint line intersection, with evaluated points within the source tolerance | `CurveCurveClipTests.FindsPinned031NearEndIntersection` |
| `find_intersections_on_curve` | Three cubic intersections, with the evaluated hit positions mutually close | `CurveCurveClipTests.FindsThreeCrossingsBetweenCurvesInBothBaselines` |
| `intersections_with_overlapping_curves_1`, `_2`, `_3` | Two clipping boundary parameter pairs for the three overlap arrangements | `CurveCurveClipTests.PartialCoincidentCurvesReturnBothOverlapBoundariesInBothBaselines`, `MatchesPinned031OverlappingCurveClipBoundaries`, and `CurveCurveClipRustOracleTests.MatchesPinned031RustIntersectionParameters` |
| `intersections_with_nearby_curves_1`, `_2`, `_3`, `_4` | The first, second, and fourth cases assert no more than nine results; case 3 only computes/prints a result because its assertion is commented out | `CurveCurveClipTests.NearbySourceCurvesStayWithinTheUpstreamIntersectionBoundInBothBaselines`; release-mode oracle coverage for the comment-only case is described in `API_DIFFERENCES.md` |
| `intersection_curve_1` through `intersection_curve_9` | Dense cubic fixtures check hit counts, evaluated-point proximity, reversed operand order, and swapped-parameter correspondence where asserted; case 6 intentionally has one hit forward and two reversed | `CurveCurveClipTests.MatchesPinned031DenseFixtures` uses the first nine pinned 0.3.1 fixtures; `CurveCurveClipCorpusRustOracleTests.MatchesPinned031RustForwardAndReverseResults` compares host-specific ordered outputs |

## Disposition

The test root declares this module. The current C# suite has matching assertion intent for all active source requirements in this file. `find_intersection_on_line_end_to_end_3` is an active test despite its TODO comment; its tagged release-mode outputs are recorded separately as host-specific oracle coverage. `intersections_with_nearby_curves_3` is also an active Rust test function, but it contains no active assertion beyond executing the clipping call. No new missing assertion or confirmed runtime mismatch was identified by this file-level crosswalk. Broader numerical and stress distributions remain tracked by FLO-005 and FLO-012.
