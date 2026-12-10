# FLO-005: broader curve parameter-solver stress cases

**Triage:** bounded numerical coverage gap; no mismatch is confirmed by the current host-specific corpora.  
**Phase:** Phase 1 candidate discovery.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both versions have source-backed solve fixtures, declared-root dependency checks, monotone and randomized queries, endpoint/plateau cases, and host-specific comparisons where Windows and Linux Rust differ.

## Gap

The crate-wide audit still calls out additional numerical and stress comparisons across both versions, wider randomized point-to-parameter distributions, and macOS solver output. This is a scope gap, not a known solver mismatch.

## Phase 2 acceptance

Map source solver test families to the existing corpus, identify the uncovered input classes, then add a deterministic and bounded corpus for those classes. Preserve each version's endpoint and root-filter policy. Compare ordered parameters and evaluated points to the matching Rust baseline; maintain per-host fixtures if source outputs differ. A selected case that does not terminate in Rust must be recorded as such and excluded from output parity claims.

**Dependencies:** both solver APIs call into different declared `roots` versions and have distinct filtering rules. A change in shared arithmetic or root handling must rerun both versioned solver suites and nearest-point tests for 0.8.0.

See [0.3.1 curve solving](../API_AUDIT_V031_CURVE_SOLVING.md), [0.8.0 curve core](../API_AUDIT_V080_CURVE_CORE.md), and [API differences](../API_DIFFERENCES.md#remaining-audit-work).