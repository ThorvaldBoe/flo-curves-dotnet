# FLO-007: additional pathological offset families

**Triage:** bounded finite coverage gap plus an observed 0.3.1 terminal-behavior divergence for non-finite control coordinates.
**Phase:** Phase 2 in progress.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both baselines have seeded offset matrices, scale/translation cases, and bounded cusp or repeated-control profiles; Windows and Linux Rust outputs match on the covered rows. Their offset implementations differ by version.

## Gap

Additional pathological families and macOS output remain open. The 0.3.1 offset tests already cover NaN and signed-infinite offset distances. A bounded Windows release probe of non-finite control coordinates found that NaN in either interior control exits with status `0xC00000FD` (stack overflow), while positive infinity in control 1 and negative infinity in control 2 did not return within three seconds. Isolated .NET 8 child-process probes using the same inputs did not return within three seconds for any of the four cases; `nan_control1` was extended to a 15-second watchdog and still did not return. Thus NaN controls have an observed terminal-behavior divergence; no C# output can be compared because neither side produced geometry. The probes were killed by their parent watchdogs, not run in-process.

In 0.8.0, separate three-second probes of the same four control-coordinate classes return one all-NaN cubic for each of the three offset variants; C# matches all twelve cases. These are version-specific source outcomes, not behavior to unify across baselines. The 0.3.1 non-finite-control divergence remains unresolved; avoid treating these unsupported geometry inputs as a finite-output regression.

The 0.8.0 direct-offset oracle now also covers a near-stationary start tangent: a `1e-9` first control displacement on a curve with ordinary-sized remaining controls. The exact archive returns three ordered cubics for offsets 0.25 to 1.5, and the C# result matches every coordinate. This is distinct from the existing tiny-scale and repeated-control cases.

The 0.8.0 scaling, LMS sampling, and LMS subdivision variants now also cover an exact stationary tangent inside a curve: control points `(0,0), (1,0), (0,0), (1,0)` produce zero derivative at `t=0.5`. The pinned Rust archive returns 1, 7, and 1 ordered curves respectively for offsets 0.25 to 1.5; the new C# differential matches all coordinates. This complements the near-stationary endpoint and cusp cases.

The matching 0.3.1 case is now pinned separately. The exact tag returns one curve for the same controls and offsets, with different control points from the 0.8.0 variants. The C# 0.3.1 offset matches all eight coordinates; this is an intentional version-specific behavior distinction.

A bounded near-stationary sweep perturbs the second control point's Y coordinate by ε while keeping the exact stationary case at ε=0 as a separate regression. For ε=`1e-3`, `1e-6`, and `1e-9`, 0.3.1 returns 3, 3, and 1 curves. In 0.8.0, scaling returns 12, 12, and 1 curves; LMS sampling returns 8, 11, and 9; LMS subdivision returns 1 for each. Every ordered coordinate for those six version/ε inputs and all three 0.8.0 variants is now compared to the pinned Rust output by the C# suite. This demonstrates a sharp topology change in the sampled band; it is not evidence of a continuous segment-count transition.

These new fixtures were generated with Windows Rust 1.100.1. Native Linux reruns are pending because the Docker Linux engine was unavailable during this verification; no cross-platform claim is made for the new rows yet.

## Phase 2 acceptance

Inventory offset-specific source branches not reached by current fixtures, then choose bounded cases for cusp-adjacent normals, degenerate curves, and large/small translated coordinates. For each case, run the exact versioned Rust oracle under a time limit before invoking C#. Record source crashes and non-returning calls separately. Compare full ordered output segments and coordinates; preserve separate fixtures if host results differ. Decide explicitly whether to exclude or safely normalize the confirmed 0.3.1 non-finite-control terminal divergence; do not emulate an unbounded loop or process crash without a deliberate compatibility decision.

**Dependencies:** direct offset APIs and adaptive offset subdivision feed path stroking in 0.8.0. Any implementation change must test direct offset, scaling, LMS sampling/subdivision, and the relevant stroke suite without collapsing the two baseline algorithms.

See [the 0.3.1 offset audit](../API_AUDIT_V031_OFFSET.md) and [the 0.8.0 offset audit](../API_AUDIT_V080_OFFSET.md).

## Phase 2 progress

Added two finite 0.3.1 cases with near-zero start or end endpoint tangents (`1e-9` tangent scale), varying offsets, and complete ordered output comparisons. The exact tag returns one segment for each case; `OffsetEdgeInputsRustOracleV031Tests.NearStationaryEndpointTangentsMatchPinnedRustOutputs` passes. Added the distinct finite near-stationary start-tangent case to the 0.8.0 direct-offset oracle; all three ordered cubic outputs match the pinned archive. Added four 0.8.0 non-finite control cases across scaling, LMS sampling, and LMS subdivisions; all ordered output coordinates match the pinned archive. Added exact interior stationary-tangent cases to 0.3.1 and 0.8.0; both baseline-specific C# differentials pass and preserve their distinct outputs. The 0.3.1 non-finite-control probes remain source termination observations only. FLO-007 remains open for additional pathological inputs and native macOS output.

Added `OffsetLargeTranslationRustOracleTests.V031OffsetAtLargeTranslationMatchesPinnedTag` and `V080OffsetAtLargeTranslationMatchesPublishedArchive` for a finite 16-unit cubic translated to `(2^48,-2^48)`, whose binary64 coordinate spacing is `0.0625`. Both exact Rust processes complete under a 15-second watchdog and return one segment for offsets `0.5` to `1.5`; the two baseline outputs differ in their controls and are checked against separate fixtures. C# matches each complete ordered segment within one representable coordinate step (`0.0625`). The focused tests pass 2/2 and both Rust fixture outputs regenerate byte-for-byte. This adds a translation magnitude beyond the current offset matrices; it does not claim general translation invariance. Native Linux Rust output and macOS output remain unverified for this case.

Added `OffsetTangentOracleV080Tests.LmsOffsetVariantsMatchPinnedRustWithVaryingNormalAndTangentCallbacks` for the 0.8.0 public LMS sampling and adaptive subdivision APIs. Both use the same finite S-shaped inflection curve with normal callback `1+2t` and nonzero tangent callback `-2+4t`; the exact archive returns six sampling cubics and four subdivision cubics. C# compares every ordered segment and coordinate against separate pinned Rust outputs. The oracle rerun reproduced the Windows fixture byte-for-byte. This closes the explicit zero-tangent-only coverage limitation for these callback APIs on one bounded curve; broader callback profiles and native Linux/macOS output remain open.

Added a 0.3.1 finite concave cubic whose endpoint finite unit-normal segments cross at `(0.4,0.3)`, inside both segments, covering the source branch that scales a simple offset around that intersection. Constant (`2→2`), varying (`2→6`), and sign-crossing (`-2→3`) offset profiles each return one ordered cubic from the exact tag; the C# test compares all eight coordinates against the Windows/MSVC Rust 1.100.1 fixture and passes. This closes coverage for that specific branch/input family only. Native Linux/macOS output and other pathological offset families remain open.

Isolated .NET 8 Release probes now exercise the four exact 0.3.1 non-finite-control inputs under parent-process timeouts. All four C# calls exceeded three seconds; the first NaN-control case also exceeded 15 seconds. Rerunning the exact Rust 1.100.1 generator confirmed both NaN cases exit with status `0xC00000FD`, while both infinity cases exceed three seconds. This confirms a terminal-behavior divergence for NaN controls. No normal C# test asserts an infinite loop or process crash; the finding remains open for an explicit invalid-input policy decision. The matching 0.8.0 behavior remains separately covered.

Added a finite double-inflection feature-span differential using the existing classifier fixture `(0,0), (-4,0), (-3,0), (-5,-2)` and its reversed traversal. At offsets `0.25→1.5`, the exact 0.3.1 `offset` output has 2 segments forward and 3 reversed; the reversed Rust output repeats its final segment. Exact 0.8.0 `offset_scaling` returns 7 segments in either direction. Both C# baselines match every ordered endpoint and control and assert the corresponding feature-parameter ordering. This pins the legacy 0.3.1 span behavior separately from the 0.8.0 scaling behavior; it does not indicate a within-baseline mismatch. The two Windows Rust fixtures regenerate byte-for-byte. Linux/macOS output remains unverified.

Added the corresponding loop-feature direction matrix using the pinned classifier input `(148,151), (292,199), (73,221), (249,136)` and its reversed traversal. At offsets `0.25→1.5`, exact 0.3.1 `offset` returns 6 segments forward and 7 reversed; exact 0.8.0 `offset_scaling` returns 25 and 28. Both C# implementations match their own complete ordered Rust fixtures, and the generator reruns byte-for-byte. Linux/macOS output remains unverified.

Added a degenerate constant-curve case with all four points equal to `(1,1)`, checked with both zero offsets and offsets `0.25→1.5`. Exact 0.3.1 `offset` returns one point-like segment with all coordinates `(1,1)` in both cases. Exact 0.8.0 `offset` returns one segment whose start/end remain `(1,1)` and whose two controls are NaN, even for zero offsets. Both C# baselines match their own complete outputs; this is a source-version behavior difference, not a cross-version normalization target. Rust 1.100.1 generators reproduce both Windows fixtures. Linux/macOS output remains unverified.

Added exact-zero endpoint-tangent cases for curves `(0,0),(0,0),(1,1),(2,0)` and `(0,0),(1,1),(2,0),(2,0)`, with offsets `0.25→1.5`. Exact 0.3.1 `offset` returns one segment for each; exact 0.8.0 `offset` returns three for the zero-start-tangent curve and two for the zero-end-tangent curve. Both C# versions match each full ordered Rust output. Rust 1.100.1 regenerated the Windows fixtures from the two pinned source packages; Linux/macOS output remains unverified.

Extended the same 0.8.0 inputs to all three public offset variants. With a linear normal-offset callback and the default subdivision options, `offset_scaling` returns 1/1 segments for zero-start/zero-end tangent, LMS sampling returns 4/5, and LMS subdivisions returns 1/1. Every ordered cubic matches the published-archive fixture. This closes only these API/input combinations; other callback profiles and Linux/macOS output remain open.
