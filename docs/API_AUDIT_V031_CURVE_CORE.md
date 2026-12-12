# flo_curves 0.3.1 Bézier Curve Core API Audit

## Baseline and exports

This audit uses the upstream `0.3.1` tag at commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/bezier/mod.rs` declares `curve` private and re-exports `curve::*`; the Bézier module therefore exports `BezierCurve`, `BezierCurveFactory`, the blanket `BezierCurve2D` trait, and `Curve<Coord>`.

## Rust trait surface

`BezierCurve` extends `Geo + Clone + Sized`. Its required methods are `start_point() -> Point`, `end_point() -> Point`, and `control_points() -> (Point, Point)`. Default methods are:

- `reverse<Curve: BezierCurveFactory<Point=Self::Point>(self) -> Curve`.
- `point_at_pos(f64) -> Point` and `t_for_point(&Point) -> Option<f64>`.
- `subdivide<Curve: BezierCurveFactory<Point=Self::Point>(&self, f64) -> (Curve, Curve)`.
- `bounding_box<Bounds: BoundingBox<Point=Self::Point>>(&self) -> Bounds` and `fast_bounding_box` with the same bound.
- `search_with_bounds<MatchFn: Fn(Point, Point) -> bool>(&self, max_error, match_fn) -> Vec<f64>`.
- `find_extremities(&self) -> Vec<f64>`.
- `estimate_length(&self, max_t: f64) -> f64` and `section<'a>(&'a self, t_min, t_max) -> CurveSection<'a, Self>`.

`BezierCurveFactory: BezierCurve` requires `from_points(start, controls, end) -> Self`. Its default methods are `from_curve<Curve: BezierCurve<Point=Self::Point>>(&Curve) -> Self` and `fit_from_points(&[Point], max_error) -> Option<Vec<Self>>`. The associated-point equality on `from_curve` and the output factory's `Self` type keep construction generic. `BezierCurve2D: BezierCurve` adds only `characteristics() -> CurveCategory` and `features(accuracy) -> CurveFeatures`; its blanket implementation applies when `Self::Point: Coordinate + Coordinate2D`.

## Public `subdivide4` function

The exact tag's `src/bezier/mod.rs` keeps `subdivide` private and re-exports its public function `subdivide4<Point: Coordinate>(t: f64, w1: Point, w2: Point, w3: Point, w4: Point) -> ((Point, Point, Point, Point), (Point, Point, Point, Point))`. The first returned tuple is the left section, the second the right; the shared join is the final point of the left and the initial point of the right. The control points are the successive de Casteljau interpolants. There is no parameter clamping or validation: `t=0` and `t=1` produce a degenerate endpoint section plus the original curve, and other finite values are evaluated by the same formula.

`FloCurves.V0_3_1.Bezier.BezierAlgorithms.Subdivide4<TPoint>` has the same generic coordinate contract and named `(Left, Right)` tuple structure. The scalar `double` overload is an additional C# convenience; Rust's generic `Coordinate` covers scalar `f64` itself. `IBezierCurve.Subdivide` also dispatches through this helper and retains the caller-selected output factory.

The tag tests `tests/bezier/subdivide.rs::subdivide_1` and `::subdivide_2` split scalar controls `(1,2,3,4)` at `t=0.33` and compare 100 samples of the left and right result against the matching source parameter intervals. Their shared `approx_equal` helper accepts absolute error below `1e-4`. `BezierV031Tests.DirectSubdivide4MatchesBothPinnedParameterRangesAndEndpointSplits` calls the public scalar and generic `Subdivide4` overloads directly, pins returned control ordering, mirrors both sample loops/tolerance, and checks endpoint splits. `CurveEvaluationAndSubdivisionsMatchTheOriginalParameterRanges` covers built-in `Curve<TPoint>` subdivision through its curve method. The Rust default `BezierCurve::subdivide<CurveOut: BezierCurveFactory<Point=Self::Point>>` additionally constructs both halves through a caller-selected output factory; that call shape is not exercised by the two upstream tests, so `CurveInterfaceSubdivideUsesCallerSelectedOutputFactory` dispatches through `IBezierCurve<Curve<Coord2>,Coord2>`, selects `FactoryCurve`, and compares every returned control and both mapped parameter intervals. Generic `CurveSection::Subdivide<TResultCurve>` has separate 0.3.1 coverage in `CurveSectionFactoryTests.Version031SectionsCanReturnCallerSelectedCurveFactories`.

## Concrete `Curve` type

`Curve<Coord: Coordinate>` is a public struct with public fields `start_point`, `end_point`, and `control_points: (Coord, Coord)`. It derives `Clone`, `Copy`, `Debug`, and `PartialEq`; it has no `Default`, `Eq`, or `Hash` implementation. It implements `Geo`, `BezierCurveFactory`, and `BezierCurve`. The factory's `from_points` initializes the three fields, and the trait accessors return their stored values. Trait-provided methods supply the rest of the core curve operations; there are no additional constructor arguments or public builder settings.

The parameterized length estimate samples from `t = max_t/16` through `15*max_t/16`, adding the distances between those successive samples. This deliberately does not include a final segment to `point_at_pos(max_t)`; the 0.3.1 test pins that behavior. `t_for_point` returns `None` when the point solver cannot find a close match. Other section, fitting, and curve-characteristic algorithm behavior is covered by their separate audits and is not repeated here.

## C# mapping and adaptations

The matching types are `FloCurves.V0_3_1.Bezier.IBezierCurve<TSelf,TPoint>`, `IBezierCurveFactory<TSelf,TPoint>`, `Curve2DExtensions`, and `Curve<TPoint>`. The curve interface inherits `IGeo<TPoint>` and requires `TSelf : IBezierCurve<TSelf,TPoint>` and `TPoint : struct, ICoordinate<TPoint>`. Its required members map to `Clone()`, `StartPoint`, `EndPoint`, and `ControlPoints`. Its default interface methods cover the Rust defaults with PascalCase names, nullable `double` for `Option<f64>`, `IReadOnlyList<double>` for vectors, factory constraints for reverse/subdivide, and `IBoundingBox<TBounds,TPoint>` for bounds. `Section` returns `CurveSection<TSelf,TPoint>`; C# carries the self type and point in the type instead of Rust's borrow lifetime.

`IBezierCurveFactory<TSelf,TPoint>` inherits the curve interface, requires static `FromPoints`, and has static virtual `FromCurve<TSource>` and `FitFromPoints`. Their source and output constraints match the Rust associated-point bounds. C# does not add `WithOffset` to this 0.3.1 factory surface; that operation is not in the pinned tag's `BezierCurveFactory`.

`Curve2DExtensions.Characteristics` and `.Features` map the two `BezierCurve2D` blanket methods. They accept any self-typed curve whose point implements `IVectorCoordinate2D<TPoint>`, which extends the coordinate contract plus 2D access. No nearest-point operations belong to the pinned 0.3.1 `BezierCurve2D` trait.

## Search bounds and extremities: source-test map

The pinned `search_bounds4<Point, MatchFn>(min_size, w1, w2, w3, w4, match) -> Vec<f64>` requires `Point: Coordinate` and `MatchFn: Fn(Point, Point) -> bool`. It recursively bisects the cubic at parameter midpoints, computes each half's exact cubic bounding box, and only descends when `match(min, max)` accepts that box. A half is accepted once its bounding-box diagonal squared is at most `min_size * min_size`; the returned parameter is the midpoint of that half's parameter interval. The pending halves are processed last-in-first-out, so the returned vector preserves traversal order rather than being sorted numerically. `min_size` is squared directly; the function does not clamp it or validate its sign.

`BezierCurve::search_with_bounds(max_error, match_fn)` supplies the four curve points to this helper and preserves the caller's predicate and result ordering. C# exposes the equivalent generic and scalar `BezierAlgorithms.SearchBounds4` overloads; `IBezierCurve.SearchWithBounds` delegates to the generic overload. The scalar overload is an additional C# convenience because Rust's generic coordinate contract also accepts scalar `f64`.

`BezierCurve::find_extremities() -> Vec<f64>` delegates to `bounds::find_extremities`; C# maps it through `IBezierCurve.FindExtremities`, `Curve<TPoint>.FindExtremities()`, and `BezierAlgorithms.FindExtremities<TPoint>`. The helper seeds its result with `1.0`, then appends in component order the in-range derivative roots and second-derivative candidate roots used by exact bounding-box evaluation. The returned candidates are not sorted or deduplicated; the initial `1.0` accounts for the endpoint in the bound calculation.

| Active 0.3.1 Rust assertion | C# coverage | Audit result |
| --- | --- | --- |
| `tests/bezier/search.rs::search_for_x_coordinate`: one interval for target `1.5`, and evaluating its returned parameter is within `0.01` of the target | `CurveSearchV031Tests.FindsTheParameterForAnXCoordinate`; the 11-row Rust oracle test also pins exact returned parameters | Covered; the oracle additionally pins the non-sorted output order and split-boundary two-result case. |
| `tests/bezier/search.rs::coordinate_outside_curve_produces_no_results`: target `5` yields no matching interval | `CurveSearchV031Tests.CoordinatesOutsideTheCurveHaveNoMatches` | Covered. |
| `tests/bezier/bounds.rs::get_straight_line_bounds`: exact endpoint bounds for linear controls | `CurveGeometryV031Tests.StraightLineBoundsMatchThePinnedEndpoints` | Covered; this exercises extrema indirectly through `bounding_box4`. |
| `tests/bezier/bounds.rs::get_curved_line_bounds`: interior minimum and endpoint maximum within `0.0001` | `CurveGeometryV031Tests.CurvedBoundsIncludeTheInteriorMinimum` | Covered; this exercises the extremity candidates indirectly. |

The upstream tests do not call `BezierCurve::search_with_bounds` or `find_extremities` directly. The search helper itself is covered by the two source search tests and the C# Rust-oracle matrix. C# now directly exercises both public interface defaults in `CurveSearchV031Tests.CurveSearchAndExtremityDefaultsMatchPinned031Results`: the search result matches the pinned 0.5 fixture row and the extremity list includes its endpoint and interior derivative root. This covers the C# trait-default wiring without claiming additional upstream direct-call assertions; no behavior mismatch was found.

C# `Curve<TPoint>` is a mutable value-type struct with public settable properties instead of Rust's public fields. It constrains `TPoint : struct, ICoordinate<TPoint>`, implements the same self-typed factory/curve contracts and `IGeo<TPoint>` through that interface, and explicitly provides `Clone`. Its `IEquatable`, `==`, `!=`, and `GetHashCode` members adapt Rust's derived `PartialEq` and add .NET hash/equality conveniences; coordinate floating-point equality preserves NaN inequality. C# `default(Curve<TPoint>)` constructs a zero-valued struct, while the Rust type has no `Default` implementation. Rust `Debug` has no directly equivalent C# trait implementation.

## Curve-section active source-test map

The six active assertions in `tests/bezier/section.rs` at exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` map to `CurveSectionV031Tests` as follows:

| Rust source test | C# coverage |
| --- | --- |
| `section_points_match` | `SectionParametersAndPointsMapToTheOriginalCurve` checks the original parameter interval over eleven points. |
| `generate_curve_from_section` | `CurveFactoryConvertsASectionThroughItsFromCurveDefault` directly calls `Curve<Coord2>.FromCurve(section)` and checks the same interval and tolerance. Existing coverage also checks the `ToCurve()` convenience. |
| `section_of_section` | `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` verifies the composed interval and mapped points. |
| `recover_original_t_values` and `recover_original_t_values_from_subsection` | The C# tests assert the nested interval and the top-level interval (0.25, 0.75). The exact top-level (0.2, 0.6) assertion is tracked in [FLO-013](PARITY_ISSUES/FLO-013-versioned-curve-section-assertions.md). |
| `map_t_values_back_to_section` | `SectionParametersAndPointsMapToTheOriginalCurve` checks the start, midpoint, and end mappings. |

Before this addition, the conversion assertion used only the C# `ToCurve()` helper, while the source test calls the public `Curve::from_curve` factory. The direct factory call closes that call-shape gap without changing the implementation. No source behavior mismatch was found.

## Top-level curve-construction source-test map

The exact-tag `tests/bez.rs::read_curve_control_points` constructs a curve from start `(1,1)`, controls `(3,3)` and `(4,4)`, and end `(2,2)`, then checks all four public accessors. `BezierV031Tests.CurveFactoryPreservesThePinnedStartEndAndControlPoints` now asserts those exact values directly. `tests/bez.rs::read_curve_points` uses the same controls and compares 100 evaluations against `de_casteljau4` with error `<0.001`; `BezierV031Tests.CurveEvaluationAndSubdivisionsMatchTheOriginalParameterRanges` already mirrors those samples and tolerance while also checking both subdivided parameter intervals.

## Existing core coverage and result

`BezierV031Tests` covers value equality including NaN, point evaluation, stored endpoints and controls, subdivision, reversal, factory conversion, and the fixed 0.3.1 length sampling. `CurveLengthV031Tests` differentially pins `max_t` equal to zero, a partial positive value, one, a value above one, a negative value, and a degenerate point curve against the exact tag. `CurveGeometryV031Tests` exercises bounds and tangent behavior. `CurveSectionV031Tests` covers section mapping and custom generic curves. `CurveCharacteristicsV031Tests` and `CurveCharacteristicsRustOracleTests` exercise the two 2D blanket extension methods; their classifier and feature algorithm evidence remains in `API_AUDIT_V031_CURVE_CHARACTERISTICS.md`.

The trait bounds and public members map to C# with the field/property, Rust borrow lifetime, explicit `Clone`, `Option`/nullable, and derived equality/debug adaptations above. No missing public core symbol or confirmed behavior gap was found in this bounded audit.


## Tangent source-test crosswalk

The active tests/bezier/tangent.rs::calculate_tangent_for_straight_line fixture uses the cubic from (0,1) through controls (0.5,1.5) and (1.5,2.5) to (2,3). CurveGeometryV031Tests.StraightLineTangentMatchesThePinnedDerivativeAtSeveralParameters checks the exact (2.25,2.25) tangent at t=0.5 and equal x/y components at t=0, 0.5, 0.7, and 1, matching all source assertions.

## Normal source-test crosswalk

The exact-tag tests/bezier/normal.rs::normal_for_line_is_straight_up uses the cubic from (0,0) through (3,0)/(7,0) to (10,0), then checks the raw midpoint normal has near-zero x and positive y; CurveNormalV031Tests.NormalForStraightLinePointsUp uses the same points and limits. normal_at_start_of_curve_matches_control_points uses controls (0,1)/(7,0) at t=0 and asserts a negative x normal with near-zero y; CurveNormalV031Tests.NormalAtCurveStartFollowsTheFirstControlPoint matches those inputs and predicates.