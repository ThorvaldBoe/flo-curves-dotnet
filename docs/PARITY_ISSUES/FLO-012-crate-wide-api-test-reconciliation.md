# FLO-012: crate-wide API and active-test reconciliation

**Triage:** audit-completion gap; no missing public symbol or runtime mismatch is asserted.  
**Phase:** Phase 1 inventory work.

## Baselines

- `flo_curves` 0.3.1: tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; manifest dependency `roots` 0.0.6.
- `flo_curves` 0.8.0: published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; manifest dependency `roots` 0.0.8.

## Gap

The versioned [0.3.1 public-surface inventory](../API_AUDIT_V031_PUBLIC_SURFACE.md) and [0.8.0 public-surface index](../API_AUDIT_V080_PUBLIC_SURFACE.md) describe their export areas and link to many detailed audits. The aggregate [API differences](../API_DIFFERENCES.md#remaining-audit-work) still says the full two-baseline item-by-item signature/behavior review and complete source-test inventory are unfinished. A module/export map does not itself establish that each public overload, generic constraint, default method, observable edge case, and active upstream test assertion is reconciled to C# evidence. The 0.8.0 crate archive also omits `tests/`, so its active test inventory must retain its embedded source-commit provenance.

This is an audit deliverable gap, not evidence that a particular C# member or test is missing.

## Work to close Phase 1

1. Walk every public export and publicly reachable declaration from each exact baseline, including overloads, generic bounds, default trait methods, and version-specific module presence.
2. Walk every active upstream test assertion, distinguishing discovered Cargo tests from unreferenced files, ignored tests, commented assertions, and tests that cannot run on the host.
3. Link each item to its focused audit, implementation mapping, and relevant behavioral test/oracle; record explicit supplemental C# members outside the baseline surface.
4. Mark each unresolved item as a bounded follow-up issue or document why it is non-actionable; reconcile stale aggregate statements against the focused audits.
5. Record final per-baseline counts and the exact source identity used, including the 0.8.0 archive/source-commit distinction.

## Source-test count checkpoint (2026-12-10)

A preliminary count from the exact pinned sources and saved full-run evidence narrows the remaining reconciliation:

| Baseline | Source attributes | Saved Cargo run | Current reconciliation |
| --- | --- | --- | --- |
| 0.3.1 tag `fccd933942532562557be2a61a706ebc0a1f1888` | 58 unit-test attributes under `src/`; 273 under `tests/` (331 total) | 330 discovered tests passed | The extra attribute is in `tests/bezier/path/arithmetic_intersect.rs`, which the test module tree does not declare. This known inactive source assertion is excluded from the behavioral QA count. |
| 0.8.0 archive source commit `59e235e20cf1d2de919d257a9eead53f49671128` | 77 unit-test attributes under `src/`; 613 textual `#[test]` matches under `tests/` (690 total) | Windows run: 77 unit tests; 610 integration cases (609 passed, 1 ignored); 7 doctests; 693 passed overall | All 67 integration-test Rust files are reachable from the five top-level test roots. Three `#[test]` matches are inside block comments: `nearest_point_on_curve_newton_raphson_7`, `offset_lms_subdivision_sampling_arc_fit_single_curve`, and `chisel_columns`. Excluding those leaves 610 discovered integration cases, matching the saved Cargo run. One discovered test is ignored in the Windows run. Counts reconcile; assertion-intent mapping remains incomplete. |

Completed slice: all 27 active tests in exact-tag `tests/bezier/path/arithmetic_add.rs` (0.3.1) now have a source-test-to-C# intent crosswalk in [the GraphPath arithmetic audit](../API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md). The direct self-collision idempotence and rectangle graph-count assertions were checked against the exact source inputs and target methods.

Completed slice: the 0.8.0 vectorization public API and all 92 active tests in its six source modules are crosswalked by assertion intent in [the vectorization audit](../API_AUDIT_V080_VECTORIZE.md). The published archive SHA-256 is 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; its embedded source commit is 59e235e20cf1d2de919d257a9eead53f49671128, which pins roots 0.0.8. No distinct unmapped assertion, missing export, or confirmed parity mismatch was found in this slice; it does not close the crate-wide audit.

Completed slice: all 46 active tests in exact-tag tests/bezier/path/graph_path.rs (0.3.1) are mapped by intent to the versioned C# GraphPath, ray, and exterior-path tests in the [GraphPath source-test crosswalk](../API_AUDIT_V031_GRAPH_PATH_TEST_CROSSWALK.md). This file-level inventory found no distinct confirmed mismatch; FLO-003 still tracks broader residual matrices and cross-file cases.

Completed slice: the 0.8.0 path-foundation audit covers all six active tests in tests/bezier/path/path.rs, to_curves.rs, and is_clockwise.rs, mapping them to existing versioned path-construction, conversion, and winding tests in the [path-foundation audit](../API_AUDIT_V080_PATH_FOUNDATION.md). This slice found no distinct mismatch; adversarial construction inputs remain tracked by FLO-011.
Completed slice: the 11 active tests in exact-source `tests/bezier/path/checks.rs` (0.8.0) are classified as test-harness self-checks for Rust-only path comparison helpers; the one active `permute.rs` test maps to C# `PathPermutationsPreserveClosedPolygonPointsInOrder`. Both modules are declared by the pinned test root. The helper implementations are not library exports and do not create a porting issue; details are in the [path-foundation audit](../API_AUDIT_V080_PATH_FOUNDATION.md).


Completed API slice: the public declarations in exact-tag src/bezier/path/graph_path (GraphPathEdgeKind, GraphEdgeRef, GraphPath, CollidedGraphPath, GraphEdge, and GraphRayCollision, including their public methods) are mapped to the 0.3.1 C# surface in [the GraphPath API audit](../API_AUDIT_V031_GRAPH_PATH.md). The public-symbol sweep found no missing named counterpart; representation and generic-bound adaptations are described there. This does not close FLO-003's broader behavior matrices.

Completed slice: all 51 active tests in exact-source tests/bezier/path/graph_path_tests.rs (0.8.0) are mapped by assertion intent in the [GraphPath source-test crosswalk](../API_AUDIT_V080_GRAPH_PATH_TEST_CROSSWALK.md). No distinct confirmed mismatch was established; broader and cross-file GraphPath matrices remain under FLO-003.

Audit reconciliation: the 0.8.0 affine-scale audit overstated successor-link coverage. Direct fixture and assertion review confirmed that affine continuation references are absent; the audit was corrected and this bounded gap is now explicit in FLO-003. It is a coverage/documentation gap, not a confirmed behavior mismatch.
Completed slice: all six active tests in exact-tag tests/bezier/path/arithmetic_complicated_paths.rs (0.3.1) are mapped to their C# cleanup geometry and topology checks in the [GraphPath arithmetic audit](../API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md). This adds source-level traceability for difficult curve and exterior-path cases; no distinct new gap was identified.

Completed slice: all four active tests in exact-tag tests/bezier/path/arithmetic_sub.rs (0.3.1) map to existing subtraction, doughnut/erase, and corner-cut C# cases in the [GraphPath arithmetic audit](../API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md). No distinct behavior gap was established.
Inventory disposition: `tests/bezier/path/arithmetic_cut.rs` is absent from exact tag `fccd933942532562557be2a61a706ebc0a1f1888` and is not declared by the tag's path test module. The 0.3.1 public path-arithmetic API has no `path_cut`; the relevant corner-cut behavior is `arithmetic_sub.rs::cut_corners`, already mapped above. Do not count a similarly named file in a mutable checkout as part of the pinned test inventory.

Completed slice: the declared 0.8.0 `tests/bezier/path/arithmetic_intersect.rs` module has 10 active tests and one ignored reverse-direction test. Its active intersection/full-intersection assertions map to existing versioned C# regressions in the [arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md); the ignored Rust case is separately identified and not counted as active behavioral QA. No active assertion remains unmapped.

Completed slice: all 31 active test functions in exact-source `tests/bezier/path/arithmetic_add.rs` (0.8.0) are crosswalked to C# boolean, cleanup, GraphPath, and shared-point tests in the [arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). The module is declared with no ignored tests; no active assertion or behavior gap was left unmapped.

Completed slice: all four active tests in exact-source `tests/bezier/path/arithmetic_cut.rs` (0.8.0) map by exact input and result intent to existing C# `PathCut` cases and pinned geometry fixtures in the [arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). This module is declared and has no ignored tests; no new gap was found.

Completed slice: all 27 active test functions in exact-source `tests/bezier/path/arithmetic_sub.rs` (0.8.0) are crosswalked by input and assertion intent to existing versioned C# subtraction and graph tests in [the arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). This corrects the prior count sentence, which incorrectly said both arithmetic add and subtract files contained 31 active tests; `arithmetic_add.rs` has 31 and `arithmetic_sub.rs` has 27. No distinct parity gap was established by this slice.

Completed slice: all 20 active tests in the 0.8.0 arithmetic_chain_add.rs and arithmetic_complicated_paths.rs modules now have function-level C# mappings in the [0.8.0 GraphPath arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). This resolves a documentation crosswalk gap within FLO-012; no new behavior issue was identified.

Completed slice: all 22 active tests in exact-tag tests/bezier/path/rays.rs (0.3.1) map by assertion intent to the C# apex, branch, endpoint, and glancing ray suites in the [ray-collision audit](../API_AUDIT_V031_GRAPH_RAY_COLLISIONS.md). No distinct behavior gap was established by this file-level crosswalk.

Completed slice: all 14 active functions in exact-tag `tests/bezier/path/arithmetic_chain_add.rs` (0.3.1) are crosswalked in the [GraphPath arithmetic audit](../API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md). Two source cases lack exact-operation C# output assertions: the overlapping-circle and ordered rectangle cases call `path_add_chain` in Rust, while current C# coverage uses `PathAdd` for matching/similar inputs and exercises `PathAddChain` on other shapes. This bounded test-coverage gap is now explicit under FLO-003; no runtime mismatch is asserted.

Completed slice: all four active tests in exact-tag tests/bezier/path/intersection.rs (0.3.1) are explicitly mapped to the curve/path intersection fixture tests in the [path-intersection audit](../API_AUDIT_V031_PATH_INTERSECTION.md). No uncovered material assertion or new behavior gap was found in this module.

Completed slice: the five active tests across exact-tag path.rs, to_curves.rs, and is_clockwise.rs plus both bounds.rs tests (0.3.1) are individually mapped to C# path reversal, conversion, orientation, exact/fast bounds, and generic-union tests in the [path-foundation audit](../API_AUDIT_V031_PATH_FOUNDATION.md) and [path-bounds audit](../API_AUDIT_V031_PATH_BOUNDS.md). No untriaged source assertion remains in these modules.

Completed slice: all four active 0.8.0 tests in `tests/bezier/path/intersection.rs` and both active tests in `tests/bezier/path/bounds.rs` are individually crosswalked by assertion intent to existing path-intersection fixtures and exact/fast bounds tests in [the intersection audit](../API_AUDIT_V080_PATH_INTERSECTION.md) and [the bounds audit](../API_AUDIT_V080_PATH_BOUNDS.md). The source modules are declared in the exact source test tree. No distinct behavior gap was found; this completes only these two modules, not the crate-wide inventory.

Completed slice: all 22 active tests in exact-source `tests/bezier/path/rays.rs` (0.8.0) are crosswalked by assertion intent to the C# branch, apex, endpoint, and glancing-ray suites in [the GraphPath ray-collision audit](../API_AUDIT_V080_GRAPH_RAY_COLLISIONS.md). The test root declares this module, and no ignored tests or distinct behavior mismatch were found. This closes a documentation omission under FLO-012; it does not add an issue.

Completed slice: all 28 active tests in exact-tag `tests/bezier/curve_intersection_clip.rs` (0.3.1) are crosswalked by assertion intent to versioned curve-clipping, point-solving, and host-specific Rust-oracle tests in the [curve-clipping test crosswalk](../API_AUDIT_V031_CURVE_CLIP_TEST_CROSSWALK.md). The source module is declared and has no ignored tests. The collinear endpoint TODO retains active assertions and has separate Windows/Linux release-oracle evidence; a nearby-curves case has its only result-bound assertion commented out upstream. The two direct `solve_curve_for_t` endpoint assertions are not covered at `t=1` by the current direct C# solver test and are recorded under FLO-005. No runtime mismatch is claimed.

Completed slice: all 40 active tests in source-commit `tests/bezier/curve_intersection_clip_tests.rs` (0.8.0) are crosswalked by assertion intent to versioned clipping and solver tests/oracles in the [curve-clipping test crosswalk](../API_AUDIT_V080_CURVE_CLIP_TEST_CROSSWALK.md). The module is declared and has no ignored tests. The two `solve_for_end_*` cases require a direct static-axis solver endpoint assertion not present in C#; this bounded coverage gap is recorded under FLO-005 alongside the matching 0.3.1 direct solver endpoint gap. No runtime mismatch is claimed.

Completed slice: all six active tests in exact-source `tests/bezier/section.rs` (0.8.0) are crosswalked in the [curve-core audit](../API_AUDIT_V080_CURVE_CORE.md). Review found two bounded assertion gaps: the exact `(0.2,0.6)` original-parameter tuple is not asserted, and the nested-section case does not compare sampled points to the original curve. Both are recorded as Phase 2 work in FLO-013; no behavior mismatch is claimed.

Completed slice: the two active `tests/bezier/subdivide.rs` tests in each baseline are mapped to the direct scalar subdivision and built-in curve subdivision regressions. The 0.3.1 audit also covers the caller-selected output-factory default; the 0.8.0 audit covers its direct scalar and generic-coordinate overloads. See [0.3.1 curve core](../API_AUDIT_V031_CURVE_CORE.md) and [0.8.0 subdivision](../API_AUDIT_V080_SUBDIVISION.md). No active source assertion remains unmapped in these two files.

Completed slice: all 11 active tests in exact-source `tests/bezier/normal.rs` (0.8.0) are mapped by assertion intent in the [curve-core audit](../API_AUDIT_V080_CURVE_CORE.md). The audit's prior count of 12 was corrected to 11; no active assertion remains unmapped and no additional issue was found.

Completed slice: both active tests in exact-tag 0.3.1 `tests/bezier/normal.rs` map directly to `CurveNormalV031Tests.NormalForStraightLinePointsUp` and `NormalAtCurveStartFollowsTheFirstControlPoint`, with matching curves, parameters, and directional assertions. The module is declared, has no ignored test, and has no remaining assertion gap.

Completed slice: the one active `calculate_tangent_for_straight_line` test in exact-tag 0.3.1 and source-commit 0.8.0 is crosswalked to `CurveGeometryV031Tests.StraightLineTangentMatchesThePinnedDerivativeAtSeveralParameters` and `CurveGeometryV080Tests.DerivativesAndTangentMatchTheRustFixtures`. Both C# cases preserve the source curve and tangent value at `t=0.5`, then check equal components at `t=0`, `0.5`, `0.7`, and `1`; the 0.8.0 case additionally covers `TangentAtPos`. The test module is active in both baselines with no ignored test, and no assertion remains unmapped.

Completed slice: the five active tests in source-commit `tests/bezier/length.rs` (0.8.0) are mapped to point-curve and cubic adaptive-length comparisons against the 1,000-step walk in the [versioned curve-length audit](../API_AUDIT_CURVE_LENGTH_VERSIONED.md). The test module is declared and has no ignored tests. The exact 0.3.1 tag has no file at that path; its distinct fixed-step estimate cases are covered separately.

Completed slice: the 11 active tests in exact-tag `tests/line/intersection.rs` (0.3.1) are crosswalked to finite line intersections and rectangle-clipping fixtures in the [line API audit](../API_AUDIT_V031_LINE_API.md). The source module is reachable, has no ignored tests, and all active assertions are mapped; supplemental near-parallel oracle cases remain separately classified.

Completed slice: all eight active tests in exact-tag `tests/line/coefficients.rs` (0.3.1) map to the pinned line-sample and signed-distance cases in the [line API audit](../API_AUDIT_V031_LINE_API.md). The source module is declared, has no ignored tests, and no assertion remains unmapped.

Completed slice: all 13 active tests in source-commit `tests/line/intersection.rs` (0.8.0) are crosswalked by assertion intent to line/ray oracle cases and clipping tests in the [0.8.0 line/ray audit](../API_AUDIT_V080_LINE_RAY.md). The path is declared from the pinned `tests/line/mod.rs`, has no ignored tests, and no active assertion or behavior mismatch remains untriaged. The module is `tests/line/intersection.rs`, not `tests/bezier/line/intersection.rs`.

Completed slice: all 17 active tests in source-commit `tests/line/coefficients.rs` (0.8.0) map by assertion intent to the pinned coefficient residual, signed-distance, point-position, coordinate-query, and perpendicular-line C# checks. The module is declared and has no ignored tests; no source assertion remains unmapped. The public C# tuple-line `Coefficients()` and `UnnormalizedCoefficients()` extension call shapes are not directly exercised by `TupleLineV080Tests`; record that as supplemental API coverage follow-up under FLO-012, not a source-test gap or confirmed defect.

Completed slice: all eight active `tests/bezier/path/point.rs` tests in each baseline are crosswalked to the versioned `BezierPathV031Tests` and `BezierPathV080Tests` square and cubic-circle containment cases. The source files are identical across the two pinned trees and each path module declares `point`; the mapped assertions cover interior queries, near-edge points, square-edge exclusion, points outside bounds, circle points inside its bounds but outside the curve, and a ray crossing the circle's repeated start point. No test is ignored and no active assertion remains unmapped. The detailed 0.3.1 public surface and winding analysis remains in [the containment audit](../API_AUDIT_V031_PATH_CONTAINS_POINT.md).

Completed slice: the exact-tag 0.3.1 `tests/line/to_curve.rs` test and the source-commit 0.8.0 `tests/line/to_curve.rs`, `angle.rs`, and `nearest.rs` tests are declared from their respective line modules and map to existing versioned line-conversion, angle, nearest-point, and nearest-parameter assertions. The active counts are 1 for 0.3.1 conversion and 17 for the 0.8.0 modules combined (1 conversion, 6 angle, 10 nearest); none is ignored. The C# conversion tests check both controls for the pinned endpoints, the angle fixtures check all four axis directions and both angle-to orders, and the nearest suites check each axis-aligned case, the dense scan, and the nearest-parameter cases. No active source assertion remains unmapped and no distinct behavior mismatch was identified.

Completed slice: all six active tests in `tests/bezier/basis.rs`, `bounds.rs`, and `derivative.rs` for each baseline are crosswalked to existing C# checks. Both basis endpoints and the 100-sample basis/De Casteljau comparison map to the versioned basis tests; 0.8.0 also directly exercises its scalar basis overload in `BasisHelpersV080Tests`, while 0.3.1's corresponding basis matrix uses `Coord2` and its scalar overload is exercised by solver/subdivision tests. The two straight/curved bounds cases map to `CurveGeometryV031Tests` and `CurveGeometryV080Tests`, and each scalar first-derivative assertion maps to `ScalarDerivativeReturnsPinnedFirstDerivative`. All three source modules are declared in each test tree and have no ignored tests; no behavior mismatch was identified.

Completed slice: the two active tests in exact-source `tests/bezier/flatness_tests.rs` (0.8.0) are mapped to the versioned C# line and collinear-control flatness tests in the [flatness test crosswalk](../API_AUDIT_V080_FLATNESS_TEST_CROSSWALK.md). The module is declared and has no ignored tests. No distinct behavior gap was found.

Completed slice: the exact-tag 0.3.1 convex-fill module's one active `fill_convex_circle` test and the source-commit 0.8.0 module's four active circle/doughnut trace/fill tests map by their radial, adjacency, nonempty-result, and accessible-boundary assertions to `PathFillConvexV031Tests` and `PathFillConvexV080Tests`. Both module trees declare `fill_convex`; none of these tests is ignored. The C# cases preserve the source input geometry and tolerances, and no active assertion remains unmapped.

The 0.8.0 count uses the source tree paired with the published archive, whose manifest reports version 0.8.0 and `roots` 0.0.8. Its external `tests/` tree is from the embedded source commit because the `.crate` archive omits tests. The Cargo output also records seven doctests separately; do not mix doc-test totals with the supplied source-snapshot metric or with the active integration-test inventory.

These counts are a reconciliation checkpoint, not a claim that the currently ported C# suite contains only the Cargo test count or that every assertion has been mapped. Continue with test-function-level extraction and compare each active test's assertion intent with the focused audits and differential fixtures.
## Phase 1 acceptance

The export and active-test matrices have no untriaged rows for either baseline. Every non-mapped row has a specific disposition and rationale; uncertain behavior is preserved as an issue rather than silently treated as parity. The aggregate overview links to the completed matrices and states remaining environment limits such as native macOS validation.

**Dependencies:** relies on the focused audit notes and exact-source/test inventories. It can proceed independently of phase-two fixes, though a newly discovered discrepancy may add or refine a follow-up issue.
