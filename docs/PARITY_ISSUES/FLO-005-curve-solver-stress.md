# FLO-005: broader curve parameter-solver stress cases

**Status:** Solver-specific Phase 2 coverage is resolved against the Windows/MSVC and Linux Rust oracles; the current Windows .NET suite passes. Native macOS validation remains tracked under FLO-008.
**Phase:** Phase 2 completed on 2026-12-11.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both versions have source-backed solve fixtures, declared-root dependency checks, monotone and randomized queries, endpoint/plateau cases, and host-specific comparisons where Windows and Linux Rust differ.

## Resolution

The two direct source assertions for t=1 are now versioned C# regressions. The 0.3.1 generic solver and 0.8.0 axis solver each exercise the two exact line inputs from their pinned Rust tests and assert a non-null result strictly within 0.01 of t=1.

The requested broader solver coverage is present in the current corpus: 1,280 monotone-curve queries; 2,048 host-specific random non-monotone, near-threshold, and endpoint queries per baseline; 234 scale/offset queries per baseline; 128 adversarial endpoint/plateau queries per baseline; eight self-intersection queries; and directed distance-threshold and root-dependency cases. The Windows run of all PointSolver test classes passed: 39 passed, 0 failed. Existing Linux host fixtures are retained for cases where Rust outputs differ by host.

No solver-specific untriaged input class remains from this issue. Native macOS solver output is an environment check shared with other subsystems and remains assigned to FLO-008; it is outside this completed solver-specific coverage item.

**Dependencies:** both solver APIs call into different declared `roots` versions and have distinct filtering rules. A change in shared arithmetic or root handling must rerun both versioned solver suites and nearest-point tests for 0.8.0.

See [0.3.1 curve solving](../API_AUDIT_V031_CURVE_SOLVING.md), [0.8.0 curve core](../API_AUDIT_V080_CURVE_CORE.md), and [API differences](../API_DIFFERENCES.md#remaining-parity-gaps-and-follow-ups).

## Phase 2 verification (2026-12-11)

The two exact source endpoint fixtures are direct versioned regressions. The 0.3.1 tests construct the lines from (1,5) to (3,3) and (5,1) to (3,3), then call SolveCurveForT; the 0.8.0 tests use the same inputs and call SolveCurveForTAlongAxis with accuracy 0.01. Each asserts a non-null result strictly within 0.01 of t=1. The focused PointSolverV031Tests and PointSolverV080Tests filter passed: 29 passed, 0 failed. The expanded filter including random, adversarial, scale, threshold, and self-intersection oracle classes passed: 39 passed, 0 failed. This closes FLO-005. Native macOS output remains a shared platform follow-up under FLO-008.
