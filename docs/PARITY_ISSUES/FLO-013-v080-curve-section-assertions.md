# FLO-013: 0.8.0 CurveSection assertion coverage

**Triage:** bounded test-coverage gap; no runtime mismatch is established.
**Phase:** Phase 1 finding, ready for Phase 2 test work.

## Baseline

`flo_curves` 0.8.0 published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; paired source commit `59e235e20cf1d2de919d257a9eead53f49671128`; `roots` 0.0.8.

## Gap

Two active assertions in `tests/bezier/section.rs` lack direct C# counterparts:

1. `recover_original_t_values` constructs `original_curve.section(0.2, 0.6)` and asserts `original_curve_t_values() == (0.2, 0.6)`. `CurveSectionV080Tests.SectionParametersAndPointsMapToTheOriginalCurve` currently checks `(0.25, 0.75)`. `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` uses `(0.2, 0.6)` to test `SectionTForOriginalT`, but does not assert that `OriginalCurveTValues()` returns this exact tuple.
2. `section_of_section` creates a section `(0.25, 0.75)`, then subsection `(0.25, 0.75)`, and samples the subsection against the original curve at the composed interval. The existing `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` checks the composed tuple `(0.375, 0.625)` and converted-section geometry, but does not check the nested subsection's sampled points against the original curve.

The related API surface is already present in `CurveSection<TCurve,TPoint>`. This issue identifies missing behavioral assertions, not a confirmed implementation defect.

The exact source-to-target map for all six active tests in `tests/bezier/section.rs` is recorded in the [0.8.0 core API and source-test audit](../API_AUDIT_V080_CURVE_CORE.md), including the two FLO-013 gaps.

## Phase 2 acceptance

- Add direct regressions for both exact source assertion intents, using the pinned 0.8.0 curve and interval inputs.
- Compare the `(0.2,0.6)` interval tuple exactly to the Rust result.
- Sample the nested subsection over the source's parameter grid and compare its evaluated points with the original curve over `(0.375,0.625)` at the Rust tolerance.
- Run the focused CurveSection tests and the full versioned test suite after any implementation change.

## Dependencies

This is independent of geometry implementation changes unless the new regression reveals a behavior mismatch. The broader active-test inventory remains tracked by [FLO-012](FLO-012-crate-wide-api-test-reconciliation.md).
