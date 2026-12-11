# flo_curves 0.8.0 Bézier Curve Core API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8. `src/bezier/mod.rs` declares `curve` private and re-exports `curve::*`, exposing `BezierCurve`, `BezierCurveFactory`, the blanket `BezierCurve2D` implementation, and `Curve<Coord>` through `bezier`.

## Rust trait surface

`BezierCurve: Geo + Clone + Sized` requires `start_point()`, `end_point()`, and `control_points()`. The default method `all_points()` returns the start, both controls, and end. The remaining defaults are:

- `reverse<Curve: BezierCurveFactory<Point=Self::Point>>(&self) -> Curve`.
- `point_at_pos(f64) -> Point` and `t_for_point(&Point) -> Option<f64>`.
- `subdivide<Curve: BezierCurveFactory<Point=Self::Point>>(&self, f64) -> (Curve, Curve)`.
- `bounding_box<Bounds: BoundingBox<Point=Self::Point>>(&self) -> Bounds` and `fast_bounding_box` with the same bound.
- `search_with_bounds<MatchFn: Fn(Point, Point) -> bool>(&self, max_error, match_fn) -> Vec<f64>`.
- `find_extremities(&self) -> Vec<f64>` and `estimate_length(&self) -> f64`.
- `section(&self, t_min, t_max) -> CurveSection<'_, Self>`.

`BezierCurveFactory: BezierCurve` requires `from_points(start, controls, end) -> Self`. Its defaults are `from_curve<Curve: BezierCurve<Point=Self::Point>>(&Curve) -> Self`, `fit_from_points(&[Point], max_error) -> Option<Vec<Self>>`, and `with_offset(&self, offset: Point) -> Self`. These methods preserve the source point type while allowing factory-selected result types. No default fit error or offset is supplied.

`BezierCurve2D: BezierCurve` is blanket implemented when `Self::Point: Coordinate + Coordinate2D`. Its public methods are `characteristics()`, `features(accuracy)`, `nearest_t(&Point) -> f64`, `nearest_point(&Point) -> Point`, `distance_to(&Point) -> f64`, and `flatness() -> f64`. The nearest-point method internals and characteristic algorithms are covered by separate audits and are not repeated here.

## Concrete `Curve` type

`Curve<Coord: Coordinate>` has public fields `start_point`, `end_point`, and `control_points: (Coord, Coord)`. It derives `Clone`, `Copy`, `Debug`, and `PartialEq`; it does not implement `Default`, `Eq`, or `Hash`. It implements `Geo`, `BezierCurveFactory`, `BezierCurve`, and `HasBoundingBox`. Its factory constructor stores the supplied points and its required curve accessors return those fields.

The 0.8.0 curve core adds `all_points` and `with_offset` relative to the 0.3.1 trait surface. The length API also changes: 0.3.1 takes a `max_t` and samples a partial parameter range, while 0.8.0 estimates the whole curve through `curve_length(self, 0.01)`. Detailed section behavior remains in the section audit.

## C# mapping and adaptations

The matching C# API is in `FloCurves.V0_8_0.Bezier`: `IBezierCurve<TSelf,TPoint>`, `IBezierCurveFactory<TSelf,TPoint>`, `Curve2DExtensions`, and `Curve<TPoint>`. `IBezierCurve` inherits `IGeo<TPoint>`, requires `TSelf : IBezierCurve<TSelf,TPoint>` and `TPoint : struct, ICoordinate<TPoint>`, and maps all required accessors and Rust defaults to `Clone`, `StartPoint`, `EndPoint`, `ControlPoints`, `AllPoints`, `Reverse`, `PointAtPos`, `TForPoint`, `Subdivide`, bounds, search, extremities, length, and `Section` members. `Option<f64>` maps to nullable `double`; returned Rust vectors map to `IReadOnlyList`. Generic curve and bounds factories use `IBezierCurveFactory<TCurve,TPoint>` and `IBoundingBox<TBounds,TPoint>` constraints.

The C# length surface has `CurveLength(maxError)`, `EstimateLength()`, and `EstimateLength(maxError)`. The parameterless estimate uses the same `0.01` tolerance as Rust; the explicit-error form adapts Rust's public `curve_length` operation. `Section` carries the curve and point types in `CurveSection<TSelf,TPoint>` rather than Rust's borrow lifetime.

`IBezierCurveFactory` requires static `FromPoints` and provides static virtual `FromCurve<TSource>`, `FitFromPoints`, and instance `WithOffset`. Their generic point/factory constraints and output types map the Rust associated-point contracts. C# accepts curve values and `IReadOnlyList<TPoint>` where Rust takes a borrowed curve or slice; these preserve the data contract without requiring a Rust lifetime.

`Curve2DExtensions` maps all six `BezierCurve2D` methods as extensions on any compatible self-typed curve. Its point bound `struct, IVectorCoordinate2D<TPoint>` corresponds to the blanket implementation's coordinate plus 2D requirement. This is an extension-method adaptation; C# does not declare a separate `BezierCurve2D` interface.

C# `Curve<TPoint>` is a mutable value-type struct with PascalCase settable properties in place of Rust's public fields. It constrains `TPoint : struct, ICoordinate<TPoint>`, implements the factory and curve interfaces, and implements `IHasBoundingBox<TPoint>`, corresponding to Rust's `HasBoundingBox`. Its `IEquatable`, `==`, `!=`, and `GetHashCode` members adapt `PartialEq` and add .NET hash/equality conveniences. Struct assignment supplies value-copy behavior; `Clone()` is explicit. Floating-point equality keeps NaN unequal. `default(Curve<TPoint>)` is zero-initialized in C#, whereas Rust defines no `Default` implementation. Rust `Debug` has no directly equivalent C# trait surface.

`AllPoints()` is a virtual interface default and can be overridden by custom C# curves; generic consumers can therefore respect custom all-point representation. `AllPointsDispatchV080Tests` pins that dispatch. Fitting and characteristic algorithm details remain in their separate records.

## Search bounds and extremities: archive-backed coverage map

The published archive baseline is identified above by its checksum and `.cargo_vcs_info.json` commit. Its public search function is `search_bounds4<Point, MatchFn>(min_size, w1, w2, w3, w4, match_fn) -> Vec<f64>`, with `Point: Coordinate` and `MatchFn: Fn(Point, Point) -> bool`; the curve default `search_with_bounds(max_error, match_fn)` delegates using the curve's four points. The C# counterparts are generic and scalar `BezierAlgorithms.SearchBounds4` plus `IBezierCurve.SearchWithBounds`. The scalar overload is a C# convenience over Rust's generic scalar coordinate contract.

The search recursively bisects the curve, tests each half's exact bounding box with the caller predicate, and returns a midpoint estimate once `diagonal.dot(diagonal) <= min_size * min_size`. Its pending halves are processed LIFO, so matching parameters retain traversal order and are not sorted. `max_error` is passed through as `min_size`; the search does not normalize or clamp it. The C# internal implementation follows the same split, predicate, threshold, and append order.

The 0.8.0 `find_extremities<Point: Coordinate>(w1, w2, w3, w4) -> Vec<f64>` helper and `BezierCurve::find_extremities() -> Vec<f64>` default map to `BezierAlgorithms.FindExtremities<TPoint>` and `IBezierCurve.FindExtremities`. As in 0.3.1, the helper returns ordered candidate parameters for exact bounds calculation; it seeds `1.0` and appends in-range derivative candidates without sorting or deduplication. No signature or search/extremity behavior difference from the 0.3.1 core contract was identified.

| Observable source behavior/assertion | C# test coverage | Result |
| --- | --- | --- |
| `tests/bezier/search.rs::search_for_x_coordinate`: one scalar x-target result, evaluated within `0.01` | `CurveSearchV080Tests.FindsTheParameterForAnXCoordinate` | Direct source-test mapping. |
| `tests/bezier/search.rs::coordinate_outside_curve_produces_no_results`: target `5` outside the curve yields an empty result | `CurveSearchV080Tests.CoordinatesOutsideTheCurveHaveNoMatches` | Direct source-test mapping. |
| Generic `Coord2` bounds predicate | `CurveSearchV080Tests.SearchesGenericCoordinateBounds` | C# overload-contract test beyond the source's scalar cases. |
| Three matching branches retain Rust traversal order: `[0.849609375, 0.568359375, 0.0830078125]` | `CurveSearchV080Tests.ReturnsAllMatchingBranchesInRustTraversalOrder` | Archive-backed output case beyond the upstream two active assertions. |
| Default curve method forwards its four points and predicate to `search_bounds4` | `CurveSearchV080Tests.CurveDefaultSearchWithBoundsForwardsItsControlPointsAndPredicate` | Direct interface-default regression. |
| Exact bounds use curve extremity candidates | `CurveGeometryV080Tests` curved and straight bound assertions; `CurveSearchV080Tests.CurveSearchAndExtremityDefaultsMatchPinned080Results` | Curve bounding boxes and the ordered `FindExtremities` vector are directly checked. |

The published crate artifact contains the implementation source but does not package the upstream `tests/` directory; `tests/bezier/search.rs` was read at its embedded source revision `59e235e20cf1d2de919d257a9eead53f49671128` (Git blob SHA `568b7291001d16b153e234de6ec5ba856b436cc2`). The tests assert a matching scalar parameter within tolerance and the no-match case; the C# suite additionally covers traversal order, direct interface defaults, and direct extremity output. No production discrepancy or missing search behavior was found.

The published crate artifact does not package `tests/`; the active `tests/bezier/bounds.rs` at the embedded source commit contains two assertions. `get_straight_line_bounds` maps to `CurveGeometryV080Tests.StraightCubicBoundsMatchItsEndpoints`; `get_curved_line_bounds` maps to `CurveGeometryV080Tests.BoundsFindTheInteriorCurveExtremum`. The public `bounding_box4` function maps to `BezierAlgorithms.BoundingBox4<TPoint>` and its caller-selected `TBounds` overload; `BezierBoundsOutputV080Tests.CubicBoundingBoxPreservesCallerSelectedBoundingBoxType` covers that generic output shape. The curve methods `bounding_box` and `fast_bounding_box` map to `Curve<TPoint>.BoundingBox`/`FastBoundingBox` and the `IBezierCurve` defaults; curve and path tests exercise both exact and fast bounds.

The active bounds source tests do not call `find_extremities` directly. `CurveGeometryV080Tests.FindExtremitiesReturnsThePinnedOrderedParameters` checks the public helper and `Curve.FindExtremities()` on a symmetric arch, where the ordered candidates are `[1.0, 0.5]` and the exact box is `[(0,0), (1,1.5)]`. `CurveSearchV080Tests.CurveSearchAndExtremityDefaultsMatchPinned080Results` also pins the ordered vector for a curve with three candidates. No API or behavior mismatch was found.

## Existing core coverage and result

`BezierV080Tests` covers curve equality including NaN, evaluation, subdivision, reversal, generic factory conversion, and full-curve length estimates. `CurveGeometryV080Tests` covers bounds, tangent, and normal operations; `CurveSectionV080Tests` covers section mapping and custom self-typed curves. `CurveCharacteristicsV080Tests` and `CurveCharacteristicsRustOracleTests` exercise the 2D extension methods. `AllPointsDispatchV080Tests` covers the 0.8.0 all-points override behavior.

## Normal and tangent source-test map

The active source tests were read at embedded commit `59e235e20cf1d2de919d257a9eead53f49671128`: `tests/bezier/normal.rs` (Git blob SHA `358526a6096b69a1371fc9a23efdeafd2094aa60`) and `tests/bezier/tangent.rs` (blob SHA `e810e64cb9cf0d010e3aa19e0947ade6b19dabf7`). `NormalCurve` is blanket-implemented for `BezierCurve` when its point implements `Normalize`; C# maps `normal_at_pos` to concrete/generic `CurveGeometryExtensions.NormalAtPos`, while `ICoordinate2D` vector points provide the customization hook through `IVectorCoordinate2D<TPoint>.ToNormal`. Rust `Tangent<Curve>` maps to C# `Tangent<TPoint>` with built-in and generic `From<TCurve>` overloads; `tangent()` maps to `At`, and the separate `tangent_at_pos` default maps to `CurveGeometryExtensions.TangentAtPos` / `Curve<TPoint>.TangentAtPos`. The endpoint epsilon is applied by `normal_at_pos`/`tangent_at_pos`, not by the standalone `Tangent::tangent` calculation.

| Pinned Rust assertion | Existing or added C# coverage |
| --- | --- |
| `normal_for_line_is_straight_up` | `CurveGeometryV080Tests.NormalIsTheUnnormalizedCounterclockwisePerpendicular` checks the raw normal direction. |
| `normal_for_short_line_is_straight_up_1`, `_2`, `_2_t_0` | `CurveNormalV080Tests.ShortLineAtOriginHasUpwardNormal`, `ShortLineAwayFromOriginHasUpwardNormalAtMidpoint`, and `ShortLineAwayFromOriginHasUpwardNormalAtStart`. |
| `normal_for_short_line_is_straight_up_overlapping_control_points_inside_line`, `_t_0`, `_t_1` | `ShortLineWithOverlappingControlPointsKeepsUpwardNormalThroughoutInterior`, `...AtStart`, and `...AtEnd`. |
| `normal_for_short_diagonal_line_is_diagonal`, `normal_for_short_diagonal_line_is_diagonal_overlapping_points` | `ShortDiagonalLineHasNorthwestNormalAcrossTheParameterRange` and `ShortDiagonalLineWithOverlappingControlPointsHasNorthwestNormalAcrossTheParameterRange`. |
| `normal_for_point`, `normal_at_start_of_curve_matches_control_points` | `PointCurveHasZeroNormal` and `NormalAtStartFollowsTheFirstControlPoint`. |
| `calculate_tangent_for_straight_line` | `CurveGeometryV080Tests.DerivativesAndTangentMatchTheRustFixtures` already checked `At(0.5)` and the `TangentAtPos` convenience. It now also checks equal x/y components at `t = 0, 0.5, 0.7, 1`, matching every active assertion. |

Before this map, normal tests covered all eleven Rust normal tests, but the tangent fixture's endpoint and `t = 0.7` component assertions were missing, and the generic C# normal/tangent extension overloads had no direct custom-curve test. The focused regression `CurveNormalV080Tests.GenericCurveNormalAndTangentHelpersAcceptNonBuiltInCurves` now invokes those generic overloads and `Tangent<TPoint>.From<TCurve>` on a non-built-in `IBezierCurve` implementation. This verifies the public generic call shapes; no production behavior discrepancy was found.

The pinned archive's public methods, generic bounds, and concrete `Curve` traits map to the versioned C# surface. The version-only additions and the field/property, lifetime, value-copy, equality, and `Debug` adaptations are recorded above. No missing public core symbol or confirmed behavior gap was found.

## Curve-section active source-test map

The active assertions in `tests/bezier/section.rs` at the pinned source commit map as follows:

| Rust test/assertion | C# coverage |
| --- | --- |
| `section_points_match`: sampled section positions correspond to the original parameter interval | `CurveSectionV080Tests.SectionParametersAndPointsMapToTheOriginalCurve` |
| `generate_curve_from_section`: factory conversion preserves sampled geometry | `CurveSectionV080Tests.CurveFactoryConvertsASectionThroughItsFromCurveDefault` directly invokes `Curve<Coord2>.FromCurve(section)`; `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` also checks the `ToCurve` convenience. |
| `section_of_section`: subsection positions map to the composed original interval | `CurveSectionV080Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` checks the composed interval `(0.375,0.625)` but does not sample subsection points against the original curve; this assertion gap is tracked by FLO-013. |
| `recover_original_t_values` and `map_t_values_back_to_section` | `CurveSectionV080Tests.SectionParametersAndPointsMapToTheOriginalCurve` checks original values `(0.25,0.75)`, not the source test's `(0.2,0.6)`; the separate `(0.2,0.6)` mapping test does not assert `OriginalCurveTValues`. This exact interval assertion gap is tracked by FLO-013. |
| `recover_original_t_values_from_subsection` | `CurveSectionV080Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` |

The source has six active tests. Before this mapping, conversion geometry was covered through `ToCurve`, and the generic factory default was tested on a full curve, but no test passed a `CurveSection` to `Curve<TPoint>.FromCurve`. The added direct call closes that overload gap. The exact `(0.2,0.6)` `OriginalCurveTValues` assertion and nested-section point samples remain uncovered in C# and are tracked by FLO-013; no runtime mismatch is established.

## Curve-characteristics source-test map

The active `tests/bezier/characteristics.rs` assertions at embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128` map to the versioned C# surface as follows:

| Rust source assertion | C# coverage |
| --- | --- |
| `detect_loop_1`: blanket `curve.characteristics()` classifies the first loop as `Loop` | `CurveCharacteristicsV080Tests.PublicCharacteristicsAndFeaturesExtensionsMatchPinnedLoopCases` directly calls the C# `Characteristics()` extension on that exact curve. |
| `detect_loop_2`: free `characterize_curve(&curve)` classifies the translated loop | `CurveCharacteristicsV080Tests.DetectsPinnedLoopAndReturnsMatchingIntersectionParameters` checks `BezierAlgorithms.CharacterizeCurve` for the exact controls. |
| `detect_loop_2_features`: `features_for_curve(&curve, 0.01)` returns a loop whose evaluated points meet within tolerance | The same C# test checks `BezierAlgorithms.FeaturesForCurve`; the new extension test additionally exercises `Features(0.01)` on the exact translated source curve. |

The separate `CurveCharacteristicsRustOracleTests.RandomizedClassifierCorpusMatchesPinned080Rust` compares categories, feature kinds, and parameters/loop points for 4,096 generated inputs against the Windows/Linux fixtures from the published 0.8.0 archive. The active upstream file contains only the three loop assertions above; the C# suite additionally covers inflection, cusp/arch, linear/point, reversal, and degenerate cases. No source assertion is unmapped and no algorithm mismatch was found; the added calls close direct extension-method coverage.

## Derivative helper source-test map

At embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `src/bezier/derivative.rs` exports `derivative4<Point: Coordinate>(w1, w2, w3, w4) -> (Point, Point, Point)`, `derivative3<Point: Coordinate>(wn1, wn2, wn3) -> (Point, Point)`, and `derivative2<Point: Coordinate>(wnn1, wnn2) -> Point`. They return adjacent control-point differences scaled by three, scaled by two, or unscaled, respectively. C# maps these to scalar overloads and generic `TPoint : struct, ICoordinate<TPoint>` overloads on `BezierAlgorithms`.

The only active upstream assertion in `tests/bezier/derivative.rs::take_first_derivative` checks the scalar `derivative4(1, 2, 3, 4) == (3, 3, 3)`. `CurveGeometryV080Tests.DerivativesAndTangentMatchTheRustFixtures` already checks generic `Derivative4<Coord2>`, and `CurveCharacteristicsV080Tests.AssertInflection` calls generic `Derivative4` and `Derivative3` as part of its curvature calculation. No existing 0.8.0 test called the scalar `Derivative3`/`Derivative2` overloads or generic `Derivative2`; the focused `ScalarAndGenericDerivativeHelpersMatchTheirControlPointDifferences` test now checks all three scalar and all three generic overloads with distinct component values. These additions cover public overload shapes and difference ordering; no production mismatch was found.

## 0.8.0 point-to-parameter source-test map

The active assertions in `tests/bezier/solve.rs` at embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128` map to `PointSolverV080Tests` as follows:

| Rust source test/assertion | C# coverage |
| --- | --- |
| `basis_solve_middle`: two scalar middle-root inputs | `SolvesMonotonicAndNonMonotonicScalarFixtures`; the second input `(0,1,2,3; 1.5)` was missing and is now asserted directly. |
| `basis_solve_many`: every returned root evaluates to the requested point for three control profiles and 17 endpoint-inclusive samples | The same test runs those three profiles over `0..=16` and evaluates every returned root with `BezierAlgorithms.Basis`. |
| `solve_t_for_pos` and `solve_t_for_many_positions` | `FindsParametersForCurvePointsAndRejectsDistantPoints` checks `t=0.3333` and the full `0.0` through `0.9` source grid. |
| `solve_t_for_start`, `solve_t_for_end`, and `solve_t_for_out_of_bounds` | The same test checks exact endpoint parameters and a null result for the distant point. |

The C# generic default-interface call shape is also exercised by `PointSolverV080Tests.GenericSolverUsesCustomCurvePointEvaluation`: it stores a non-built-in curve as `IBezierCurve<AlternateEvaluationCurve, Coord2>` and invokes `TForPoint` on that interface, whose default uses the curve's custom `PointAtPos`. The 2,048-query host-specific oracle and monotone/adversarial corpora provide additional coverage beyond the seven active solve tests. No production difference was found; the missing second scalar middle-root assertion is now covered.

## Top-level curve construction and evaluation source-test crosswalk

The active tests/bezier/mod.rs::read_curve_control_points fixture constructs start (1,1), controls (3,3)/(4,4), and end (2,2); BezierV080Tests.CurveFactoryPreservesThePinnedStartEndAndControlPoints asserts all four exact values. read_curve_points uses the same control points and compares 100 evaluations with de_casteljau4 at t values 0 through 0.99 using distance <0.001; BezierV080Tests.CurveEvaluationAndSubdivisionsMatchTheOriginalParameterRanges mirrors those samples and tolerance. These module-level cases are fully represented in the versioned C# suite.