# FLO-005: broader curve parameter-solver stress cases

**Triage:** bounded numerical coverage gap; no mismatch is confirmed by the current host-specific corpora.  
**Phase:** Phase 2 in progress; direct endpoint assertion coverage is now added.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both versions have source-backed solve fixtures, declared-root dependency checks, monotone and randomized queries, endpoint/plateau cases, and host-specific comparisons where Windows and Linux Rust differ.

## Gap

The crate-wide audit still calls out additional numerical and stress comparisons across both versions, wider randomized point-to-parameter distributions, and macOS solver output. This is a scope gap, not a known solver mismatch.

The direct solver endpoint assertions are missing for both baselines. In 0.3.1, `tests/bezier/curve_intersection_clip.rs::solve_for_end_1` and `::solve_for_end_2` call `solve_curve_for_t` on two line curves and require a result within `0.01` of `t=1`; `PointSolverV031Tests.GenericSolverMatchesThePinnedFixedToleranceApi` currently checks an interior value and an off-curve null, while the `(3,3)` endpoint regression calls the distinct `TForPoint` API. In 0.8.0, `tests/bezier/curve_intersection_clip_tests.rs::solve_for_end_1` and `::solve_for_end_2` call `solve_curve_for_t_along_axis` with the same endpoint expectation; `PointSolverV080Tests.StaticAxisSolverMatchesTheCurveAccuracyApi` likewise checks only an interior value and an off-curve null. These are bounded test-coverage gaps, not confirmed runtime mismatches. Phase 2 should add the direct endpoint regression for each versioned solver and compare each with its matching Rust oracle.

## Phase 2 acceptance

Map source solver test families to the existing corpus, identify the uncovered input classes, then add a deterministic and bounded corpus for those classes. Preserve each version's endpoint and root-filter policy. Compare ordered parameters and evaluated points to the matching Rust baseline; maintain per-host fixtures if source outputs differ. A selected case that does not terminate in Rust must be recorded as such and excluded from output parity claims.

**Dependencies:** both solver APIs call into different declared `roots` versions and have distinct filtering rules. A change in shared arithmetic or root handling must rerun both versioned solver suites and nearest-point tests for 0.8.0.

See [0.3.1 curve solving](../API_AUDIT_V031_CURVE_SOLVING.md), [0.8.0 curve core](../API_AUDIT_V080_CURVE_CORE.md), and [API differences](../API_DIFFERENCES.md#remaining-parity-gaps-and-follow-ups).

## Phase 2 progress (2026-12-11)

The two exact source endpoint fixtures are now direct versioned regressions. The 0.3.1 tests construct the lines from (1,5) to (3,3) and (5,1) to (3,3), then call SolveCurveForT; the 0.8.0 tests use the same inputs and call SolveCurveForTAlongAxis with accuracy 0.01. Each asserts a non-null result strictly within 0.01 of t=1. The focused PointSolverV031Tests and PointSolverV080Tests filter passed: 29 passed, 0 failed. The remaining randomized distributions, broader numerical families, and macOS outputs remain open; this issue is not closed.
