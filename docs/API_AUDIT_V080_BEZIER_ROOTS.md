# flo_curves 0.8.0 Bézier roots API audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8.

`bezier/mod.rs` publicly exposes `roots`; `roots/mod.rs` re-exports the items from `polynomial_to_bezier`, `find_roots`, and `nearest_point_bezier_root_finder`. The root solver is a 0.8.0 API: the 0.3.1 source has no corresponding roots module.

## Public Rust API

- `polynomial_to_bezier<TPoint, const N: usize>([f64; N]) -> [TPoint; N]` requires `TPoint: Coordinate + Coordinate2D`. It converts ascending power-basis coefficients `c[0] + c[1]x + ...` into a degree-`N-1` Bézier control polygon. The returned points have evenly spaced x-coordinates over `[0,1]` and transformed y-coordinates.
- `find_x_intercept_newton_raphson<const N: usize>(SmallVec<[f64; N]>, estimated_t: f64) -> f64` iterates at most 30 times, returns once the function value is within `1e-10`, and returns its current estimate if the derivative is zero or iteration does not converge within the limit.
- `find_bezier_roots<TPoint, const N: usize>([TPoint; N]) -> SmallVec<[f64; 4]>` requires `TPoint: Coordinate + Coordinate2D`. It finds parameter values where the Bézier control polygon's y-coordinate crosses zero. The algorithm searches by subdivision and returns crossing roots in traversal order. As pinned by its source tests, it does not report tangent roots and has asymmetric handling of roots exactly at the endpoints.
- `nearest_point_on_curve_bezier_root_finder<C>(&C, &C::Point) -> f64` requires `C: BezierCurve + BezierCurve2D` and `C::Point: Coordinate + Coordinate2D`. It finds perpendicular candidates through a degree-five Bézier root problem, compares interior candidates with both endpoints, and returns the closest parameter.

## C# mapping

These source functions are exposed through `FloCurves.V0_8_0.Bezier.BezierAlgorithms`: `PolynomialToBezier`, `FindXInterceptNewtonRaphson`, `FindBezierRoots`, and `NearestPointOnCurveBezierRootFinder`. The generic nearest-point overload accepts `IBezierCurve<TCurve,TPoint>` as well as the built-in curve overloads; the same public surface also has the established convenience nearest-point wrappers described in `API_DIFFERENCES.md`.

C# replaces Rust's const-sized arrays and `SmallVec` with `IReadOnlyList<T>` parameters/results, since array length is a runtime property in this API. Point constraints map to `struct, IVectorCoordinate2D<TPoint>`. The named functions and the root search's crossing-only and endpoint behavior are represented; this inventory does not count the separate public `DeCasteljauN`, `DerivativeN`, or `SubdivideN` operations as root-module exports.

## Behavioral QA and audit result

The pinned Rust source tests are in `src/bezier/roots/{polynomial_to_bezier.rs,find_roots.rs}`; nearest-point tests are also in `tests/bezier/nearest_point_tests.rs` and the unit tests in `nearest_point_bezier_root_finder.rs`. C# coverage is in `ArbitraryDegreeBezierV080Tests`, `NearestPointRootFinderApiTests`, and `PointSolverRandomOracleV080Tests`. `ArbitraryDegreeBezierV080Tests` checks power-basis conversion over `[0,1]`, Newton intercept solving, a five-root polynomial, endpoint and tangent behavior, and `bezier-roots-0.8.0-rust.csv`, a multi-degree Rust oracle corpus. Nearest-point tests check pinned parameters and distance behavior, including the source's known commented-out fixture. `BezierRootRandomOracleV080Tests` supplements the 18 fixed polynomials with 512 deterministic control polygons (2–12 controls and y scales of `1e-6`, `1`, and `1e6`) and compares root counts, order, and values against the pinned archive within `1e-6`. The exact control-y profile `[1,-1,1,-1]` represents `(1-2t)^3`. It exceeded two minutes in the source run before interruption; static analysis shows the unbounded root loop eventually reaches a minimum-subnormal right-hand section that subdivides to the same crossing state indefinitely. C# uses the same loop and rules, so this is a source and port nontermination limitation. The exact case is excluded from the finite corpus and was not executed again.

Run these source-backed tests after changing the root solver or the 0.8.0 nearest-point implementation. The current API mapping contains every named public item re-exported from `bezier::roots`; no missing root API was found in this bounded audit.

Recheck these signatures against the published archive if the versioned Bézier API changes.

### Near-multiple crossing behavior

`BezierRootNearMultiplicityV080Tests.NearMultipleAndNoRootCasesMatchPinnedRustRootFinder` pins quadratic profiles `(t-0.5)^2 - ε` for `ε = 1e-4, 1e-8, 1e-12`, plus `(t-0.5)^2 + 1e-8`. The Rust solver returns two ordered crossings at the first two scales, one approximate crossing at `1e-12`, and no roots for the positive near-tangent profile. This is the published subdivision solver's observed crossing/precision behavior; it is not an analytic multiplicity guarantee. It complements the existing exact tangent and endpoint cases and does not rerun the known nonterminating exact triple-crossing profile. Probe processes were bounded to 2.5 seconds individually and all completed.
