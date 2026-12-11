# FLO-009: additional difficult curve-fitting differentials

**Triage:** bounded numerical coverage gap; no mismatch is confirmed in the existing output corpora.  
**Phase:** Phase 2 in progress.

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

Added `CurveFittingRandomRustOracleTests.V031DenseTwoFrequencyProfileMatchesPinnedRustOutput` and `V080DenseTwoFrequencyProfileMatchesPinnedRustOutput` for 257 ordered samples from a deterministic two-frequency curve with `max_error=0.5`. Separate 120-second-bounded Windows/MSVC Rust 1.100.1 oracles produced 38 curves for 0.3.1 and 39 for 0.8.0; each C# fitter matches its own version's complete ordered start/control/end outputs. The generated input and both output fixtures reproduce byte-for-byte. The full .NET Release suite passes 1,783/1,783. No runtime mismatch was found. Linux Rust outputs remain unverified because WSL access is denied and Docker's Linux engine is unavailable.

Added `CurveFittingRandomRustOracleTests.V031QuadraticallyClusteredProfileMatchesPinnedRustOutput` and `V080QuadraticallyClusteredProfileMatchesPinnedRustOutput`. The input contains 257 samples with `u=(index/256)^2`, `x=100u+1.5sin(12πu)`, `y=25sin(2πu)+6sin(38πu)`, and `max_error=0.35`, giving dense sample spacing at the beginning and progressively wider spacing later. Separate exact-baseline Windows/MSVC Rust 1.100.1 runs (each bounded to 120 seconds) produce 81 curves for tag 0.3.1 and 77 for published 0.8.0; each C# fitter matches the complete ordered starts, controls, and endpoints from its own baseline. Input and both output fixtures regenerate byte-for-byte. Focused tests pass 2/2; the full .NET 8 Release suite passes 1,790/1,790. Linux Rust outputs remain unverified because WSL access is denied and Docker's Linux engine is unavailable; this is a bounded extra profile, not a general parity claim.

Added `CurveFittingRandomRustOracleTests.V031SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput` and `V080SymmetricallyEndpointClusteredProfileMatchesPinnedRustOutput`. The 257-sample profile uses cosine-spaced parameter values `u=(1-cos(πt))/2`, clustering samples at both endpoints and leaving the middle more sparsely sampled; the signal combines two parametric frequencies and uses `max_error=0.35`. Separate Windows/MSVC Rust 1.100.1 runs against the exact 0.3.1 tag and published 0.8.0 archive produce 108 and 90 fitted cubics respectively. Both C# versions match every ordered endpoint and control against their own baseline. The input and both outputs regenerate identically; native Linux Rust results remain unverified.

Added `CurveFittingRandomRustOracleTests.V031InteriorClusteredProfileMatchesPinnedRustOutput` and `V080InteriorClusteredProfileMatchesPinnedRustOutput`. The 257-sample profile uses `u=0.5+0.5v|v|`, `v=2t-1`, which concentrates ordered samples near the interior midpoint; its two-frequency signal uses `max_error=0.3`. Exact Windows/MSVC Rust 1.100.1 outputs contain 95 curves for 0.3.1 and 73 for 0.8.0. Both C# versions match all ordered starts, controls, and endpoints against their own baseline. The input and both Rust outputs regenerate byte-for-byte. Native Linux output remains unverified; this bounded profile does not establish general fitting parity.

Added `CurveFittingRandomRustOracleTests.V031LocalizedInflectionDensityProfileMatchesPinnedRustOutput` and its 0.8.0 counterpart. The deterministic profile has 257 samples of the smooth S-curve `x=100u`, `y=40tanh(18(u-0.5))`, with `max_error=0.15`; a smooth local parameter warp concentrates samples near the single inflection, with a measured 6.16:1 largest-to-smallest adjacent x-step ratio. This differs from the existing global two-frequency and whole-interval clustering profiles by testing a localized sampling-density transition at the curvature feature. The exact 0.3.1 tag (`fccd933942532562557be2a61a706ebc0a1f1888`, roots 0.0.6) returns 7 cubics; the published 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8) returns 8. The focused C# differentials pass 2/2 and compare every ordered endpoint and control against the matching version's own Rust result. Input generation and both Windows/MSVC Rust 1.100.1 outputs reproduce byte-for-byte under 120-second per-run limits. No runtime mismatch was found; Linux/macOS Rust output is unverified, so FLO-009 remains open for broader fitting profiles and native-host checks.

Added `CurveFittingRandomRustOracleTests.V031ThresholdBoundaryProfileMatchesPinnedRustOutput` and its 0.8.0 counterpart. The deterministic profile has nine samples `x=i`, `y=0.08i²+0.003i³`, fitted at eight thresholds from `0.0011` to `0.058`, selected around segment-count transitions from a wider sweep. Rust 0.3.1 returns 24 cubics across the eight cases; 0.8.0 returns 22. The versioned fitters differ at the tight boundary (`5` versus `4` cubics at `0.0011`; `4` versus `3` at `0.0024`), so the tests deliberately compare each C# namespace only with its own baseline. Both focused tests pass and compare every ordered start, endpoint, and control; the full Windows .NET 8 Release suite passes 1,841/1,841. Inputs and outputs are pinned by SHA-256 in the generator README. This profile found no C# mismatch; Linux/macOS Rust output remains unverified.
