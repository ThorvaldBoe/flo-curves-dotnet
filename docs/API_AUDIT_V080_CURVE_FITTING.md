# flo_curves 0.8.0 Curve Fitting API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the archive uses `roots` 0.0.8. `src/bezier/mod.rs` declares `fit` private and re-exports it with `pub use fit::*`, so its public functions are exported through `bezier`.

`src/bezier/fit.rs` exports exactly three functions and no public result structs, enums, options, or traits:

| Rust function | Signature and bounds |
| --- | --- |
| `fit_curve<Curve>` | `(&[Curve::Point], f64) -> Option<Vec<Curve>>`, where `Curve: BezierCurveFactory + BezierCurve`. |
| `fit_curve_loop<Curve>` | Same signature and bounds as `fit_curve`; treats the samples as a loop when estimating endpoint tangents. |
| `fit_curve_cubic<Curve>` | `(&[Curve::Point], &Curve::Point, &Curve::Point, f64) -> Vec<Curve>`, where `Curve: BezierCurveFactory + BezierCurve`. The two point references are start and end tangent vectors. |

The coordinate requirement comes through the `BezierCurve` / `BezierCurveFactory` associated point traits. The caller chooses the output curve type through `Curve`; `BezierCurveFactory` constructs the fitted results. There are no default error values. These functions take a maximum fitting error in coordinate units.

## Numerical and degenerate behavior

`fit_curve` and `fit_curve_loop` return `None` for fewer than two samples. For at least two points they return `Some(Vec<Curve>)`; automatic fitting divides long inputs into blocks with a nominal maximum of 200 points and adjusts the block size to avoid a final block with fewer than 50 points. The loop variant wraps its tangent samples across the sequence boundary. Both estimate endpoint tangents from the samples and invoke `fit_curve_cubic` per block.

For two points, `fit_curve_cubic` returns a straight cubic with controls at 0.33 and 0.66 of the segment and does not use the tangent arguments. Its source indexes both endpoints in this branch, so fewer than two points are invalid and panic in Rust. For larger inputs it chord-length parameterizes the samples, solves for cubic controls, reparameterizes once, regenerates the fit, then may try up to three more refinement passes when the error is above the requested maximum but below four times that maximum. If the fit still exceeds the threshold, it splits at the largest-error sample and recursively fits the two sides with a shared tangent.

The fitter's numerical corner cases include a near-singular least-squares determinant fallback, a denominator-zero guard in Newton-Raphson parameter updates, and recursive splitting based on the maximum sample error. Repeated samples, scale changes, translations, and non-finite results are covered by the checked Rust oracle corpora described below; their coordinates and curve order are compared, not just the requested error bound.

## C# mapping

`FloCurves.V0_8_0.Bezier.CurveFitting` exposes matching methods:

- `FitCurve<TPoint>(IReadOnlyList<TPoint>, double)` and `FitCurveLoop<TPoint>(...)` return nullable `IReadOnlyList<Curve<TPoint>>`.
- `FitCurveCubic<TPoint>(IReadOnlyList<TPoint>, TPoint startTangent, TPoint endTangent, double)` returns `IReadOnlyList<Curve<TPoint>>`.
- `FitCurve<TCurve,TPoint>`, `FitCurveLoop<TCurve,TPoint>`, and `FitCurveCubic<TCurve,TPoint>` select output through `IBezierCurveFactory<TCurve,TPoint>`.

Each C# overload constrains `TPoint : struct, ICoordinate<TPoint>`. This expresses the source coordinate requirements while making the point a value type; the factory constraint supplies the output curve construction operation. `IReadOnlyList<TPoint>` and nullable result lists adapt Rust slices and `Option<Vec<Curve>>`. The built-in `Curve<TPoint>` overloads and caller-selected factory overloads map the same three Rust functions. The .NET surface also has a `FitFromPoints` static interface convenience; it delegates to `FitCurve` and is not a separate export from `fit.rs`.

For automatic fitting, fewer than two points maps to `null`, matching `None`. For `FitCurveCubic`, the C# fitter throws `ArgumentException` for fewer than two points where Rust indexes the endpoint slice and panics; both reject the invalid input rather than returning a fit. For two-point inputs, both use the 0.33/0.66 straight-cubic controls. The 0.8.0 C# fitter performs the same initial reparameterization/regeneration and at most three additional refinement passes as the pinned source.

## Existing coverage and result

`CurveFittingV0_8_0Tests` covers basic, degenerate-control, straight-line, and 101-sample fits; insufficient input; two-point line output; explicit cubic fitting; automatic tangent selection; wrapped loop tangents; and exact Rust-backed `FitCurveLoop` results for empty, one-point, and two-point inputs. `CurveFittingRustOracleTests.V080CurveFittingMatchesPinnedWindowsRustOutputs` compares ordered controls/endpoints for four pinned input cases, including a 201-sample block-boundary input. `CurveFittingRandomRustOracleTests` checks 48 deterministic difficult cases, 60 adversarial scale/translation cases, and three closed-loop profiles plus a 35-position seam-rotation matrix against pinned 0.8.0 output: a 257-sample cosine-clustered loop returning nine cubics, its clockwise traversal returning nine, and a 258-sample loop with a repeated start sample returning twelve. The remaining corpora include repeated samples and non-finite results. The fixture provenance and hashes are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; these fixtures were generated from the pinned source without modifying the upstream checkout.

The `.crate` archive contains the implementation and manifest but omits the upstream `tests/` tree. The active source-test mappings below therefore use the test files at the archive's embedded source revision, `59e235e20cf1d2de919d257a9eead53f49671128`. That revision is the release baseline; no separate `0.8.0` Git tag is present in the upstream checkout. Its manifest pins `roots` 0.0.8. A later upstream checkout contains `tests/bezier/fit_tests.rs`, but that file is absent at the pinned source commit and is not counted as a 0.8.0 release test.

| Rust source test | Fitting-related assertions | C# coverage |
| --- | --- | --- |
| `tests/bezier/rasterize/path_distance_field_tests.rs::trace_circle_without_distance_field` | Directly calls `fit_curve`; requires fewer than 20 curves and samples each output curve at 100 parameter values, checking radial error below 1.0. | `PathContourV080Tests.DirectCircleFitWithoutDistanceFieldMatchesPinnedRustTolerance` follows the same circle-sampling and direct-fit flow and checks the same curve-count and radial-error limits. |
| `tests/bezier/rasterize/path_contour_tests.rs::trace_circle` | Fits a sampled circle through contour tracing; requires one path, fewer than 40 curves, and sampled radial error below 2.0. | `PathContourV080Tests.PathContourCircleTracingFitsOneFinitePathNearItsSourceCircle` checks the same output count and radial tolerance. |
| `tests/bezier/rasterize/path_distance_field_tests.rs::trace_circle` | Fits the distance-field circle to one path; checks fewer than 32 curves, radial error below 0.2, and distance to the original circle path below 0.1. | `PathDistanceFieldV080Tests.TracingPinnedPathDistanceFieldMatchesItsSourceCircle` ports the same radius-300 circle and checks all three limits at the same 100 parameter samples per curve. |
| `tests/bezier/rasterize/path_contour_tests.rs::trace_chisel_paths_using_intercepts` | Fits intercept-traced chisel points; requires one path and fewer than 32 curves, with non-corner error below 0.4 and corner error below 1.0. | `PathContourChiselParityV080Tests.ChiselInterceptFittedPathMeetsPinnedCurveAndCornerErrorLimits` ports the same chisel and checks those count/error limits. |
| `tests/bezier/rasterize/path_distance_field_tests.rs::trace_chisel_paths` | Fits distance-field chisel points; requires one path and fewer than 24 curves, with sampled error below 0.4. | `PathContourChiselParityV080Tests.ChiselPathDistanceFieldTraceMeetsPinnedCurveErrorAndCountLimits` checks one finite path, a stricter count below 20 segments, and error below 0.4. |

Among these source tests, only `trace_circle_without_distance_field` calls `fit_curve` directly; none call `fit_curve_loop` or `fit_curve_cubic` directly. The chisel and traced-circle tests exercise fitting through the public rasterization/path-tracing APIs. The dedicated C# fitting and exact-output oracle tests cover direct loop and cubic calls beyond the upstream integration assertions.

No missing public function or confirmed fitting behavior gap was found. The C# nullable lists, caller-selected factory overloads, and `FitFromPoints` convenience adapt the Rust `Option<Vec<Curve>>` and generic factory surface. The cubic fitter's invalid short-input failure is represented as a .NET argument exception rather than a Rust panic.

An additional source-derived differential covers 257 samples clustered symmetrically at both endpoints with a high-frequency parametric trace. The published 0.8.0 archive produces 90 ordered cubics; `CurveFittingRandomRustOracleTests.V080SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput` compares the complete output against the archive-specific fixture. This supplements the one-sided quadratic-cluster profile and is not an upstream test or a general interpolation-error guarantee.

The same 257-point semicubical cusp input `x=100q², y=100q³`, `q=sign(s)|s|²`, has an adjacent-sample step ratio of about 14.9 million to one near the cusp. The exact published archive returns thirteen ordered cubics at `max_error=0.15`; the C# differential compares every endpoint and control against this baseline-specific output. It remains bounded input coverage, not a geometric-error guarantee near zero tangent. Native Linux/macOS Rust output is unverified.

The direct `fit_curve_cubic` API now has exact 0.3.1 and 0.8.0 Rust-output fixtures for eleven explicit-tangent cases. Eight additions exercise zero, scaled, reversed, chord-aligned, and perpendicular tangent vectors on a recursive seven-sample profile; the 0.8.0 baseline returns 58 ordered curves across the cases. Windows and network-disabled Linux Rust 1.100.1 outputs match byte-for-byte, and C# compares all ordered segments and coordinates on both hosts. Full .NET 8 Release suites pass 1,962/1,962 on Windows and Linux with no skips; these remain bounded input families.
The explicit-tangent `fit_curve_cubic` oracle now covers seventeen exact inputs, including zero, scaled, reversed, chord-aligned, and perpendicular endpoint tangent vectors plus six tolerance-edge cases (zero, small and ordinary positive, positive infinity, NaN, and smallest positive). The published archive returns 89 ordered curves total. Rust 1.100.1 Windows/MSVC and Linux outputs match byte-for-byte. See [VTracer-dependent parity](VTRACER_FLO_CURVES_PARITY.md) for the completed priority gate.
