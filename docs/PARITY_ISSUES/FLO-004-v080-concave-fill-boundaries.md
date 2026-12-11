# FLO-004: 0.8.0 additional concave-fill boundaries

**Triage:** bounded coverage gap; no C# mismatch is confirmed in the existing seed matrices.  
**Phase:** Phase 1 candidate discovery.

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

See [the concave-fill seed audit](../API_AUDIT_V080_CONCAVE_SEEDS.md), [source-test inventory](../API_AUDIT_V080_CONCAVE_FILL_SOURCE_TESTS.md), and [path-fill audit](../API_AUDIT_V080_PATH_FILL.md).
