# FLO-013: versioned CurveSection assertion coverage

**Status:** Resolved Phase 2 assertion-coverage follow-up; no runtime mismatch was found.
**Phase:** Phase 2 completed on 2026-12-11.

## Baseline

`flo_curves` 0.3.1 exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; `roots` 0.0.6.
`flo_curves` 0.8.0 published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; paired source commit `59e235e20cf1d2de919d257a9eead53f49671128`; `roots` 0.0.8.

## Original gaps at discovery

The three assertion gaps below were identified during Phase 1 and are retained as history. The Phase 2 results section records their closure.

Three active assertions across the two pinned `tests/bezier/section.rs` modules lack direct C# counterparts:

1. **0.3.1 — `recover_original_t_values`:** constructs a section over `(0.2, 0.6)` and asserts `OriginalCurveTValues() == (0.2, 0.6)`. `CurveSectionV031Tests.SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` uses that interval for mapping and sampled-conversion assertions, but does not assert the exact returned interval tuple. The focused audit records the missing comparison.
2. **0.8.0 — `recover_original_t_values`:** constructs `original_curve.section(0.2, 0.6)` and asserts `original_curve_t_values() == (0.2, 0.6)`. `CurveSectionV080Tests.SectionParametersAndPointsMapToTheOriginalCurve` checks `(0.25, 0.75)`. `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` uses `(0.2, 0.6)` to test `SectionTForOriginalT`, but does not assert that `OriginalCurveTValues()` returns this exact tuple.
3. **0.8.0 — `section_of_section`:** creates a section `(0.25, 0.75)`, then subsection `(0.25, 0.75)`, and samples the subsection against the original curve at the composed interval. The existing `SubsectionsAndConvertedCurvesRetainTheOriginalParameterRange` checks the composed tuple `(0.375, 0.625)` and converted-section geometry, but does not check the nested subsection's sampled points against the original curve.

The related API surface is already present in `CurveSection<TCurve,TPoint>`. This issue identifies missing behavioral assertions, not a confirmed implementation defect.

The exact source-to-target maps for the six active tests in each `tests/bezier/section.rs` module are recorded in the [0.3.1 CurveSection audit](../API_AUDIT_V031_CURVE_SECTION.md) and [0.8.0 core API and source-test audit](../API_AUDIT_V080_CURVE_CORE.md), including these three gaps.

## Phase 2 result (2026-12-11)

- [x] Both versioned tests now assert that a section over (0.2, 0.6) returns exactly (0.2, 0.6) from OriginalCurveTValues().
- [x] The 0.8.0 test now samples the nested subsection at t = 0.0 through 1.0 in steps of 0.1 and compares each point with the original curve over (0.375, 0.625) using the source tolerance 0.0001.
- [x] The focused test filter for CurveSectionV031Tests and CurveSectionV080Tests passed: 8 passed, 0 failed.
- [x] The full FloCurves.Tests project passed: 1,745 passed, 0 failed.

No production-code change was needed; the source-derived assertions confirm the current behavior. This closes FLO-013 while retaining its note in the issue history.

## Dependencies

This is independent of geometry implementation changes unless the new regression reveals a behavior mismatch. The broader active-test inventory remains tracked by [FLO-012](FLO-012-crate-wide-api-test-reconciliation.md).
