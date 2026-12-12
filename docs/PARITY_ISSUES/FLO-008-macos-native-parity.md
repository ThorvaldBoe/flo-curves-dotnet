# FLO-008: native macOS oracle comparison

**Triage:** environment-dependent validation gap; no macOS mismatch is known because macOS results have not been collected.  
**Phase:** Phase 1 candidate discovery; Phase 2 requires a macOS runner.

## Scope and current evidence

The current target has Windows/MSVC and Linux Rust 1.100.1 oracles for many numeric and geometry matrices. Existing audits explicitly state that macOS output remains unvalidated for curve offsets, curve solving/fitting, GraphPath affine/random matrices, and other floating-point behavior. Some target tests currently select Linux fixtures on non-Windows platforms; that does not establish macOS parity.

The Rust baselines are 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (`roots` 0.0.6) and 0.8.0 crate source commit `59e235e20cf1d2de919d257a9eead53f49671128` (`roots` 0.0.8).

## Phase 2 acceptance

On a native macOS runner, build the exact Rust baselines and run representative numeric fixtures for both versions. Compare row structure, topology, labels, ordering, and floating-point values against Windows and Linux. Where macOS differs, keep host-specific fixtures and verify C# output on macOS rather than forcing one host's numbers. Record the runner/OS/compiler versions and exact source provenance.

**Dependencies:** needs a macOS environment; no source fix is implied. Start with bounded root/solver, curve offset/fitting, GraphPath, and path-fill cases that already have portable generators, then expand by risk.

See the macOS caveats in [API differences](../API_DIFFERENCES.md) and the linked focused audits for the exact portable fixtures.