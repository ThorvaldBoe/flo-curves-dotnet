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

The following active convenience-Newton assertions were missing direct translations and are now covered:

| Rust source test | Assertion | C# regression |
| --- | --- | --- |
| `nearest_point_on_straight_line_newton_raphson` | For the line from `(0,0)` to `(10,7)` and query `(1,5)`, the Newton result is within `0.1` of both the walked curve sample and the line's nearest point. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedStraightLineSourceAssertion`. |
| `nearest_point_on_curve_newton_raphson_1` | For the standard cubic and query `(100,130)`, the returned point is within `0.1` of the walked reference. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedInteriorCurveSourceAssertion`. |
| `nearest_point_on_curve_newton_raphson_2` | For the same cubic and query `(-10,100)`, the returned point is within `0.1` of the walked start-endpoint reference. | `NearestPointV080Tests.NewtonRaphsonMatchesPinnedStartEndpointSourceAssertion`. |

The corresponding source checks are against the embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the published archive itself does not package `tests/`. The source Newton test `nearest_point_on_curve_newton_raphson_7` remains commented out as a known failure and is intentionally not used as an expected result. This review confirms all four public functions have C# mappings, but does not claim a one-to-one audit of every assertion in the 19 active upstream tests; the existing audit also records root-finder fixture coverage and host-specific comparisons.

## Version boundary and remaining scope

The exact flo_curves 0.3.1 tag `fccd933942532562557be2a61a706ebc0a1f1888` contains no `bezier/nearest_point.rs` or nearest-point root-finder module. Nearest-point operations therefore belong only to the 0.8.0 baseline; exposing them under `FloCurves.V0_3_1` would add APIs absent from that source version. This bounded audit does not establish full nearest-point edge-case parity or complete crate API coverage.

`BezierRootNearMultiplicityV080Tests.NearCriticalNearestPointCandidatesMatchPinnedRustRootFinder` adds four finite queries on a symmetric arch around the critical query height `7/12`, where the fifth-degree stationarity polynomial has a near-multiple central root. Offsets of `±1e-4` and `±1e-6` all terminate in the pinned source and C#; the below-critical queries select an off-center candidate, while the above-critical queries select the center. The fixture records the exact Rust parameter and evaluated point, compared within `1e-8`. This verifies the composition of nearest-point candidate generation with the published crossing-only root solver; it does not claim the exact critical query is safe, or broaden guarantees for arbitrary higher-multiplicity roots.

