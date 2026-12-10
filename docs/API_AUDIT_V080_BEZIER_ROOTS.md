# flo_curves 0.8.0 Bézier roots API audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8.

`bezier/mod.rs` publicly exposes `roots`; `roots/mod.rs` re-exports the items from `polynomial_to_bezier`, `find_roots`, and `nearest_point_bezier_root_finder`. The public `bezier::roots` API is 0.8.0-only: 0.3.1 has no corresponding module, though its separate `bezier::solve` module privately uses `roots` 0.0.6; see [the 0.3.1 solver audit](API_AUDIT_V031_CURVE_SOLVING.md).

## Public Rust API

- `polynomial_to_bezier<TPoint, const N: usize>([f64; N]) -> [TPoint; N]` requires `TPoint: Coordinate + Coordinate2D`. It converts ascending power-basis coefficients `c[0] + c[1]x + ...` into a degree-`N-1` Bézier control polygon. The returned points have evenly spaced x-coordinates over `[0,1]` and transformed y-coordinates.
- `find_x_intercept_newton_raphson<const N: usize>(SmallVec<[f64; N]>, estimated_t: f64) -> f64` iterates at most 30 times, returns once the function value is within `1e-10`, and returns its current estimate if the derivative is zero or iteration does not converge within the limit.
- `find_bezier_roots<TPoint, const N: usize>([TPoint; N]) -> SmallVec<[f64; 4]>` requires `TPoint: Coordinate + Coordinate2D`. It finds x-coordinate values where the Bézier control polygon's y-coordinate crosses zero. The algorithm searches by subdivision and returns crossings in traversal order. For `polynomial_to_bezier` output, x controls are evenly spaced over `[0,1]`, so the returned x-coordinate is also the polynomial parameter; with other x controls it returns the curve's x-coordinate at each crossing, not normalized parameter `t`. As pinned by its source tests, it does not report tangent roots and has asymmetric handling of roots exactly at the endpoints.
- `nearest_point_on_curve_bezier_root_finder<C>(&C, &C::Point) -> f64` requires `C: BezierCurve + BezierCurve2D` and `C::Point: Coordinate + Coordinate2D`. It finds perpendicular candidates through a degree-five Bézier root problem, compares interior candidates with both endpoints, and returns the closest parameter.

## C# mapping

These source functions are exposed through `FloCurves.V0_8_0.Bezier.BezierAlgorithms`: `PolynomialToBezier`, `FindXInterceptNewtonRaphson`, `FindBezierRoots`, and `NearestPointOnCurveBezierRootFinder`. The generic nearest-point overload accepts `IBezierCurve<TCurve,TPoint>` as well as the built-in curve overloads; the same public surface also has the established convenience nearest-point wrappers described in `API_DIFFERENCES.md`.

C# replaces Rust's const-sized arrays and `SmallVec` with `IReadOnlyList<T>` parameters/results, since array length is a runtime property in this API. Point constraints map to `struct, IVectorCoordinate2D<TPoint>`. The named functions and the root search's crossing-only and endpoint behavior are represented; this inventory does not count the separate public `DeCasteljauN`, `DerivativeN`, or `SubdivideN` operations as root-module exports.

## Behavioral QA and audit result

The exact control-y profile `[1,-1,1,-1]` represents `(1-2t)^3`; the pinned Rust loop exceeded two minutes before interruption and statically reaches a minimum-subnormal section that subdivides to the same crossing state indefinitely. The C# public arbitrary-degree root finder now applies its endpoint safety return only after subdivision produces a child whose x/y control coordinates exactly repeat the parent polygon. `ArbitraryDegreeBezierV080Tests.RootFinderTerminatesAtAnExactTripleCrossingAfterSubdivisionStopsMakingProgress` checks both crossing orientations; `NearestPointRootFinderApiTests.RootFinderHandlesAnInteriorTripleStationaryPoint` separately covers the nearest-point routine. The public-root safeguard is a termination accommodation for an upstream non-returning input, not a Rust-output parity claim.

Run these source-backed tests after changing the root solver or the 0.8.0 nearest-point implementation. The current API mapping contains every named public item re-exported from `bezier::roots`; no missing root API was found in this bounded audit.

Recheck these signatures against the published archive if the versioned Bézier API changes.

### Near-multiple crossing behavior

`BezierRootNearMultiplicityV080Tests.NearAndExactMultiplicityCasesMatchPinnedRustRootFinder` compares the public root function on `(t - 0.5)^2 - ε` for `ε = 1e-4`, `1e-8`, and `1e-12`, plus the no-root profile `(t - 0.5)^2 + 1e-8`. The first two inputs return two ordered candidates near their two crossings. At `ε = 1e-12`, Rust returns `0.499999014697095845` and `0.500000000001999956`: the first is close to the lower analytic root, while the second remains near the center instead of resolving the upper root near `0.500001`. The positive near-tangent input returns no roots. These values record the subdivision solver's observed finite-precision behavior; they do not define analytic multiplicity semantics. Each Rust process was bounded to 2.5 seconds. No C# mismatch was found.

The same source-backed fixture records three exact polynomial multiplicity profiles from the published archive: `(t - 0.5)^2` returns no crossing roots, `(t - 0.5)^3` returns `t = 4.99999999999999833e-1`, and `(t - 0.5)^5` returns `t = 4.99681004384915251e-1`. Both Windows and Linux Rust 1.100.1 produce the same values, and C# matches the ordered results within `1e-6`. The fifth-order candidate is about `3.19e-4` from the analytic root, documenting a source behavior rather than an idealized solver result. The symmetric-arch exact critical nearest-point query is also covered by the matching [nearest-point audit](API_AUDIT_V080_NEAREST_POINT.md). These cases do not establish behavior for arbitrary multiplicities or degrees.
### Expanded randomized control-polygon corpus

The deterministic oracle now covers 2,048 control polygons with 2–17 control points (degrees 1–16). The original 512 rows are preserved exactly; 1,536 additional curves broaden the degree distribution and use y scales `1e-8`, `1e-6`, `1`, `1e6`, and `1e8`. Windows/MSVC and network-disabled Linux Rust 1.100.1 outputs match byte-for-byte across all rows, including returned root counts and ordering. C# compares the complete ordered roots within `1e-6`; the test passes on both hosts. This is expanded coverage, not proof over arbitrary degree or nonfinite/unsafe inputs. Fixture SHA-256: `4A3E1851B8CD5239DD44E6DD94C10F5BAA22718B2999DD764316327C526C3794`; LF-normalized generator SHA-256: `BB28831CBAD913035A218E13F42A777E9E7EF1DBF4542AC2D1E332D7755475CA`.
### Arbitrary x-coordinate results

The public function returns the x-coordinate at each y=0 crossing, rather than the local parameter used internally. The standard polynomial conversion sets x controls evenly over `[0,1]`, which makes that output equal to the polynomial parameter. A six-case Rust oracle varies x controls independently: an affine line returns `1`; a nonuniform cubic returns `0.13625`; a descending-x cubic returns `0.5375`; an offset cubic returns `1000010.92534853448`; an alternating six-control case returns `NaN`; and an irregular eight-control case returns `0.193814094337595527`. Windows/MSVC and offline Linux Rust 1.100.1 outputs match byte-for-byte. The first C# comparison exposed that the exact-zero endpoint safety return fired before subdivision had stalled, yielding `[0,203125]` for the alternating case. It now returns only after a child polygon exactly repeats the parent's x/y controls; all six cases and the existing exact-triple termination regression pass. Fixture SHA-256: `46614F3DF81E2DD8AE60C5203DE8E6F7DCD468C62141CA6E8175F43CE4D065C7`; LF-normalized generator SHA-256: `C12C5A94804A8682573F21A524D124ABFCD3A20E169FF591554ED80C2057A914`.
