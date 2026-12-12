# flo_curves 0.3.1 Curve Fitting API Audit

## Baseline and exports

This audit uses the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. `src/bezier/mod.rs` declares private `fit` and re-exports its public items. The tag exports exactly `fit_curve` and `fit_curve_cubic`; the exact tag's test tree contains no fitting integration tests and no test reference to either function.

## Rust public surface and behavior

- `fit_curve<Curve: BezierCurveFactory + BezierCurve>(&[Curve::Point], max_error) -> Option<Vec<Curve>>` estimates endpoint tangents and automatically fits sampled points. Fewer than two points returns `None`.
- `fit_curve_cubic<Curve: BezierCurveFactory + BezierCurve>(&[Curve::Point], &start_tangent, &end_tangent, max_error) -> Vec<Curve>` fits one or more cubic segments with caller-supplied endpoint tangent vectors.

The 0.3.1 implementation uses a 100-point maximum block size, four refinement iterations, and an attempt threshold of four times the requested error. The automatic function advances by 100 points per block and skips a final one-point block, as the source specifies. The cubic function's two-point branch emits a straight cubic with controls at 0.33 and 0.66 of the chord and ignores the tangents; fewer than two points reaches source indexing and panics. Longer inputs are chord-length parameterized, refined, then recursively split at the greatest-error sample when needed.

The 0.3.1 tag has no `fit_curve_loop` or `fit_curve_cubic_with_predicted_t`; those later APIs must not be added to its versioned surface. The 0.8.0 published crate has a loop fitter and a different point-block policy, so its behavior is not a replacement oracle for this baseline.

## C# mapping

`FloCurves.V0_3_1.Bezier.CurveFitting` maps `fit_curve` to nullable `IReadOnlyList<TCurve>` and `fit_curve_cubic` to `IReadOnlyList<TCurve>`. Each operation has a built-in `Curve<TPoint>` overload and a caller-selected factory overload. The generic forms model the Rust curve/factory type parameter; `TPoint : struct, ICoordinate<TPoint>` expresses the coordinate requirement. For direct cubic fitting with fewer than two points, C# throws `ArgumentException` rather than exposing Rust's panic; ordinary valid-input behavior is compared numerically.

## Behavioral QA

Because the pinned Rust tag has no fitting integration tests, the C# suite uses small Rust oracle generators compiled against the exact tag, then supplements them with broad fixed Rust-output corpora. `CurveFittingRustOracleTests.V031CurveFittingMatchesPinnedWindowsRustOutputs` compares the complete ordered output for four inputs, including a 201-sample case that exercises the 100-point block boundary. `CurveFittingRandomRustOracleTests.V031RandomizedDifficultCurvesMatchPinnedRustOutputs` compares 48 generated cases. `CurveFittingRandomRustOracleTests.V031AdversarialScaleAndTranslationCurvesMatchPinnedRustOutputs` compares 60 cases / 1,770 samples spanning hairpins, cusps, near-linear and repeated samples, scales from `1e-8` to `1e8`, and translated coordinates. `CurveFittingCubicV031OracleTests.FitCurveCubicMatchesPinnedRustOutputs` compares every ordered segment coordinate for a two-point line, an ordinary fit, and a recursive multi-segment fit using explicit tangents. `CurveFittingV0_3_1Tests.BuiltInAndFactoryFittingOverloadsConstructEquivalentCurves` verifies both public generic factory overloads construct the selected `FactoryCurve` and match built-in geometry; `DirectCubicFitRejectsZeroAndOneInputPoints` pins the C# `ArgumentException` adaptation to the source's invalid endpoint indexing in both built-in and factory overloads.

These exact-output tests use the Rust implementation as behavioral QA: segment count, order, endpoints and both controls are compared, rather than only checking whether input samples fall within an approximate error bound.

## Audit result

No missing 0.3.1 fitting symbol was found. Direct `fit_curve_cubic` outputs now have a pinned exact-tag differential; no production code change was required. Recheck these signatures and block semantics against the tag when changing this versioned surface.

An additional source-derived differential covers 257 samples clustered symmetrically at both endpoints with a high-frequency parametric trace. The exact tag produces 108 ordered cubics; `CurveFittingRandomRustOracleTests.V031SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput` compares the complete output against the tag-specific fixture. This is supplementary numerical coverage, not an upstream test or a general interpolation-error guarantee.

A 257-sample semicubical cusp profile `x=100q², y=100q³`, `q=sign(s)|s|²`, stresses uneven sample spacing near a zero tangent. At `max_error=0.15`, the exact tag returns seven ordered cubics; the C# oracle test compares every endpoint and control against the tag output. This supplement does not assert a global fitting-error bound. Native Linux/macOS Rust output is unverified.

The direct `fit_curve_cubic` API also has exact-tag Rust fixtures for seventeen explicit-tangent cases: the original line/smooth/recursive profiles, eight tangent variations, and six tolerance cases (zero, small and ordinary positive, positive infinity, NaN, and smallest positive). The 0.3.1 fixture contains 83 ordered curves. Rust 1.100.1 Windows/MSVC and Linux outputs match byte-for-byte; see [VTracer-dependent parity](VTRACER_FLO_CURVES_PARITY.md) for the completed priority gate.
