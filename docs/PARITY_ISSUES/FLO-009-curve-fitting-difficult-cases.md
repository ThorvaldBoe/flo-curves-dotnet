# FLO-009: additional difficult curve-fitting differentials

**Triage:** bounded numerical coverage gap; no mismatch is confirmed in the existing output corpora.  
**Phase:** Phase 1 candidate discovery.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both versions have source-backed fit tests and differential cases for ordinary, repeated-sample, scaled/translated, hairpin/cusp, long-sample, tangent, and factory-selected outputs. Windows/Linux source oracles exist for the documented matrices.

## Gap

The aggregate audit calls for broader difficult-curve differentials and additional numerical/stress comparisons. These are extra sampled cases; no specific output mismatch is currently reported.

## Phase 2 acceptance

Select a finite, non-duplicate profile after comparing it against the existing 48 randomized cases, 60 adversarial scale/translation cases, 201-sample block-boundary case, and the per-version source-test map. Run each exact Rust baseline with a time limit, compare the complete ordered fitted segments and controls/endpoints, and keep host-specific outputs where Rust differs. If a selected case exposes a mismatch, preserve it as a focused regression and identify which versioned fitter differs.

**Dependencies:** each baseline has different fit implementation details and thresholds; do not use one version's output as the other's oracle. The fitter feeds offsets and path fill, so any production change needs their relevant regressions.

See [0.3.1 fitting](../API_AUDIT_V031_CURVE_FITTING.md), [0.8.0 fitting](../API_AUDIT_V080_CURVE_FITTING.md), and [API differences](../API_DIFFERENCES.md).