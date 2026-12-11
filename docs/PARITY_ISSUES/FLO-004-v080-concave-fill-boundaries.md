# FLO-004: 0.8.0 additional concave-fill boundaries

**Triage:** bounded coverage gap; no C# mismatch is confirmed in the existing seed matrices.  
**Phase:** Phase 2 in progress.

## Baseline and current coverage

The baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`; `roots` 0.0.8). The target is `PathConcaveFillAlgorithms.FloodFillConcave` and the resulting `GraphPath`/`PathContour` behavior.

Existing source-backed matrices cover L-, C-, and S-shaped boundaries, irregular multi-hole shapes, narrow channels, notches, seed positions around reflex corners, and contour samples. Windows and Linux preserve tested topology with host-specific numeric fixtures where necessary.

## Gap

The seed audit explicitly leaves additional seed positions and boundary geometries open. The current samples do not prove parity for other concave arrangements, thin channels, or boundary-adjacent seeds.

## Phase 2 acceptance

Select one deterministic geometry and a small set of interior, edge, reflex-vertex, near-boundary, and exterior seeds that are not duplicates of current fixtures. Run the exact archive oracle with a bounded process; compare path/curve counts, every ordered cubic, and interior/exterior contour queries. If Rust returns empty output or does not return, record that behavior rather than inventing a polygon-based expectation.

**Dependencies:** uses GraphPath collision and cleanup behavior; candidate discovery is independent, while a production fix may need regressions in both fill and GraphPath suites.

## Progress

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossNarrowStaircaseCorridorsAndReflexVerticesMatchPinnedRust` with thirteen seeds across four corridors, four exact reflex vertices, and four nearby interior positions. The fixture records all ordered cubic coordinates and twelve contour queries per seed from the exact 0.8.0 archive. This extends seed-position evidence for a narrow, alternating channel; it does not establish general parity for arbitrary concave boundaries. The Windows target test has passed; an independent native Linux Rust oracle remains unverified.

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossAsymmetricAcuteNotchAndNearBoundaryMatchPinnedRust` with nineteen seeds on an asymmetric, multi-turn acute notch. The cases include interior and exterior seeds, near-boundary pairs, four exact notch vertices, and boundary-edge seeds. The exact 0.8.0 archive returns zero paths for each of the four exact notch-vertex seeds and for the right-edge seed; the bottom-edge seed returns two paths, while the other seeds return one to three paths. The fixture compares ordered cubic coordinates and twelve contour queries per seed. Exact-source Windows and Linux Rust output has identical case/path/curve ordering and contour results; 19 serialized coordinates differ by at most `1.13686837721616030e-13`. The .NET suite passed 1,768/1,768 on both hosts using host-specific fixtures. The observed boundary outcomes are recorded as source behavior, not generalized beyond these inputs.

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossSubUnitOpposingNotchNeckAndBoundaryMatchPinnedRust` for ten seeds around opposing notches separated by a 0.05-unit neck. The Windows/MSVC Rust 1.100.1 oracle returned 15 paths and 124 ordered curves across the ten cases, with 80 contour-query results; the fixture generator was rerun and reproduced the checked-in CSV byte-for-byte. The focused .NET test passed. Linux Rust output could not be rerun because the local Docker Linux engine was unavailable, so cross-host agreement remains unverified for this matrix. This is bounded evidence for one very narrow neck, not a general thin-channel guarantee.

See [the concave-fill seed audit](../API_AUDIT_V080_CONCAVE_SEEDS.md), [source-test inventory](../API_AUDIT_V080_CONCAVE_FILL_SOURCE_TESTS.md), and [path-fill audit](../API_AUDIT_V080_PATH_FILL.md).

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossThreeArmECombAndReflexVerticesMatchPinnedRust` for fourteen seeds across an E-shaped boundary with three rightward arms and two open gaps. The exact 0.8.0 archive returned fourteen paths and 229 ordered curves total, including zero paths for all four exact reflex-vertex seeds and five paths for the exterior-right seed; twelve contour queries are recorded per seed. The Windows Rust oracle and focused Windows C# differential agree within the existing `1e-6` curve-coordinate tolerance. WSL access was denied and the Docker Linux engine was unavailable, so Linux Rust output remains unverified. This adds one deterministic concave arrangement and does not establish general parity.

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossAngledRadialStarLobesAndReflexVerticesMatchPinnedRust` for an asymmetric 16-vertex, eight-lobe radial concave boundary. Its 21 seeds cover the center, lobe regions, all eight reflex vertices, two nearby reflex positions, an exterior point, and an outer vertex. The exact Windows/MSVC Rust 1.100.1 oracle contains 349 ordered cubics and 399 contour-query results; all 21 C# seed cases match the fixture. Linux Rust output remains unverified because Docker's Linux engine is unavailable and WSL access is denied. This adds angled-boundary evidence without resolving arbitrary concave-fill parity.

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossThreeAsymmetricTriangularNotchesMatchPinnedRust` for an x-monotone polygon with three differently sized oblique notches. Its 19 seeds cover six interior regions, all three exact reflex tips, inside/outside pairs one unit from each tip, three exterior locations, and one outer vertex. Exact Rust 1.100.1 output from the published 0.8.0 archive contains 22 paths, 359 ordered cubics, and 285 contour-query results; all C# cases match the Windows fixture. Exact reflex seeds return no paths, while two nearby exterior-side seeds return three paths each and the above-boundary seed returns six. Those are pinned source results for these coordinates. Linux Rust output remains unverified; this case broadens the geometry set without establishing general parity.

Added `ConcaveFillSeedMatrixV080Tests.SeedsAcrossOpposingNotchNeckScaleSweepMatchPinnedRust` for the opposing-notch geometry at neck widths `0.005`, `0.00005`, and `0.0000005`. Seven seeds per width cover the neck center, near-left/right interior points, exact left/right edges, and both opposing reflex vertices. The exact Windows/MSVC Rust 1.100.1 archive oracle contains 21 cases, 37 paths, 202 ordered cubics, and 168 contour queries; every C# output matches. Path counts vary with both width and seed, so the result is recorded as per-input behavior rather than a monotone width trend. Linux Rust output remains unverified.

Extended the same matrix to neck widths `0.000000005` and `0.00000000005`, preserving all seven seed positions at each width. The exact Windows/MSVC Rust 1.100.1 archive oracle now records 35 cases, 63 paths, 297 ordered cubics, and 280 contour queries. The new widths contribute 26 paths and 95 cubics; at width `5e-11`, the seven seed cases produce only four paths, compared with twelve at `5e-9`. All outputs remain separate per-seed observations and do not imply a general monotone scale law. The focused Windows C# differential passes; native Linux Rust output remains unverified. Fixture and generator hashes are recorded in the generator README.
