# flo_curves 0.8.0 nearest-point API audit

## Baseline and source

This review uses the published `flo_curves` 0.8.0 crate archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The public APIs are in `src/bezier/nearest_point.rs` and `src/bezier/roots/nearest_point_bezier_root_finder.rs`. `bezier/mod.rs` re-exports `nearest_point::*` and `roots::*`, so the root-finder helper is exposed from the Bézier module as well.

## Responsibilities and public API mapping

The APIs return the curve parameter `t` for a point on a cubic Bézier curve. The root-finder path builds the fifth-degree Bernstein polynomial for perpendicular candidates, considers both endpoints, and selects the candidate with minimum squared distance. The Newton APIs refine one or more estimates; the feature-seeded convenience function uses endpoint, midpoint, inflection, or loop-derived starting points.

| Rust 0.8.0 public function | C# mapping | Notes |
| --- | --- | --- |
| `nearest_point_on_curve<C>(&C, &C::Point) -> f64` | `BezierAlgorithms.NearestPointOnCurve<TCurve,TPoint>(...)` | Uses the Bézier root finder. |
| `nearest_point_on_curve_newton_raphson<C>(...) -> f64` | `BezierAlgorithms.NearestPointOnCurveNewtonRaphson<TCurve,TPoint>(...)` | Seeds from `curve.features(0.01)` and refines each seed for 12 iterations. |
| `nearest_point_on_curve_newton_raphson_with_estimate<C>(..., estimated_t, num_iterations: usize) -> f64` | `BezierAlgorithms.NearestPointOnCurveNewtonRaphsonWithEstimate<TCurve,TPoint>(..., nuint)` | Refines one estimate, exits on the source epsilon/singularity checks, and clamps the result to `[0,1]`. C# also provides an `int` convenience overload. |
| `nearest_point_on_curve_bezier_root_finder<C>(...) -> f64` | `BezierAlgorithms.NearestPointOnCurveBezierRootFinder<TCurve,TPoint>(...)` | Public through `pub use roots::*`; evaluates interior perpendicular roots and both endpoints. |

The C# APIs use `IBezierCurve<TCurve,TPoint>` and coordinate interfaces instead of Rust associated types and trait bounds. `Curve2DExtensions.NearestT`, `NearestPoint`, and `DistanceTo` are additional C# conveniences; they do not replace any source operation. The built-in `Curve<TPoint>` overloads similarly supplement the generic forms.

## Behavioral QA

The source commit's `tests/bezier/nearest_point_tests.rs` has 19 active `#[test]` functions covering straight and curved cases, Newton estimates, and two-dimensional point-grid/far-away sweeps. C# coverage is in `tests/FloCurves.Tests/NearestPointV080Tests.cs`; it exercises line projection, endpoint clamping, pinned fixtures, point grids, far-away queries, loop-derived Newton seeds, and multiple interior-minimum basins. The root-finder API audit is also linked from `API_AUDIT_V080_BEZIER_ROOTS.md`.

### Active source-test mapping

The following table maps every active test function in the embedded source revision. The three source cases that had no direct counterpart (`nearest_point_on_curve_newton_raphson_3`, `nearest_point_on_curve_6`, and the same second-curve query through Newton test 6) are now asserted with the source's walked-reference comparison in `NearestPointV080Tests.NewtonRaphsonMatchesPinnedEndEndpointSourceAssertion` and `RootFinderAndNewtonMatchPinnedFarEndpointSourceAssertions`.

| Rust source test | C# coverage | Comparison |
| --- | --- | --- |
| `nearest_point_on_straight_line_newton_raphson` | `NewtonRaphsonMatchesPinnedStraightLineSourceAssertion` | Same line/query and walked/projected point distance bounds. |
| `nearest_point_on_curve_newton_raphson_1` | `NewtonRaphsonMatchesPinnedInteriorCurveSourceAssertion` | Same cubic/query and walked-point distance bound. |
| `nearest_point_on_curve_newton_raphson_2` | `NewtonRaphsonMatchesPinnedStartEndpointSourceAssertion` | Same cubic/query and walked-point distance bound. |
| `nearest_point_on_curve_newton_raphson_3` | `NewtonRaphsonMatchesPinnedEndEndpointSourceAssertion` | Same cubic/query and walked-point distance bound. |
| `nearest_point_on_curve_newton_raphson_4` | `NewtonRefinementPassesPinnedFarAwayPointSweeps` | Same first cubic and 101-point offset sweep; perpendicularity and distance controls are retained when the walked points differ by at least 0.1. |
| `nearest_point_on_curve_newton_raphson_5` | `NewtonRefinementPassesPinnedFarAwayPointSweeps` | Same second cubic and 101-point offset sweep. |
| `nearest_point_on_curve_newton_raphson_6` | `RootFinderAndNewtonMatchPinnedFarEndpointSourceAssertions` | Same second cubic/query and walked-point distance bound. |
| `nearest_point_on_straight_line` | `RootFinderFindsClosestPointOnStraightCurve` | Analytic parameter and distance are pinned more tightly. |
| `nearest_point_on_curve_1` | `RootFinderReturnsAClosestParameterForInteriorAndEndpointCases` (`(100,130)`) | Same cubic/query; C# compares against a dense 10,001-sample distance minimum. |
| `nearest_point_on_curve_2` | Same theory (`(-10,100)`) | Same cubic/query; dense sample and endpoint clamp are checked. |
| `nearest_point_on_curve_3` | Same theory (`(240,220)`) | Same cubic/query; dense sample and endpoint behavior are checked. |
| `nearest_point_on_curve_4` | `RootFinderPassesPinnedFarAwayPointSweeps` | Same first cubic and 101-point offset sweep. |
| `nearest_point_on_curve_5` | Same sweep test | Same second cubic and 101-point offset sweep. |
| `nearest_point_on_curve_6` | `RootFinderAndNewtonMatchPinnedFarEndpointSourceAssertions` | Same second cubic/query and walked-point distance bound. |
| `nearest_point_on_curve_7` | `RootFinderMatchesPinnedOffCurveFixtureSeven` | Exact pinned parameter, point, and distance; stronger than the source's walked-point tolerance. |
| `nearest_point_on_curve_8` | `RootFinderPassesPinnedFarAwayPointSweeps` | Same third cubic and 101-point offset sweep. |
| `nearest_point_on_curve_9` | `RootFinderMatchesPinnedOffCurveFixtureNine` | Same literal curve/query with a dense sampled-minimum comparison. |
| `nearest_point_on_curve_10` | `RootFinderMatchesPinnedOffCurveFixtureTen` | Same literal curve/query with a dense sampled-minimum comparison. |
| `nearest_point_on_curve_11` | `RootFinderPassesPinnedPointGridFixture` | Same 100-by-100 grid with 10-unit spacing and walked-reference distance comparison. |

The Newton test numbered 7 is commented out in the Rust source as a known failure, so it is intentionally excluded from the active-test count and expected results. Several source assertions use a walked approximation rather than an exact parameter; C# preserves that tolerance intent, while separate analytic, fixture, or dense-sample checks provide independent QA for selected inputs.

Selected convenience-Newton assertions also have direct source-congruent regressions:

| Rust source test | Assertion | C# regression |
| --- | --- | --- |
| `nearest_point_on_straight_line_newton_raphson` | For the line from `(0,0)` to `(10,7)` and query `(1,5)`, the Newton result is within `0.1` of both the walked curve sample and the line's nearest point. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedStraightLineSourceAssertion`. |
| `nearest_point_on_curve_newton_raphson_1` | For the standard cubic and query `(100,130)`, the returned point is within `0.1` of the walked reference. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedInteriorCurveSourceAssertion`. |
| `nearest_point_on_curve_newton_raphson_2` | For the same cubic and query `(-10,100)`, the returned point is within `0.1` of the walked start-endpoint reference. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedStartEndpointSourceAssertion`. |
| `nearest_point_on_curve_newton_raphson_3` | For the same cubic and query `(240,220)`, the returned point is within `0.1` of the walked end-endpoint reference. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedEndEndpointSourceAssertion`. |

The corresponding source checks are against the embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the published archive itself does not package `tests/`. The source Newton test `nearest_point_on_curve_newton_raphson_7` remains commented out as a known failure and is intentionally not used as an expected result. All four public functions and all 19 active test functions in this source file now have explicit C# mappings. This remains a bounded source-file audit, not a complete nearest-point edge-case or crate-wide behavior audit.

## Version boundary and remaining scope

The exact flo_curves 0.3.1 tag `fccd933942532562557be2a61a706ebc0a1f1888` contains no `bezier/nearest_point.rs` or nearest-point root-finder module. Nearest-point operations therefore belong only to the 0.8.0 baseline; exposing them under `FloCurves.V0_3_1` would add APIs absent from that source version. This bounded audit does not establish full nearest-point edge-case parity or complete crate API coverage.

`BezierRootNearMultiplicityV080Tests.NearAndExactCriticalNearestPointCandidatesMatchPinnedRustRootFinder` adds four finite queries around critical query height `7/12`, where the fifth-degree stationarity polynomial has a near-multiple central root, plus the exact critical query. Offsets of `±1e-4` and `±1e-6` all terminate in the pinned source and C#; below-critical queries select an off-center candidate, while above-critical queries select the center. At exactly `7/12`, Windows and Linux Rust both return `t = 0.5` and point `(0.5, 0.75)`, and the C# result matches within `1e-8`. The same fixture checks three exact root profiles: `(t - 0.5)^2` returns no crossing roots; `(t - 0.5)^3` returns `t = 4.99999999999999833e-1`; and `(t - 0.5)^5` returns `t = 4.99681004384915251e-1`, about `3.19e-4` from the analytic root. Both Rust hosts agree, and C# matches within `1e-6`. These results verify four specific multiplicity probes for the published crossing-only root solver. The companion [root audit](API_AUDIT_V080_BEZIER_ROOTS.md) now also covers direct off-center degree-24 and degree-25 profiles; other higher-degree families remain unverified.

