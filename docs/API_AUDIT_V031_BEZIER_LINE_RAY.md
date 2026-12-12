# flo_curves 0.3.1 Bézier line and ray intersection audit

## Baseline and exports

This audit uses the exact `v0.3.1` source tag at commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6. The public implementation is [`src/bezier/intersection/curve_line.rs`](https://github.com/Logicalshift/flo_curves/blob/fccd933942532562557be2a61a706ebc0a1f1888/src/bezier/intersection/curve_line.rs), exported through the Bezier module. It is the curve-level API; GraphPath ray classification and collision results have a separate audit.

## Rust public surface

- `curve_intersects_ray<C: BezierCurve, L: Line<Point=C::Point>>(&C, &L) -> SmallVec<[(f64, f64, C::Point); 4]>`, with `C::Point: Coordinate + Coordinate2D`, returns `(curve_t, line_t, point)` hits on the ray's supporting infinite line. It accepts only curve parameters in `[0,1]`; `line_t` may lie outside `[0,1]`.
- `curve_intersects_line<C: BezierCurve, L: Line<Point=C::Point>>(&C, &L)` has the same associated-point and result contract, then retains only hits whose `line_t` is in the inclusive range `[0,1]`.
- Both APIs accept the Rust `Line` trait, including `(Point, Point)` where the point implements the required coordinate traits. The small-vector capacity is an optimization, not a maximum number of results.

The implementation solves the cubic formed by substituting the Bézier polynomial into the supporting line equation. A zero-length line returns no hits. Roots slightly below 0 or above 1 are clamped to the nearest endpoint only within the source's ±0.01 parameter slop and only when that endpoint is within `1e-8` of the line. The line parameter is calculated on the dominant coordinate axis. The cubic solver comes from `roots` 0.0.6.

## C# mapping and version boundary

`FloCurves.V0_3_1.Bezier.BezierAlgorithms` exposes `CurveIntersectsRay` and `CurveIntersectsLine` for `Curve<TPoint>` and arbitrary `IBezierCurve<TCurve,TPoint>` implementations. The generic overload accepts the versioned `ILine<TLine,TPoint>` contract; tuple-endpoint overloads are conveniences. Results are `IReadOnlyList<(double CurveT, double LineT, TPoint Point)>`. The C# implementation selects the 0.3.1 root solver and `1e-8` endpoint proximity threshold.

The 0.8.0 baseline uses `SMALL_DISTANCE` (`0.001`) for endpoint proximity with the same ±0.01 parameter slop. `CurveLineIntersectionV031Tests.DoesNotApplyTheLarger080EndpointSlop` pins the distinction. This audit records the 0.3.1 contract; it does not merge the versioned thresholds.

## Coverage and result

The exact tag's `tests/bezier/intersection.rs` covers finite-line crossings, three crossings of one cubic, no hit, a hit beyond the finite segment but on its supporting ray, a short finite line, degenerate point lines, endpoint hits, collinear controls, and sensitive root cases. C# coverage is in `CurveLineIntersectionV031Tests`, `CurveIntersectionRootFixturesV031Tests`, and `Path/BezierPathIntersectionV031Tests`; it checks finite-segment filtering, all three cubic crossings, endpoint clamping, degenerate inputs, collinear backtracking/reversal, the 0.3.1 threshold, and root-sensitive inputs. Path-level ray filtering is checked separately from this curve-level API.

### Active cases in tests/bezier/intersection.rs

The tag contains 23 active functions in this module. The table identifies the C# checks and the parts of the assertions that a Phase 2 change should reproduce.

| Rust test | C# evidence and remaining assertion work |
| --- | --- |
| `find_intersection_on_straight_line`, `find_intersection_with_vertical_ray`, `find_intersection_with_horizontal_ray` | `FindsCrossingOfTwoLineCurves` and `FindsVerticalAndHorizontalLineCrossingsAtThePinnedPoint` check one hit near (5,5), require both returned parameters in `[0,1]`, and evaluate the curve at the returned `CurveT`, matching each Rust assertion. |
| `no_intersection_if_line_does_not_cross_curve`, `find_intersection_on_straight_line_against_ray`, `dot_intersects_nothing` | `RayCanHitOutsideTheFiniteLineAndRejectsADegenerateLine` checks the finite miss, supporting-ray hit and empty result for coincident line endpoints. The supporting-ray case constrains `CurveT` to `[0,1]` and evaluates the curve at that parameter against (5,5). |
| `find_intersection_on_curve`, `find_intersection_on_curve_short_line` | `FindsThreeIntersectionsAndCollinearEndpoints` and `ShortFiniteLineFindsOnlyItsTwoPinnedCurveIntersections` check counts and order, constrain each returned `CurveT` to `[0,1]`, then evaluate the curve at each returned parameter against the source's expected points within 0.01. |
| `lines_intersect_at_start`, `lines_intersect_at_end`, `lines_intersect_start_to_end` | `LineCurvesIntersectAtPinnedStartAndEndParameters` uses the exact source inputs and strict predicates (`CurveT < 0.01` at the start; `CurveT > 0.99` at the end), and evaluates the curve at the returned parameter within 0.01 of (4,4). |
| `ray_intersects_collinear_line_1`, `ray_intersects_collinear_line_2`, `ray_intersects_collinear_line_3` | `FindsThreeIntersectionsAndCollinearEndpoints` and `CollinearRayFindsEndpointsForBacktrackingAndReversedCurves` check the source first-parameter predicates (`t < 0.001` for cases 1/2 and `abs(t) < 0.001` for case 3), `abs(last_t - 1) < 0.001`, and evaluate the curve at both returned parameters against the expected endpoints within 0.01. |
| `ray_intersects_curve_1`, `ray_intersects_curve_1a`, `ray_intersects_curve_1b`, `ray_intersects_curve_1c`, `ray_intersects_curve_1d`, `ray_intersects_curve_1e` | `PinnedNearVerticalAndHorizontalRaysFindOneCurveHit` checks five inputs. Case 1e calls the curve clipper and maps to `ClippingRayVersionFindsThePinnedSensitiveCurveHit`. Both require a single result. |
| `roots_library_does_not_have_missing_root_bug`, `ray_missing_root_2`, `ray_missing_root_3` | `BernsteinSolverRetainsPinnedNearRootForSmallCubicCoefficient` checks the supplied root's polynomial residual below 0.001 and requires a returned root within 0.01 on all three coefficient sets. |

The 0.3.1 curve-line and collinear-ray parameter/evaluation follow-up is closed by the source-shaped assertions described above. The two focused C# intersection test classes pass 17/17. Remaining ray-root cases retain their source count predicates; no additional parameter or point assertions exist in those Rust cases. The crate-wide API and test-crosswalk follow-up is resolved under [FLO-012](PARITY_ISSUES/FLO-012-crate-wide-api-test-reconciliation.md); broader GraphPath matrices remain in FLO-003.

The reviewed public members have C# counterparts, including the generic line overloads. No missing curve-line/ray member or confirmed gap in the pinned cases was found. The crate-wide declaration and source-test crosswalk audit is complete; this does not claim parity for every input.
