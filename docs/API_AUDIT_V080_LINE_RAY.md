# flo_curves 0.8.0 line and ray API audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive depends on `roots` 0.0.8. `src/lib.rs` exports `line` and re-exports only the `Line` trait at crate root. `src/line/mod.rs` re-exports the public line, conversion, coefficient, intersection, and geometry declarations.

## Rust public surface

- `Line: Geo` requires `from_points(Point, Point)` and `points() -> (Point, Point)`. Defaults are `point_at_pos(f64)` and `pos_for_point(&Point) -> f64`. `(Point, Point)` implements `Geo` and `Line` for `Point: Coordinate + Clone`.
- `Line2D` has associated `Point: Coordinate + Coordinate2D` and methods `coefficients() -> LineCoefficients`, `distance_to`, `which_side() -> i8`, `nearest_point`, `nearest_pos`, `angle_to(&impl Line<Point=Self::Point>)`, and `angle`. A blanket implementation covers `L: Line` where `L::Point: Coordinate + Coordinate2D + Clone`.
- `LineCoefficients(pub f64, pub f64, pub f64)` derives `Clone`, `Copy`, `PartialEq`, and `Debug` (not `Eq` or `Hash`) and converts `Into<(f64,f64,f64)>`. Its public methods are `is_point`, `distance_to<Point: Coordinate2D>`, `to_perpendicular_line<Point: Coordinate2D>`, `nearest_point<Point: Coordinate + Coordinate2D>`, `x_for_y`, and `y_for_x`.
- `line_coefficients_2d_unnormalized` and `line_coefficients_2d` accept `L: Line + ?Sized` with a 2D point and return `LineCoefficients`.
- `line_intersects_line`, `line_intersects_ray`, and `ray_intersects_ray` each accept two `&L` values of the same `L: Line`, require `L::Point: Coordinate2D`, and return `Option<L::Point>`. `line_clip_to_bounds` has the same generic bounds and returns the clipped `L` in `Option`. `line_to_bezier` accepts any `Line` whose point type matches `Curve: BezierCurveFactory` and returns that caller-selected curve type. The traits and free functions add no derive contracts of their own.

## C# mapping and behavior

`FloCurves.V0_8_0.Line` maps the surface to `ILine<TSelf,TPoint>`, `Line2DExtensions`, `LineCoefficients`, and `LineOperations`. `ILine` uses a static abstract `FromPoints` factory and a self-type constraint for Rust's associated `Geo::Point`; general line methods require `TPoint : struct, ICoordinate<TPoint>`, while 2D operations require `IVectorCoordinate2D<TPoint>`. Static extension methods model the blanket `Line2D` trait. `LineOperations` maps `Option` to `bool` plus `out`, and supplies generic-line, endpoint, and tuple overloads. Its generic clipping overload reconstructs `TSelf` through `FromPoints`; its curve conversion overload selects `TCurve : IBezierCurveFactory<TCurve,TPoint>`.

Rust's built-in line is the tuple `(Point,Point)`. C# uses `TupleLine<TPoint>` to adapt it to the self-typed interface and adds tuple extensions for direct calls. `Line<TPoint>` is a sealed C# convenience class, not a Rust named type. `LineCoefficients` is a mutable record struct with named `A/B/C` properties, tuple aliases `Item1/Item2/Item3`, `ToTuple`, and implicit tuple conversion. Its value-copy and explicit IEEE field equality represent Rust `Copy` and `PartialEq`; C# also adds hash, record formatting, and deconstruction behavior. Its `ToString` is not Rust `Debug` formatting. The C# wrappers keep the shared `Geo` interfaces under `FloCurves.Geometry`; the Rust line module also re-exports them from `line`.

The ray functions preserve source semantics, including their direction checks and numeric cutoff:

- `line_intersects_line` restricts both segment parameters to `[0,1]`.
- `line_intersects_ray` restricts only the finite-line parameter, so it can return an intersection behind the ray origin.
- `ray_intersects_ray` does not restrict either ray parameter. It returns the supporting-line intersection when the absolute divisor is strictly greater than `2e-12`, even when the point lies behind both origins.

The adjacent-threshold oracle probes the determinant one representable `f64` below, exactly at, and one representable value above `2e-12`. It confirms the cutoff belongs only to ray-ray intersection: line-line and line-ray return the finite crossing for all three values, while ray-ray rejects the first two and accepts the last. This matches the Rust strict `abs(divisor) > RAY_DIVISOR_SMALLEST_VALUE` check; no C# behavior mismatch was found.

For zero-length lines, the unnormalized coefficient function returns `(0,0,0)`; the normalized function divides by a zero norm and returns NaNs, matching the implementation rather than its doc comment. In 0.8.0, `pos_for_point` chooses the first component where both line and point deltas exceed `1e-6`; this differs from the 0.3.1 rule and is covered by `LineVersionBehaviorDifferencesTests`.

## Coverage and result

`LineV080Tests`, `LineExtendedV0_8_0Tests`, `LineRustFixturesV080Tests`, `GenericLineApiParityTests`, and `TupleLineV080Tests` cover built-in, custom generic, and tuple lines, coefficients, clipping, curve conversion, and 2D operations. The exact `coefficients.rs` matrix now samples all five source line configurations at 17 parameters each, exercises `x_for_y` and `y_for_x` at all 17 diagonal samples, and uses the source's strict `<0.001` residuals. Direct clipping regressions now include the source's in-bounds segment, forward horizontal and vertical inside-to-outside cases, and left-only out-of-bounds segment. Source-mapped coefficient, distance, nearest-point, parameter, and angle assertions use strict tolerances. `LineIntersectionRustOracleV080Tests` compares line/ray results with the pinned Rust fixture; the added `ray-ray-behind-both-origins` row pins the source's lack of forward-parameter checks. `API_DIFFERENCES.md` contains the broader version comparison and links to this focused inventory.

The tuple-specific `Line2DExtensions.Coefficients((start,end))` and `UnnormalizedCoefficients((start,end))` call shapes are not directly exercised by `TupleLineV080Tests`; their calculations are covered through concrete `Line<TPoint>` instances. The 0.3.1 tuple suite directly calls normalized `Coefficients`, but neither baseline directly calls the tuple `UnnormalizedCoefficients` adapter. Track these as supplemental adapter-coverage gaps under FLO-012; they do not indicate missing Rust exports or a demonstrated numerical mismatch.

The endpoint-based public static `LineOperations.Coefficients<TPoint>(start,end)` and `UnnormalizedCoefficients<TPoint>(start,end)` methods are also implemented in both namespaces. Current source-derived coefficient tests invoke the instance methods on `Line<TPoint>`; none directly calls these endpoint-based static overloads. Their calculations are covered, but the static call shapes remain a bounded API-coverage gap under FLO-012.

The 0.8.0 `LineCoefficients` value shape has direct constructor coverage in `VersionedApiBoundaryTests` and both `ToTuple()` and implicit conversion to `(double,double,double)` are exercised in `LineV080Tests.CoefficientsProjectPointsAndReportDistance`. Its tuple field aliases are also read and assigned there. This closes the `LineCoefficients` representation/conversion call-shape slice; no additional gap was identified for that type.

All public line and ray operations in the published archive have C# counterparts. The exact active source-test review found no production behavior mismatch; the direct coefficient samples and clipping cases close test-coverage gaps without production changes.

## Active curve-line/ray intersection tests

The pinned source commit has 27 active functions in `tests/bezier/intersection.rs`. Their assertion intent maps to these versioned C# checks:

| Rust source tests | C# evidence and disposition |
| --- | --- |
| `find_intersection_on_straight_line` | `CurveLineIntersectionV080Tests.FindsCrossingOfTwoLineCurves` checks one crossing and the pinned `(5,5)` point. |
| `find_intersection_with_vertical_ray`, `find_intersection_with_horizontal_ray` | `CurveLineIntersectionFixturesV080Tests.VerticalLineIntersectsPinnedStraightCurveAtCenter` and `.HorizontalLineIntersectsPinnedStraightCurveAtCenter` check one `(5,5)` hit for each orientation. |
| `no_intersection_if_line_does_not_cross_curve`, `find_intersection_on_straight_line_against_ray`, `dot_intersects_nothing` | `CurveLineIntersectionV080Tests.RayCanHitOutsideTheFiniteLineAndRejectsADegenerateLine` checks the finite miss, supporting-ray hit, and zero-length line misses for both APIs. |
| `find_intersection_on_curve`, `find_intersection_on_curve_short_line` | `CurveLineIntersectionV080Tests.FindsThreeIntersectionsAndCollinearEndpoints` checks the three ordered points; `CurveLineIntersectionFixturesV080Tests.ShortFiniteLineReturnsTheTwoPinnedCurveCrossings` checks the two points retained by the short finite segment. |
| `lines_intersect_at_start`, `lines_intersect_at_end`, `lines_intersect_start_to_end` | `CurveRayIntersectionFixturesV080Tests.LineCurvesIntersectAtThePinnedStartAndEndParameters` checks one hit, the source's start/end parameter side, and the shared `(4,4)` point for all three orientations. |
| `ray_intersects_collinear_line_1`, `_2`, `_3` | `CurveRayIntersectionFixturesV080Tests.CollinearRayReturnsBothEndpointsWithBacktrackingControlsAndReversedDirection` checks two ordered endpoint positions and strict `<0.001` parameter bounds for forward, backtracking-control, and reversed curves. |
| `ray_intersects_curve_1`, `_1a`, `_1b`, `_1c`, `_1d` | The five source inputs map to the five rows in `CurveRayIntersectionFixturesV080Tests.PinnedNearVerticalAndHorizontalRaysFindOneCurveHit`, each requiring exactly one hit. |
| `ray_intersects_curve_1e` | `CurveRayIntersectionFixturesV080Tests.ClippingRayVersionFindsTheSamePinnedSensitiveCurveHit` checks the clipping-based call returns one hit. |
| `roots_library_does_not_have_missing_root_bug`, `ray_missing_root_2`, `ray_missing_root_3` | `IntersectionRootRetentionV080Tests.BernsteinSolverRetainsPinnedNearRootForSmallCubicCoefficient` checks all three exact coefficient sets, the `<0.001` polynomial residual, and a returned root within `<0.01`. |
| `collide_close_to_circle_1`, `collide_close_to_circle_2` | `CurveLineIntersectionFixturesV080Tests.CloseToCircleIntersectionCountsStayWithinPinnedPerSegmentBounds` checks the at-most-one counts for case 1 and the zero clip results in both orders for case 2. In source case 2 the ray output is printed, but its proposed at-most-one assertion is commented out; the C# ray bound is supplemental. |
| `collinear_lines_1`, `collinear_lines_2` | `CurveLineIntersectionFixturesV080Tests.PinnedLargeCollinearCurvesIntersectAtMatchingRayPositionsInBothOrders` checks both source argument orders, two hits, and the `<0.01` distance between the returned curve point and ray-position point. |

The inventory contains all 27 source functions; the three rows already linked through the overlap/curve-clip audits remain linked there as well. This crosswalk classifies active assertions by their inputs and outputs; it does not claim every C# test is one-to-one with a Rust test. No additional unmatched active assertion or confirmed runtime mismatch was found in this module. Continue the remaining crate-wide declaration and assertion reconciliation under [FLO-012](PARITY_ISSUES/FLO-012-crate-wide-api-test-reconciliation.md).

## Active line-line/ray and line-bounds tests

The pinned 0.8.0 source commit has 13 active tests in `tests/line/intersection.rs`. Their assertion intent maps as follows:

| Rust test | C# evidence and disposition |
| --- | --- |
| `intersection_at_0_0` | `LineV080Tests.LineIntersectionAndRectangleClippingRespectBounds` verifies an interior line-line crossing, and the oracle suite verifies an intersection at `(0,0)`, but the Rust source's exact two segments crossing at the origin in both segment interiors are not directly reused. Bounded exact-input gap; tracked under FLO-012. |
| `intersection_at_other_point` | `LineExtendedV0_8_0Tests.LineAndRayIntersectionsMatchPinnedFixtures` checks the source segments and `(30,40)` point within `0.01`. |
| `ray_intersects_line`, `two_rays_intersect` | The same `LineAndRayIntersectionsMatchPinnedFixtures` method calls line-ray and ray-ray with the exact source segments and checks `(30,40)` within `0.01`. |
| `no_intersection` | `LineAndRayIntersectionsMatchPinnedFixtures` checks the exact source segments return false. |
| `line_in_bounds` | `LineExtendedV0_8_0Tests.ClippingSupportsReversedSegmentsAndBoundsAndRejectsOutsideSegments` checks the exact segment is preserved within `0.01`. |
| `horizontal_clipped_line` | Both-end clipping is covered by `LineV080Tests.LineIntersectionAndRectangleClippingRespectBounds` with a different horizontal segment; `ClippingSupportsReversedSegmentsAndBoundsAndRejectsOutsideSegments` uses the source segment but reversed bound corners. The exact source segment with normally ordered bounds is a bounded input-shape gap under FLO-012. |
| `horizontal_clipped_line_inside_to_outside` | `ClippingSupportsReversedSegmentsAndBoundsAndRejectsOutsideSegments` checks the exact input and clipped endpoint positions. |
| `horizontal_clipped_line_inside_to_outside_reverse` | The same C# method checks the exact reversed input and preserves output endpoint order. |
| `vertical_clipped_line_inside_to_outside` | The same C# method checks the exact vertical input and clipped endpoint positions. |
| `line_out_of_bounds_right`, `line_out_of_bounds_left`, `line_out_of_bounds_crossing` | The same C# method checks the exact three source inputs all return false. |

The two recorded deltas are exact-input coverage gaps, not evidence of a behavior mismatch. No new issue ID was needed. The source test rows link here; the separate curve-line/ray intersection module is crosswalked below.

## Active line-nearest tests

The pinned source commit has 10 active tests in `tests/line/nearest.rs`. Their assertion intent maps to the versioned C# suite:

| Rust test(s) | C# evidence and mapping |
| --- | --- |
| `nearest_x_axis_aligned_1`, `nearest_x_axis_aligned_2`, `nearest_y_axis_aligned_1`, `nearest_y_axis_aligned_2` | `LineExtendedV0_8_0Tests.NearestPointAndParameterExtendBeyondSegmentEndpoints` uses the same four lines and query point, checking the expected infinite-line projections; it additionally checks the horizontal line parameter. |
| `nearest_on_line`, `nearest_origin`, `nearest_origin_t` | The same method uses the exact diagonal and perpendicular construction; it checks the on-line projection, projection at the start point, and nearest parameter near zero. Rust's `nearest_origin` and `nearest_origin_t` also compare against a 0.01-step brute-force helper; the C# checks directly against the known expected start point and parameter instead. |
| `nearest_1` | `LineExtendedV0_8_0Tests.NearestPointMatchesThePinnedDenseParameterScan` uses the same `(0,0)->(10,7)` line, `(1,5)` query, and inclusive `-2.0..=3.0` scan at 0.01 steps, then applies the source `<0.1` point-distance bound. |
| `nearest_2`, `nearest_t_2` | `NearestPointAndParameterExtendBeyondSegmentEndpoints` uses the source line, exact `t=0.3` point, perpendicular query, and checks projected point and parameter within `0.01`. The Rust helper's separate sampled check that an on-line point is near `t=0.3` is replaced by this direct parameter assertion. |

The full active-test set is mapped; these helper-oracle substitutions do not establish an uncovered public behavior case. No new issue note was added.

## Active line-angle tests

The pinned source commit has six active tests in `tests/line/angle.rs`:

| Rust test | Assertion and C# mapping |
| --- | --- |
| `angle_on_x_axis_is_0` | Asserts `Line2D::angle()` is within `0.01` of zero. The C# public `Angle()` method exists, but no C# test directly checks this cardinal result. |
| `angle_on_x_axis_reversed_is_pi` | Asserts `Angle()` is within `0.01` of π. No direct C# cardinal-angle assertion covers this result. |
| `angle_on_y_axis_is_half_pi` | Asserts `Angle()` is within `0.01` of π/2. No direct C# cardinal-angle assertion covers this result. |
| `angle_on_y_axis_reversed_is_three_halfs_pi` | Asserts `Angle()` is within `0.01` of 3π/2. No direct C# cardinal-angle assertion covers this result. |
| `angle_between_45_degree_lines_1` | Asserts `angle_to` is within `0.01` of π/2 for two 45-degree diagonals. `GenericLineApiParityTests` tests `AngleTo` for an axis-aligned pair only, with the opposite orientation result 3π/2. The source's π/2 diagonal fixture and complementary output are not directly tested. |
| `angle_between_45_degree_lines_2` | Asserts `angle_to` is within `0.01` of 3π/2 for the reversed diagonal argument order. `GenericLineApiParityTests` checks 3π/2 using horizontal/vertical axes, not this exact diagonal fixture. |

Track the missing cardinal `Angle()` assertions and the untested complementary/diagonal `AngleTo` cases under FLO-012 as bounded test-coverage gaps. The existing C# call and output demonstrate one orientation only; no runtime mismatch is established.
