# flo_curves parity issue register

This register tracks work discovered during Phase 1 of the flo_curves port. An entry may be a confirmed defect, a bounded coverage gap, or an environment-dependent validation gap. The triage field distinguishes these states; an unverified case is not a confirmed C# bug.

## Phase 1 status

- **Issue notes:** 14 total, beginning with FLO-001 on 2026-12-10; 6 remain open and FLO-002/FLO-005/FLO-006/FLO-007/FLO-010/FLO-012/FLO-013/FLO-014 are resolved. FLO-014 was added on 2026-12-12 from Phase 2 six-way GraphPath testing.
- **Phase 1 estimate:** complete (100%) as of 2026-12-11. The two-baseline public declaration delta found no untracked public symbol or generic call shape; all 1,018 source-test inventory rows have valid navigation pointers, and both baseline reviews found every active source-test group mapped to C# assertion evidence or explicitly classified as a follow-up or non-actionable case. All material Phase 1 audit gaps are assigned among the 13 audit notes. FLO-014 is a later Phase 2 behavior finding; the completed audit milestone does not claim complete C# behavioral parity.
- **Exit criterion:** every material open audit finding is either linked to a self-contained issue note or explicitly marked as non-actionable/out of scope; a final source/API audit sweep finds no untriaged explicit gaps. Phase 1 does not require implementing fixes.

## Open follow-up entries

The chronological notes below are historical progress entries. Their blank-pointer counts, issue totals, and percentage estimates are snapshots from earlier checkpoints; current totals and Phase 1 status are stated above.

| ID | Scope | Triage | Current state |
| --- | --- | --- | --- |
| [FLO-001](FLO-001-v080-stroke-zero-width.md) | 0.8.0 nonempty stroke at zero/negative width | The standard ordinary-scale zero-width arch is proven not to reach the Rust loop's normal exit under an unbounded-memory model; other ordinary-scale shapes remain unresolved. Origin-centered constant matches; negative width fails fast in C#. | For the standard arch, the exact-source rightmost interval remains strictly positive through 53 bisections; its midpoint then rounds to the endpoint, which Rust keeps subdividing forever in the abstract loop. Actual processes exhaust finite resources before reaching that recurrence. Tiny-scale outputs match Rust: the origin-centered constant, five translated constants, and standard arch at sampled scales `1e-156` through `1e-165`. Ordinary-scale stroke output has no value oracle. C# guards midpoint stagnation with `InvalidOperationException` if reached; negative widths on nonempty paths throw `ArgumentOutOfRangeException`. |
| [FLO-003](FLO-003-graphpath-residual-matrices.md) | GraphPath random distributions, arithmetic, and collision source-test inventory | Bounded acceptance met; broader coverage gap remains | The one-layout Phase 2 criterion is met by complete 0.8.0 four-circle and mixed-shape matrices, plus paired 0.3.1 curved-ray/four-circle cases, the 20-case mid-crossing traversal matrix, and byte-identical Windows/Linux cubic-line endpoint-tangency matrices; the symmetric and irregular 0.3.1 four-circle matrices now also have Linux fixtures with unchanged topology, as do both 120-order irregular five-circle matrices; 0.8.0 retains host-specific ordered topology despite matching per-order counts. The same 240-case irregular six-cubic corpus has independent baselines for both versions. Paired 0.3.1/0.8.0 three-way, four-way, five-way, and six-way concurrent-cubic matrices compare all 720 orders per six-way baseline on Windows and Linux. C# matches each host's Rust output; the mixed-shape matrices vary in graph counts across 8/24 0.3.1 orders and 5/24 0.8.0 orders; the 0.8.0 six-way source differs structurally in 20 orders, and the four-circle source has different edge records in all 24 orders across hosts. Broader distributions and native macOS remain open. |
| [FLO-004](FLO-004-v080-concave-fill-boundaries.md) | 0.8.0 additional concave-fill seeds and boundary geometries | Coverage gap | L/C/S, irregular holes (including the 23-seed three-hole matrix), narrow channels, notches, reflex-corner matrices, a concentric doughnut-hole seed, H bridge, winding spiral corridor, and a four-level nested-contour seed matrix with matching Windows/Linux topology are covered. The 14-seed spiral matrix compares full paths and merged graphs plus 13 contour queries per seed; Windows/Linux topology is identical and the maximum curve-coordinate delta is `3.56e-14`. The latest .NET 8 Release suites pass 1,962/1,962 on both Windows and Linux with no skips. The upstream sparse-ray extra-hole doughnut, centered/offset circle fills, and all three gap-omission circle/doughnut cases now have full ordered-curve and contour comparisons against host-specific Windows/Linux Rust fixtures (14+9 cubics for sparse rays; identical centered/offset outputs; 6+6+8+6 for the gap-omission slice, with four sub-1.5e-14 host coordinate deltas). The duplicate-hole insertion-order tie and 10-unit narrow-channel GraphPath cases now also have Linux Rust 1.100.1 fixtures row-identical to Windows; both C# differentials select host fixtures and pass on Windows/Linux. Broader shapes and native macOS remain open; this is bounded evidence, not general concave-fill parity.
| [FLO-008](FLO-008-macos-native-parity.md) | Native macOS Rust/C# oracle validation | Environment gap | macOS output is not validated; requires a native runner. |
| [FLO-009](FLO-009-curve-fitting-difficult-cases.md) | Difficult curve-fitting differentials | Coverage gap | Closed-loop 0.8.0 sweeps cover all 256 seam rotations for two profiles. Both the figure-eight and three-lobed exhaustive matrices now have regenerated Linux fixtures and host-specific C# differentials; the three-lobed output has a large host-specific numeric divergence at rotation 28 despite matching row structure and curve counts. Repeated and one-ULP cases are also covered. The six-case 0.3.1/0.8.0 sample-count matrix is byte-identical between Windows/Linux Rust and C# passes on both, including 0.3.1's dropped trailing one-point blocks. A new eight-case tolerance-edge matrix also has identical Windows/Linux Rust outputs for both versions and compares signed zero, negative finite, infinities, NaN, and the smallest positive tolerance; negative finite, negative infinity, and NaN are expected failures. Both baselines now have exact explicit-tangent `fit_curve_cubic` matrices with eight additional zero, scaled, reversed, and axis-aligned tangent cases; Windows/Linux Rust outputs match byte-for-byte. The 28-scale underflow-boundary matrix, six-profile subnormal matrix, reversed 257-sample near-cusp profile, and 256-sample cusp-between-points profile now have exact Windows/Linux Rust oracles and C# regressions on both hosts; broader fitting families and native macOS remain open. |
| [FLO-011](FLO-011-v080-path-foundation-adversarial.md) | Adversarial 0.8.0 path construction | Coverage gap | Seven earlier profiles plus the 38-row exact-maximum-coordinate matrix have Windows/Linux Rust fixtures; a minimum-subnormal/minimum-normal matrix with reflected-axis cases now has Linux Rust output byte-identical to Windows and exact-bit C# regressions on both hosts, covering curves, signed-zero bounds, and winding. 24 single-cubic, 42 two-cubic, 30 builder line/cubic, and 36 three-segment line/cubic/line NaN/Infinity coordinate-slot cases, plus 78 four-segment and 96 five-segment coordinate-slot cases and five selected multi-fault inputs (311 paths total, 3,390 rows), has byte-identical Windows/Linux Rust output and a full C# differential for conversion, reversal, exact/fast bounds, and winding. Full Windows and Linux .NET 8 Release suites pass 1,962/1,962 with no skips. Native macOS and six-or-more segment non-finite paths remain open; line segments are represented as cubics and the path model has no distinct quadratic-segment variant. |

## Resolved follow-up entries

- **FLO-014 — Resolved for per-host parity:** the shared fat-line convex-hull operation now preserves Rust's multiplication-by-one-third order. Both versioned six-way matrices compare all 720 complete ordered graphs against each host's Rust fixture. The 0.8.0 source itself differs structurally in 20 Windows/Linux orders. Full Windows and Linux Release suites pass 1,938/1,938.

FLO-007's fixed finite acceptance checklist is complete. The version-specific offset branches and threshold families are pinned, the full Windows Release suite passes 1,912/1,912, and native Linux Rust 1.100.1 reproduces both the 0.8.0 96-input/four-variant random matrix (3,689 rows) and the new 0.995 cutoff matrix (13 rows) exactly after newline normalization. Native macOS remains FLO-008; any new finite family gets its own bounded follow-up. At that checkpoint, the issue count was 13 total, 6 open and 7 resolved.

| ID | Scope | Resolution |
| --- | --- | --- |
| [FLO-002](FLO-002-v080-high-degree-roots.md) | 0.8.0 higher-degree/non-centered root profiles | 12 exact-release cases across degrees 25–35 pass; bounded scope only, no arbitrary-degree completeness claim. |
| [FLO-005](FLO-005-curve-solver-stress.md) | Both baselines curve parameter solver coverage | Endpoint tests plus the broad Windows .NET solver suite pass against host-specific Windows/Linux Rust corpora; macOS remains under FLO-008. |
| [FLO-006](FLO-006-v031-classifier-stress.md) | 0.3.1 classifier distribution | Existing 4,096-case corpus plus 128 exact-tag reversed cases cover scale/translation, near-collinear, repeated controls, and reversed inputs; no mismatch found. New reversed Rust fixture is Windows-generated; native Linux regeneration is not claimed. |
| [FLO-007](FLO-007-pathological-offsets.md) | Both baselines' pathological curve offsets | Fixed finite checklist complete: version-specific branch/threshold oracles, 1,912/1,912 Windows Release tests, and native Linux Rust agreement for the 0.8.0 96-input matrix plus three-point `0.995` cutoff oracle. macOS remains under FLO-008; new families get separate scope. |
| [FLO-010](FLO-010-v080-stroke-broader-differentials.md) | Bounded 0.8.0 path-stroke output coverage | The 24-case exact-release hairpin matrix spans four positive widths, three joins, cleanup on/off, and complete ordered output geometry; focused suite passes 25/25. Zero/negative width behavior remains under FLO-001. |
| [FLO-013](FLO-013-versioned-curve-section-assertions.md) | CurveSection assertion gaps across 0.3.1 and 0.8.0 | Exact source tuples and nested subsection samples added; 8 focused tests and all 1,745 project tests pass. |
| [FLO-012](FLO-012-crate-wide-api-test-reconciliation.md) | Two-baseline API call-shape and assertion-coverage reconciliation | All specifically listed test and adapter follow-ups now have C# evidence; stale audit claims are reconciled. This closes the audit follow-up only, not overall behavioral parity. |

## Counting rules

Count one issue note for each FLO-* entry in the open and resolved lists, starting with FLO-001. Report the total documented-note count separately from the number of open follow-ups. Coverage gaps and environment gaps are explicit work items, not confirmed defects. Keep resolved entries in the register with their final status so the count history is auditable.
## Screened out during Phase 1

These observations were reviewed and are not counted as later issues:

- **0.3.1 debug SVG with an empty graph:** Rust `Bounds::empty()` uses origin for both extrema; the C# formatter initializes both extrema to origin. Both compute the same zero-width scale path. The audit notes that these bounds are not validated, but the source review found no distinct target behavior to fix. No output-level regression is claimed.
- **0.3.1 walking/distortion API:** those functions are absent from the pinned 0.3.1 public surface. Existing C# versions remain supplemental, so there is no 0.3.1 parity issue to fix.
- **Path-ray documentation discrepancy:** the pinned implementation calls the finite curve-line routine despite broader prose documentation, and the C# port preserves that observed behavior. This is recorded source behavior, not a target defect.

## Audit crosswalk

The initial sweep of explicit open statements maps as follows:

| Audit source | Phase 1 disposition |
| --- | --- |
| `API_AUDIT_V080_BEZIER_ROOTS.md`; `API_AUDIT_V080_NEAREST_POINT.md` | [FLO-002](FLO-002-v080-high-degree-roots.md) |
| `API_AUDIT_V031_GRAPH_PATH_MERGE_DISTRIBUTION.md`; `API_AUDIT_V031_GRAPH_PATH_RANDOMIZED.md`; `API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md`; `API_AUDIT_V080_GRAPH_PATH_AFFINE_SCALE.md`; `API_AUDIT_V080_GRAPH_PATH_RANDOMIZED.md`; GraphPath section of `API_DIFFERENCES.md` | [FLO-003](FLO-003-graphpath-residual-matrices.md); macOS portion also [FLO-008](FLO-008-macos-native-parity.md) |
| `API_AUDIT_V080_CONCAVE_SEEDS.md`; `API_AUDIT_V080_PATH_FOUNDATION.md` | [FLO-004](FLO-004-v080-concave-fill-boundaries.md), [FLO-011](FLO-011-v080-path-foundation-adversarial.md) |
| `API_AUDIT_V031_CURVE_SOLVING.md`; `API_AUDIT_V031_CURVE_CHARACTERISTICS.md`; remaining-audit section of `API_DIFFERENCES.md` | [FLO-005](FLO-005-curve-solver-stress.md), [FLO-006](FLO-006-v031-classifier-stress.md) |
| `API_AUDIT_V031_OFFSET.md`; `API_AUDIT_V080_OFFSET.md` | [FLO-007](FLO-007-pathological-offsets.md); macOS portion also FLO-008 |
| `API_AUDIT_V031_GRAPH_PATH_AFFINE_SCALE.md`; curve solve/fit/offset and GraphPath audit notes that name macOS as unvalidated | [FLO-008](FLO-008-macos-native-parity.md) |
| `API_AUDIT_V031_CURVE_FITTING.md`; `API_AUDIT_V080_CURVE_FITTING.md`; path-stroking section of `API_DIFFERENCES.md` | [FLO-009](FLO-009-curve-fitting-difficult-cases.md), [FLO-010](FLO-010-v080-stroke-broader-differentials.md) |
| `API_AUDIT_V031_CURVE_CLIP_TEST_CROSSWALK.md`; `API_AUDIT_V080_CURVE_CLIP_TEST_CROSSWALK.md` | Direct static-solver endpoint assertions at `t=1` map to [FLO-005](FLO-005-curve-solver-stress.md); wider solver distributions are also tracked there |
| `API_AUDIT_V031_CURVE_SECTION.md`; `API_AUDIT_V080_CURVE_CORE.md` section-test maps | The three versioned CurveSection assertion gaps map to [FLO-013](FLO-013-versioned-curve-section-assertions.md); the crate-wide declaration/assertion reconciliation is complete under resolved [FLO-012](FLO-012-crate-wide-api-test-reconciliation.md) |
| `API_AUDIT_V031_LINE_API.md`; `API_AUDIT_V080_LINE_RAY.md` | Tuple-line coefficient adapter call shapes are directly exercised in both versions; the former FLO-012 follow-up is resolved |
| `API_AUDIT_V031_OVERLAPS.md`; `API_AUDIT_V080_OVERLAPS.md` | Ten 0.3.1 and 22 0.8.0 source tests are mapped; no additional overlap issue was found. Residual GraphPath matrices remain under [FLO-003](FLO-003-graphpath-residual-matrices.md) |
| API_AUDIT_V080_VECTORIZE.md | 0.8.0 vectorization API and 92 active tests crosswalked; no distinct follow-up issue identified |
| API_AUDIT_V031_GRAPH_PATH.md | 0.3.1 GraphPath public declarations mapped; no missing named symbol found; broader behavior remains in FLO-003 |
| API_AUDIT_V031_GRAPH_PATH_TEST_CROSSWALK.md | 0.3.1 GraphPath source file: 46 active tests mapped; no distinct issue; broader FLO-003 remains open |
| API_AUDIT_V031_GRAPH_RAY_COLLISIONS.md | 0.3.1 rays.rs: 22 active tests crosswalked to ray suites; no distinct issue; broad ray matrices remain in FLO-003 |
| API_AUDIT_V031_PATH_INTERSECTION.md | 0.3.1 intersection.rs: all four active tests mapped; no distinct gap found |
| API_AUDIT_V031_PATH_FOUNDATION.md | 0.3.1 path, conversion, and winding tests mapped; no distinct gap found |
| API_AUDIT_V031_PATH_BOUNDS.md | 0.3.1 exact and fast path-bounds tests mapped; no distinct gap found |
| API_AUDIT_V080_PATH_INTERSECTION.md; API_AUDIT_V080_PATH_BOUNDS.md | 0.8.0 `intersection.rs` (4 active tests) and `bounds.rs` (2 active tests) mapped by assertion intent; no distinct gap found |
| API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md | 0.8.0 cut (4), add (31), intersection (10 active, 1 ignored), subtraction (27), chain-add (14), and complicated-path (6) tests have function-level crosswalks; no distinct gap found |
| API_AUDIT_V080_PATH_FOUNDATION.md | 0.8.0 foundation: six active library tests crosswalked; 11 harness self-tests classified; one test-only permutation mapped; adversarial inputs remain in FLO-011 |
| API_AUDIT_V080_GRAPH_PATH_TEST_CROSSWALK.md | 0.8.0 GraphPath source file: 51 active tests mapped; no distinct issue; broader FLO-003 remains open |
| `API_AUDIT_V080_PATH_STROKING.md` | [FLO-001](FLO-001-v080-stroke-zero-width.md) for zero/negative widths; FLO-010 for bounded positive-width breadth |

The source/API mapping is recorded in the completed Phase 1 inventory. FLO-012 was the Phase 2 follow-up for reconciling declaration and assertion call shapes; its specifically named gaps have since been closed, while broader behavioral and platform work remains in other open notes.

## Phase 1 checkpoint — 2026-12-10

Recent exact-source crosswalks added the characteristics integration tests (three per baseline), coordinate tests (seven in 0.3.1 and nine in 0.8.0), the nine 0.8.0 sweep tests, seven bounds tests per baseline, line-coefficient tests (eight in 0.3.1 and 17 in 0.8.0), line-intersection tests (11 in 0.3.1 and 13 in 0.8.0), overlap tests (10 in 0.3.1 and 22 in 0.8.0), and 47 0.8.0 rasterization tests. The declared path SVG helper is classified as zero-test support; the Rust README version smoke test is classified as package metadata rather than library behavior.

At this Phase 1 checkpoint, the source-tree comparison linked all 40 exact-tag 0.3.1 and all 67 source-commit 0.8.0 Rust integration-test files to a focused audit or explicit harness/support disposition. Assertion-level reconciliation was still open then; the specifically recorded FLO-012 follow-ups were later closed in Phase 2.

Bounded coverage follow-ups now recorded under FLO-006/FLO-012 include the 0.3.1 integration loop input, 0.8.0 unit-vector-at-zero and double self-sweep inputs, tuple-bounds containment/overlap call shapes, and tuple-line unnormalized-coefficient adapters. These findings do not establish runtime mismatches. The rough Phase 1 estimate is about 98%; the public declaration/signature and assertion-level audit is still in progress. The issue-note count remains 13; no new issue file was added.

At this Phase 1 checkpoint, the latest targeted sweep assigned two exact 0.3.1 `PathAddChain` gaps to FLO-003 and linked CurveSection assertions to FLO-013, solver endpoint assertions to FLO-005, and tuple-line adapter gaps to FLO-012. Those named FLO-005, FLO-012, and FLO-013 follow-ups have since closed; FLO-003 remains open for broader GraphPath distributions. This reconciliation added no issue note.

## Phase 1 checkpoint — 2026-12-10 (continued)

The exact-source inline unit-test name scan found 58 `#[test]` attributes in 0.3.1 `src/` and 77 in 0.8.0 `src/`; the remaining names are grouped under their focused assertion-family crosswalks. FLO-012 now records the private GraphPath and ray helper limitations, the 18 fat-line helper assertions per baseline, and the 0.8.0 marching-parabola private-test mappings. The issue register was reviewed for Phase 2 acceptance criteria: all 13 entries remain individually documented, while FLO-001 still requires bounded Rust termination/output evidence and FLO-008 still requires a native macOS runner. These open items remain distinct; the estimate is not a claim of parity completion. No new issue ID was added.

At this Phase 1 checkpoint, the 0.8.0 `Coord2` and `Coord3` audit found their Rust float/double tuple conversions lacked direct tests, and recorded those call shapes under FLO-012. The call-shape reconciliation has since been completed. `Coord3` and the `Coord2` tuple conversions are not upstream 0.3.1 APIs. Issue count remains 13.

An independent final delta pass over both pinned public API inventories found no new uncovered export or untracked call-shape gap; all focused audit links resolve. The assertion-level pass found one additional 0.3.1 `CurveSection` tuple assertion gap, now grouped with the two 0.8.0 cases under FLO-013. The Phase 1 estimate remains about 98%, with 13 issue notes; assertion-level source-test reconciliation is still open.

## Phase 1 checkpoint — 2026-12-11

The Windows/MSVC rerun against the exact 0.8.0 source commit passed 686 active Rust tests and seven doctests; one upstream integration test is marked ignored. The run used offline-compatible dependency resolution because this source commit has no checked-in lockfile, and it did not modify the upstream checkout. The 27 active functions in `tests/bezier/intersection.rs` are now crosswalked in `API_AUDIT_V080_LINE_RAY.md`. The full declaration/assertion audit remains open; the rough estimate is still about 98%, and the issue-note count remains 13.

The same Phase 1 pass now crosswalks all 20 active functions in source-commit 0.8.0 `tests/bezier/offset.rs` to exact C# fixtures, including all 13 source max-error cases and the active LMS and subdivision assertions. It also crosswalks all 33 active circular distance-field tests and all 14 scaled distance-field tests. The circular-field module surfaced three bounded assertion gaps under FLO-012 (radius-300 center distance, one radius-32 fractional-offset raster input, and several direct expected-width assertions); no runtime mismatch or new issue ID was found. The scaled half-circle sampled assertion now matches Rust's strict one-sided upper bound. The 17 coefficient-test inventory rows now link to their detailed assertion crosswalk as well. The inventory's empty active audit pointers now total 69 for 0.3.1 and 216 for 0.8.0; these are navigation-work counts, not counts of proven coverage gaps. Phase 1 remains roughly 98% complete with 13 issue notes.


`src/bezier/intersection/fat_line.rs` now has inventory links for all 18 active private-helper tests in each baseline. The exact source tests have matching assertion intent; one shared C# clipping engine backs identical versioned wrappers, and direct supplemental API tests exercise both versions. This closes 18 previously blank navigation pointers per baseline (active blank pointers now 51 for 0.3.1 and 198 for 0.8.0); these counts are navigation work, not proven coverage gaps. No new issue note was added; Phase 1 remains roughly 98% complete with 13 issue notes.


Completed inventory crosswalk: all 40 active source-commit 0.8.0 `tests/bezier/curve_intersection_clip_tests.rs` rows now link to [the grouped curve-clip crosswalk](../API_AUDIT_V080_CURVE_CLIP_TEST_CROSSWALK.md). Fourteen previously blank inventory links were filled. The two `solve_for_end` endpoint assertions remain a bounded test gap tracked under FLO-005; no additional unmatched active assertion or confirmed runtime mismatch was found. Active blank inventory pointers are now 51 for 0.3.1 and 184 for 0.8.0; those are navigation counts, not proven coverage-gap counts. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed source-test slice: all 13 active source-commit 0.8.0 `tests/line/intersection.rs` tests now have a grouped assertion crosswalk in [the line and ray audit](../API_AUDIT_V080_LINE_RAY.md). The audit records two exact-input coverage deltas (origin-crossing interior segments and normal-bound ordering for a full horizontal clip) under FLO-012; existing nearby C# cases and Rust-oracle behavior do not prove those exact inputs, and no runtime mismatch is asserted. The active blank inventory pointers are now 51 for 0.3.1 and 171 for 0.8.0. Those remain navigation counts, not proven coverage-gap counts. Phase 1 stays roughly 98% complete with 13 issue notes.


Completed inventory link slice: all 22 active source-commit 0.8.0 `tests/bezier/overlaps_tests.rs` rows now have crosswalk pointers across [the overlap API audit](../API_AUDIT_V080_OVERLAPS.md) and [the curve-clip audit](../API_AUDIT_V080_CURVE_CLIP_TEST_CROSSWALK.md). This pass filled 11 previously blank navigation links; the crosswalk already records the versioned C# counterparts and no new distinct issue was identified. Active blank pointers are now 51 for 0.3.1 and 160 for 0.8.0. Issue notes remain at 13 and Phase 1 remains roughly 98%.


Completed source-test disposition: all 11 active tests in source-commit 0.8.0 `tests/bezier/path/checks.rs` now link to the [path-foundation audit](../API_AUDIT_V080_PATH_FOUNDATION.md). The file tests Rust test-harness-only private path assertion helpers, so these checks are not library behavior or porting APIs. No new issue was identified. Active blank inventory pointers are now 51 for 0.3.1 and 149 for 0.8.0; these are navigation counts, not missing API counts. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed source-test inventory link: all 11 active source-commit 0.8.0 `brush_stroke_tests.rs` rows now link to the grouped [vectorization audit](../API_AUDIT_V080_VECTORIZE.md). The audit maps counter inputs, curve/path sampling, bitmap consistency, and scaled path-brush contour assertions to C# test families; it identifies no unmatched active assertion in this module. Active blank inventory pointers are now 51 for 0.3.1 and 138 for 0.8.0. Issue notes remain 13; Phase 1 remains roughly 98% complete.


Completed source-test crosswalk: all 10 active source-commit 0.8.0 `tests/line/nearest.rs` functions now link to the exact rows in [the line and ray audit](../API_AUDIT_V080_LINE_RAY.md). The audit records where C# uses direct expected projections and parameters instead of repeating every Rust brute-force helper comparison; no distinct public behavior case was left unmapped. Active blank inventory pointers are now 51 for 0.3.1 and 128 for 0.8.0. No new issue ID was added; Phase 1 remains roughly 98% complete with 13 issue notes.


Completed inventory link slice: all nine active source-commit 0.8.0 `tests/sweep.rs` tests now link to their detailed disposition under [FLO-012](FLO-012-crate-wide-api-test-reconciliation.md). Eight map to C# sweep cases and the three-box self-overlap count remains a bounded direct-input gap already recorded there; this pass adds no new issue ID. Active blank inventory pointers are now 51 for 0.3.1 and 119 for 0.8.0. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed inventory link slice: all 28 active exact-tag 0.3.1 `tests/bezier/curve_intersection_clip.rs` rows now link to the existing [curve-clipping crosswalk](../API_AUDIT_V031_CURVE_CLIP_TEST_CROSSWALK.md). This pass filled 11 blank row links; the direct solver endpoint gap remains tracked under FLO-005, and no new issue ID was added. Active blank pointers are now 40 for 0.3.1 and 119 for 0.8.0. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed inventory-link slice: all 10 active source-commit 0.8.0 `daub_brush_distance_field_tests.rs` functions now point to the grouped [vectorization audit](../API_AUDIT_V080_VECTORIZE.md). The audit maps overlapping signed-distance circles, sampling and tracing, the 300-daub topology case, intercept ordering/scans, and fractional-position brush construction to C# test families; no active assertion gap was identified in this module. Active blank pointers are now 40 for 0.3.1 and 110 for 0.8.0. Issue count remains 13 and Phase 1 remains roughly 98% complete.


Completed inventory-link slice: all 11 active source-commit 0.8.0 `path_distance_field_tests.rs` rows now link to the exact grouped entry in the [rasterization audit](../API_AUDIT_V080_RASTERIZATION.md), alongside existing focused links. The crosswalk maps signed radial samples, near-boundary checks, circle tracing with and without a distance field, and chisel contour/path behavior; no unmatched active assertion was identified. Active blank pointers are now 40 for 0.3.1 and 103 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed source-test link slice: all seven exact-tag 0.3.1 and all seven source-commit 0.8.0 `tests/bounds.rs` functions now link to their shared source-test disposition under FLO-012. This fills 12 previously blank pointers. The separate 0.8.0 tuple-bounds adapter call-shape gaps remain documented as such; no new issue ID was added. Active blank pointers are now 34 for 0.3.1 and 97 for 0.8.0; Phase 1 remains roughly 98% complete with 13 issue notes.


Completed source-test crosswalk: all six active source-commit 0.8.0 `tests/line/angle.rs` functions now link to their direct disposition in [the line and ray audit](../API_AUDIT_V080_LINE_RAY.md). It records a bounded FLO-012 coverage gap: the four cardinal `Angle()` outputs and both diagonal `AngleTo` orientations lack direct source-shaped C# assertions; the existing custom-line test checks only one axis-aligned 3π/2 case. This does not establish a runtime mismatch or missing API. Active blank pointers are now 34 for 0.3.1 and 91 for 0.8.0. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed source-test crosswalk: all nine active source-commit 0.8.0 `tests/bezier/walk.rs` rows now link to exact rows in the [curve-walking audit](../API_AUDIT_V080_CURVE_WALKING_DISTORTION.md). The missing Rust `varying_walk_1` total-length error assertion is recorded as bounded test coverage under FLO-012; the other eight cases map to their exact C# source fixtures and assertion families. No behavior mismatch is claimed. Active blank pointers are now 34 for 0.3.1 and 83 for 0.8.0. Issue notes remain 13 and Phase 1 remains roughly 98% complete.


Completed inline-test inventory disposition: all seven private `src/bezier/path/ray.rs` tests per baseline now link to the [FLO-012 ray-helper crosswalk](FLO-012-crate-wide-api-test-reconciliation.md). The raw/filtered convex and concave cases plus the four-hit interior case map by emitted public result; intermediate private-pipeline assertions are explicitly limited as internal-helper QA. This pass filled 11 pointers across the two baselines and found no new public behavior issue. Active blank pointers are now 30 for 0.3.1 and 84 for 0.8.0. Issue count remains 13 and Phase 1 remains roughly 98% complete.


Completed inventory link slice: all 22 active source-commit 0.8.0 `tests/bezier/path/rays.rs` functions now link to the exact grouped mappings in the [graph-ray collision audit](../API_AUDIT_V080_GRAPH_RAY_COLLISIONS.md). This pass filled six blank row pointers; the existing audit reports no unmatched active assertion or new behavior issue in this module. Active blank pointers are now 30 for 0.3.1 and 70 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed inventory-link slice: all 14 active source-commit 0.8.0 `marching_squares_tests.rs` rows now point to the grouped [vectorization crosswalk](../API_AUDIT_V080_VECTORIZE.md), with one existing detailed path-contour link retained. The audit maps loop topology, filled and perimeter variants, and circle/chisel edge and path tracing to C# test families; no unmatched active assertion was identified for this module. Active blank pointers are now 30 for 0.3.1 and 64 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed inventory-link slice: all 51 active source-commit 0.8.0 `graph_path_tests.rs` functions now have crosswalk pointers. The four remaining tiny-ray cases link to their grouped C# mappings for ordered hits, nearby offsets, endpoints, zigzag, and long-path behavior. The graph-path audit identifies no distinct confirmed mismatch in this file-level sweep; broader FLO-003 and crate-wide FLO-012 review remain open. Active blank pointers are now 30 for 0.3.1 and 60 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed inline-test inventory links: all six private `src/bezier/path/graph_path/test.rs` helper tests in each baseline now link to their shared assertion disposition under FLO-012. The helper ray parity, post-self-collision rectangle, and gap checks map to versioned C# public-result tests; private intermediate behavior remains a bounded internal-helper QA limitation. This fills 12 pointers without adding a new issue ID. Active blank pointers are now 24 for 0.3.1 and 54 for 0.8.0. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed inventory-link slice: all 12 active source-commit 0.8.0 `ray_cast_contour_tests.rs` functions now link to the grouped [rasterization audit](../API_AUDIT_V080_RASTERIZATION.md), alongside existing vectorization links. The audit maps zero/teeny circles, radius/offset families, non-grid-aligned contours, sweep cases, and circle-path tracing to C# tests. It identifies no unmatched active assertion in this source module. Active blank pointers are now 24 for 0.3.1 and 49 for 0.8.0. Issue notes remain 13 and Phase 1 remains roughly 98% complete.


Completed source-test link slice: all 46 active exact-tag 0.3.1 `graph_path.rs` integration tests now have inventory pointers to the focused [GraphPath crosswalk](../API_AUDIT_V031_GRAPH_PATH_TEST_CROSSWALK.md). This filled the four remaining tiny-ray row links; the audit finds corresponding C# families and no distinct confirmed mismatch in this source file. Broader FLO-003 and FLO-012 review remain open. Active blank pointers are now 20 for 0.3.1 and 49 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed inventory-link slice: all nine active source-commit 0.8.0 `marching_parabolas_tests.rs` rows now link to their grouped source-to-C# map in the [rasterization audit](../API_AUDIT_V080_RASTERIZATION.md). The crosswalk covers analytic circle/rectangle distance samples, thin intercepts, and circle/chisel contours and paths; no unmatched active assertion was identified in this module. Active blank pointers are now 20 for 0.3.1 and 45 for 0.8.0. Issue count remains 13; Phase 1 remains roughly 98% complete.


Completed inventory-link slice: all 27 active source-commit 0.8.0 `arithmetic_sub.rs` tests now point to the exact grouped assertion rows in the [GraphPath arithmetic audit](../API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). This filled four remaining source-row pointers; the audit already maps the same circle-winding and rectangle-winding matrices to C# coverage and no new issue was identified. Active blank pointers are now 20 for 0.3.1 and 41 for 0.8.0. Phase 1 remains roughly 98% complete with 13 issue notes.


Completed private-test disposition: all six active 0.8.0 inline tests in private `src/bezier/rasterize/marching_parabolas.rs` now link to the [rasterization audit](../API_AUDIT_V080_RASTERIZATION.md). The note classifies them as implementation-helper tests rather than public Rust exports and maps their parabola intersection and lower-envelope behavior to supplemental C# helpers. No new public parity issue was identified. Active blank pointers are now 20 for 0.3.1 and 37 for 0.8.0; Phase 1 remains roughly 98% complete with 13 issue notes.

## Phase 2 checkpoint — 2026-12-11

FLO-003's two exact 0.3.1 `PathAddChain` ordered-output gaps are now covered for overlapping circles and rectangles. The exact release generator was built from a disposable archive of tag `fccd933942532562557be2a61a706ebc0a1f1888` (roots 0.0.6); both focused C# checks and all 1,752 Windows tests pass. The rectangle release oracle and affine successor mapping have not been independently regenerated natively on Linux; broader GraphPath distributions remain open. The issue-note count is unchanged at 13 (3 resolved, 10 open).
A 20-case 0.3.1 curved transition matrix now includes exact-release fixtures for reversing either or both cubic traversals on the mid-crossing input, separate from reversing operand order. All 20 C# cases pass on Windows. The three new oracle fixtures are Windows source outputs; native Linux Rust reruns remain pending. FLO-003 stays open for broader distributions and geometries; issue count remains 13 (3 resolved, 10 open).

FLO-004's opposing-notch neck scale sweep now covers five widths from `5e-3` to `5e-11`, with seven seed positions at each width. The exact 0.8.0 Windows/MSVC oracle records 35 cases, 63 paths, 297 ordered cubics, and 280 contour queries; its output regenerates byte-for-byte, and all nine tests in `ConcaveFillSeedMatrixV080Tests` pass. Linux Rust output remains unverified for this matrix. Phase 1 is closed; the register still has 13 notes, now 5 resolved and 8 open.

FLO-003 now has paired mixed-shape permutation matrices for both baselines: two circles and two rectangles in all 24 insertion orders. Each C# version matches its own Windows/MSVC Rust fixture. The source versions differ in point/edge counts for 14 orders, so they remain separately tested. Linux Rust output is unverified; FLO-003 remains open for broader path geometries and sequences.

FLO-009 now includes a 257-point profile clustered around its interior midpoint. Exact Windows Rust outputs contain 95 curves for 0.3.1 and 73 for 0.8.0; both versioned C# fitters match their own ordered outputs. Input and oracle fixtures regenerate byte-for-byte. Linux Rust output remains unverified.

At the earlier FLO-007 probe checkpoint, exact 0.3.1 non-finite-control cases were compared in isolated processes: Rust exited with stack-overflow status on the two NaN-control inputs; the C# port exceeded a 15-second watchdog on one and three seconds on the other. Both versions exceeded three seconds on the two infinity cases. A later C#-only safe-normalization policy now throws before subdivision for non-finite 0.3.1 curve coordinates; it deliberately does not reproduce Rust's process-level terminal behavior.

FLO-007 now also pins a finite double-inflection offset case in both directions for each version. The 0.3.1 legacy offset emits 2 segments forward and 3 reversed, including a repeated tail; 0.8.0 scaling emits 7 segments in both directions. Each C# target matches its version-specific Windows Rust fixture.

The loop-feature case is also pinned in both directions: 0.3.1 emits 6/7 segments and 0.8.0 scaling emits 25/28. Both C# versions match their own Windows source outputs.

Latest integrated checkpoint: FLO-007 pins exact single-inflection predecessor/equality/successor behavior at both cutoffs for 0.3.1 and 0.8.0, plus paired double-inflection matrices straddling both cutoffs through 0.3.1 offset and 0.8.0 offset/scaling. Tiny-scale matrices now compare both baselines on repeated-cusp and asymmetric curves through the minimum positive binary64 value. The 0.8.0 NaN-control onset is shape-dependent (5e-163 for the repeated cusp, 1e-162 for the asymmetric curve); 0.3.1 remains finite but collapses repeated-cusp controls at smaller scales. All 26 C# baseline/scale outputs match their exact Windows Rust fixtures, which regenerate byte-for-byte. The near-overflow translated arch also pins the 0.8.0 one all-NaN cubic; Rust and C# 0.3.1 both exceed a four-second process watchdog on the same finite input. FLO-004 also adds a three-lobe asymmetric boundary with 15 seed positions, exact-reflex empty results, and a full ordered-curve/contour oracle; its 485-row Windows Rust fixture regenerates exactly and the focused C# test passes. The full Windows .NET 8 Release suite passes 1,912/1,912 on `phase2/flo007-nonfinite-fastfail`. The FLO-007 fixed finite checklist is complete, including the native Linux 0.8.0 random and ratio-threshold oracles. Phase 1 remains complete (100%); the issue register remains 13 notes, with 6 open and 7 resolved. Native macOS is tracked separately under FLO-008.


FLO-009 now adds a 257-point semicubical cusp profile sampled with adjacent step lengths ranging from 3.73e-7 to 5.54, about a 14.9-million-to-one ratio. Exact Windows/MSVC Rust 1.100.1 results contain 7 curves at 0.3.1 and 13 at 0.8.0; both versioned C# fitters match every ordered endpoint and control against their own baseline. Inputs and outputs regenerate exactly, and the full Windows .NET 8 Release suite passes 1,873/1,873. This is a bounded profile, not a general error guarantee; Linux/macOS Rust output remains unverified. The issue register remains 13 notes, with 7 open and 6 resolved.


FLO-003 now adds an exact 0.8.0 three-way concurrent-cubic collision matrix. Three curved paths share an interior crossing at ``t=0.5; source graph sizes are 12 points/12 edges for five insertion orders and 13/12 for the sixth. The full ordered C# differential passes across all six orders. Native Linux/macOS output remains unverified. No mismatch was found; the issue register remains 13 notes, 7 open and 6 resolved.


FLO-003 now has paired exact-baseline three-way concurrent-cubic matrices for 0.3.1 and 0.8.0. Both versioned C# tests match all six insertion orders and complete ordered graph states. The Rust source graphs have 12 points/12 edges in every 0.3.1 order, while 0.8.0 has 13 points/12 edges for order (1,2,0) and 12/12 otherwise. Both fixtures regenerate byte-for-byte; no C# mismatch was found. Native Linux/macOS output remains unverified. Issue count stays 13, with 7 open and 6 resolved.


FLO-003 now includes a paired nine-offset three-way near-concurrent cubic sweep for both baselines: 54 geometries/order combinations each, all six insertion orders per offset, with full graph state compared. Both C# matrices pass and both Rust fixtures regenerate byte-for-byte. Rust 0.3.1 and 0.8.0 point/edge counts differ on 38 of the same 54 inputs; no within-version mismatch was found. Native Linux/macOS oracle output remains unverified. Issue count stays 13, with 7 open and 6 resolved.


Cross-host checkpoint: native Linux Rust 1.100.1 outputs now back the near-concurrent GraphPath sweep, 0.3.1 three-circle permutations, both mixed circle/rectangle matrices, 0.8.0 four/five-circle matrices, and three 0.8.0 concave-fill seed matrices. Host-specific selectors compare C# against the matching Rust output. The complete Windows and Linux .NET 8 Release suites both pass 1,877/1,877. These results resolve 13 Linux suite failures caused by missing Linux fixtures or Windows-only floating-point expectations; no new same-host C# mismatch remains in those tests. Native macOS remains unverified. The issue register remains 13 notes, with 7 open and 6 resolved.

FLO-007 Phase 2 update: native Linux Rust reproduces the finite extreme-width fixture exactly across all six output rows. C# now bounds the adaptive +1.7e308 case with an explicit InvalidOperationException from both concrete and generic subdivision APIs; both full .NET 8 suites pass 1,910/1,910. Rust still has no bounded adaptive result, so this is a documented safety-policy deviation. Phase 1 remains 100% complete, with 13 issue notes, 7 open and 6 resolved.

FLO-007 completed its fixed finite acceptance checklist on 2026-12-11. The last gate passed: native Linux Rust 1.100.1 matched all 3,689 rows from the 0.8.0 random offset matrix and all 13 rows from the above/equal/below `0.995` scaling cutoff oracle against Windows after newline normalization. The full Windows .NET 8 Release suite passes 1,912/1,912. FLO-007 is resolved within its documented scope; native macOS and any newly identified finite families remain separate work. Phase 1 remains complete (100%); the issue register remains 13 notes, with 6 open and 7 resolved.

## Phase 2 checkpoint — 2026-12-12

FLO-009 adds two exact 0.8.0 `fit_curve_loop` differentials for 257-sample closed figure-eights: one crossing lies at the repeated seam coordinate, and in the other both crossings are interior samples away from the seam. Windows/MSVC and Linux Rust 1.100.1 return ten ordered cubics per profile; C# matches all curve coordinates using host-specific fixtures. The full Windows and Linux .NET 8 Release suites pass 1,918/1,918. These add independent behavioral cases, without identifying a mismatch or changing the issue inventory: 13 notes, 6 open and 7 resolved. FLO-001 also adds three sampled lower subnormal-scale zero-width arch fixtures that match Rust on Windows/Linux; ordinary-scale terminal behavior remains unresolved. Overall parity remains roughly estimated at 88%; native macOS and broader audit work remain open.



FLO-003 paired reversed-matrix checkpoint: both 0.3.1 and 0.8.0 now have native Linux Rust 1.100.1 output for the same 240 irregular six-cubic operand-reversal cases. All 10,770 rows per matrix preserve graph structure and successor maps; coordinate deltas from Windows stay below `4.27e-14`. The focused C# matrices pass on both hosts. Broader GraphPath distributions, operation sequences, and macOS remain open.

### GraphPath concurrent-cubic checkpoint — 2026-12-12

Both 0.3.1 and 0.8.0 now have exact Rust fixtures for four concurrent interior cubics in all 24 insertion orders; both C# matrices pass. The fix preserves the GraphPath version-specific edge-bound cache behavior and uses the `roots` 0.0.8 `2 * FRAC_PI_3` value for endpoint-sensitive cubic solving, while preserving 0.3.1 intersection semantics. A focused regression pins the formerly divergent 0.8.0 endpoint fallback. The full Windows .NET test suite passes 1,924/1,924. This resolves the bounded case without closing broader FLO-003 GraphPath coverage. The issue register remains 13 notes, 6 open and 7 resolved; rough overall parity estimate moves from about 88% to about 89%.

### Reversed curve-fit chirp checkpoint — 2026-12-12

FLO-009 now includes reverse traversal of its 257-sample increasing-frequency chirp. The exact 0.3.1 and 0.8.0 Rust Release outputs contain 88 and 89 curves, respectively; Windows and native Linux outputs are byte-identical within each baseline. Host-specific C# tests compare every ordered cubic and pass 2/2 on both hosts. The complete Windows and Linux .NET 8 Release suites pass 1,926/1,926. This adds bounded evidence but leaves wider fitting coverage and macOS validation open. The issue register remains 13 notes, with 6 open and 7 resolved; rough overall parity estimate moves from about 89% to about 90%.

### Five-way GraphPath concurrency checkpoint — 2026-12-12

FLO-003 now includes five concurrent cubics in all 120 insertion orders for each exact baseline. Both C# full-graph matrices pass on Windows and Linux. Rust 0.3.1 output stays structurally identical across hosts; 0.8.0 shows host-specific edge order and successor references for one insertion order, so the platform fixtures remain separate. This broadens GraphPath evidence without closing arbitrary distributions or macOS validation. The issue register remains 13 notes, with 6 open and 7 resolved; rough overall parity estimate moves from about 90% to about 91%.

### Winding spiral concave-fill checkpoint — 2026-12-12

FLO-004 now has a 14-seed winding spiral corridor matrix against the exact 0.8.0 Rust Release oracle. The Windows and Linux fixtures have the same topology and contour outcomes; four coordinate fields differ by at most `3.56e-14`. Both full .NET Release suites pass 1,929/1,929. This adds bounded coverage for another boundary shape; irregular fill geometry and macOS checks remain open. The issue register remains 13 notes, with 6 open and 7 resolved; rough overall parity estimate moves from about 91% to about 92%.

### Exhaustive closed-loop seam checkpoint — 2026-12-12

FLO-009 now pins all 256 unique seam positions for its 0.8.0 three-lobed loop profile on Windows, with 2,531 ordered fitted cubics. The focused C# differential passes and the Rust generator reproduces the fixture byte-for-byte. Native Linux output still covers only the prior 35 positions, so cross-host coverage of the added positions remains open. Issue count remains 13 notes, 6 open and 7 resolved; rough overall parity estimate moves from about 92% to about 92.5%.

### Exhaustive figure-eight seam checkpoint — 2026-12-12

FLO-009 now includes all 256 seam placements of the self-intersecting 0.8.0 figure-eight profile. The Windows Rust fixture contains 2,600 ordered cubics, and the focused C# differential passes; the generator reproduces the fixture byte-for-byte. Linux native output for this matrix is still missing, so its exhaustive C# test is explicitly skipped there. This adds one high-coverage loop shape while preserving the Linux gap. The register remains 13 issues, with 6 open and 7 resolved; rough overall parity estimate moves from about 92.5% to about 93%.

### Exact-maximum path checkpoint — 2026-12-12

FLO-011 now exercises three finite path inputs at the exact binary64 maximum, including a segment spanning opposite signs. The differential confirms source behavior with infinite controls, NaN exact-bound extrema, and infinite fast-bound extrema; C# matches the Rust fixture. The focused test passes and the complete Windows Release suite passes 1,931/1,931. Native Linux output for this boundary matrix remains open. The register remains 13 issues, with 6 open and 7 resolved; rough parity estimate moves from about 93% to about 93.5%.

Phase 2 checkpoint — 2026-12-12: the paired six-way concurrent-cubic matrix adds 720 exact-source permutations per baseline. The 0.3.1 C# matrix matches all 720; the 0.8.0 matrix matches 717 and records three excluded mismatches in FLO-014. The issue register now has 14 notes (7 open, 7 resolved). Phase 1 remains complete at 100%; the nonbinding overall parity estimate remains about 94% while the new GraphPath behavior cases and other bounded gaps remain open.

### Repeated interior loop sample checkpoint — 2026-12-12

FLO-009 now has four exact 0.8.0 cases for repeated samples inside a self-intersecting closed loop, including both crossings duplicated together. The 35 ordered fitted cubics match the Windows Rust fixture; the focused differential passes and the generator reproduces the CSV. Linux Rust output is still missing for this matrix. Issue count remains 13 notes, 6 open and 7 resolved; rough parity estimate moves from about 93.5% to about 94%.

### One-ULP loop-vertex checkpoint — 2026-12-12

FLO-009 now pins four one-ULP perturbations at one smooth point and the two figure-eight crossings; every case returns ten cubics and the C# differential matches. The exact Windows generator reproduces the fixture. Linux Rust output remains unavailable for these cases. Issue count stays 13 notes, 6 open and 7 resolved; rough parity estimate moves from about 94% to about 94.5%.

### Six-way GraphPath parity resolution — 2026-12-12

The shared fat-line convex-hull calculation now matches Rust's multiplication-by-one-third operation order. Cases 82, 90, and 617 are re-enabled, and both versioned six-way matrices pass all 720 insertion orders with full ordered-graph comparisons. The complete Windows .NET 8 Release suite passes 1,935/1,935. Phase 1 remains complete; the register has 14 issue notes (6 open, 8 resolved), and the nonbinding overall parity estimate moves from about 94.5% to about 95%. Wider distributions and native macOS validation remain open.

### Linux figure-eight differential checkpoint — 2026-12-12

FLO-009 now runs the exhaustive 0.8.0 figure-eight seam sweep, four repeated-sample variants, and four one-ULP variants on both Windows and Linux using host-specific Rust fixtures. All three focused tests pass on each host; the Linux Rust outputs preserve topology and curve counts while differing slightly in floating-point coordinates. The full Windows suite passes 1,938/1,938; Linux passes 1,936 with two existing platform-specific skips and no failures. The issue register remains 14 notes (6 open, 8 resolved): this adds cross-host evidence but does not close FLO-009. The rough overall parity estimate remains about 95%; broader loop families and native macOS validation remain open.

### Native Linux six-way GraphPath checkpoint — 2026-12-12

Generated Linux Rust 1.100.1 fixtures for all 720 six-cubic insertion orders in both baselines. The C# matrices pass all 720 cases against each host's own source output; full .NET 8 suites pass 1,938/1,938 on Windows and Linux. The 0.3.1 Windows/Linux graph structures are identical. The 0.8.0 source is host-sensitive: 14 orders change point/edge counts and six more change ordered graph records despite equal counts. Those source differences are retained in separate fixtures; no target mismatch was found within either host. The issue register remains 14 notes (6 open, 8 resolved), Phase 1 remains 100% complete, and the rough overall parity estimate remains about 95%. Broader GraphPath distributions and native macOS remain open.

### Four-circle Linux oracle rerun — 2026-12-12

The tracked 0.8.0 four-circle Rust generator reproduces the checked-in Linux fixture byte-for-byte from the published archive. All 24 host comparisons retain 28 points and 40 edges, while ordered edge records differ between Windows and Linux for every insertion order. C# uses host-specific Rust fixtures; no target mismatch was found. This corrects the earlier stale claim that the Linux oracle was unavailable. Broader GraphPath cases and native macOS remain open; issue count and rough parity estimate do not change.

### Linux 0.3.1 four-circle checkpoint — 2026-12-12

Generated both exact-tag Linux fixtures for the symmetric and irregular four-circle matrices. Each preserves the Windows ordered graph structure across all 24 insertion orders; coordinate deltas stay below `1e-13`. Both focused C# tests pass on Windows and Linux against the matching host fixtures. The issue register remains 14 notes (6 open, 8 resolved), and the rough overall parity estimate remains about 95%; broader GraphPath cases and native macOS remain open.

### Linux 0.3.1 five-circle checkpoint — 2026-12-12

The exact-tag 120-order five-irregular-circle matrix now has a native Linux Rust fixture. Its graph structure matches Windows for all orders, with only small coordinate differences (maximum `2.203e-13` across 30,893 fields). The C# differential passes against both host fixtures. Issue count remains 14 (6 open, 8 resolved); rough overall parity remains about 95%. Native macOS and wider GraphPath coverage remain open.

### Mixed-shape Linux fixtures confirmed — 2026-12-12

Both versioned circle/rectangle matrices pass on Windows and Linux using their host-specific Rust fixtures. The Rust source has host-dependent graph counts for 8 of 24 0.3.1 orders and 5 of 24 0.8.0 orders. No C# mismatch was found within either host. Issue count and rough parity estimate remain unchanged; broader GraphPath coverage and native macOS remain open.

### Linux endpoint-tangency oracle checkpoint - 2026-12-12

Both baseline generators produce byte-identical Windows and Linux outputs for all eight cubic/line endpoint-tangency orientations. Focused C# tests pass 2/2 on Windows and 2/2 on Linux. No mismatches found; native macOS and broader GraphPath cases remain open. Issue count stays 14 (6 open, 8 resolved), and the rough parity estimate remains about 95%.

### Linux 0.8.0 five-circle oracle checkpoint - 2026-12-12

The exact published 0.8.0 archive generator reproduces the checked-in Linux fixture byte-for-byte. All 120 cases preserve their Windows point/edge counts, but their ordered point-slot/edge records vary across hosts in every insertion order. Focused C# tests pass 1/1 on Windows and Linux against the corresponding Rust fixtures. Issue count stays 14 (6 open, 8 resolved); rough overall parity remains about 95%. Native macOS and broader GraphPath cases remain open.
### 0.3.1 curved-reversal Linux checkpoint - 2026-12-12

All three mid-crossing traversal-reversal outputs were regenerated from the exact tag and match their Windows fixtures after newline normalization. The focused C# theory passes 20/20 on both Windows and Linux. No issue-count change; rough parity remains about 95%. Broader GraphPath coverage and native macOS remain open.
### Three-way concurrent-cubic Linux oracle checkpoint - 2026-12-12

Both versioned six-order generators reproduce the checked-in Windows fixture data from their exact Rust baselines on Linux. Focused C# tests pass on both hosts, with no host-specific graph differences in these small matrices. Issue count stays 14 (6 open, 8 resolved); rough overall parity remains about 95%. Native macOS and broader GraphPath cases remain open.
### Near-concurrent cubic Linux oracle recheck - 2026-12-12

Both 54-case versioned Linux Rust outputs were regenerated from the exact 0.3.1 tag and published 0.8.0 archive; checksums match the pinned fixtures. The two focused C# tests use host-specific output and pass on Windows/Linux. Issue count remains 14 (6 open, 8 resolved); rough parity remains about 95%. Native macOS and broader GraphPath cases remain open.
### 0.3.1 common-overlap GraphPath Linux fixtures - 2026-12-12

Added exact-tag Linux source fixtures for all six insertion orders of the common-triple-overlap circle arrangement. Ordered graph structure matches Windows; only tiny coordinate deltas remain, all within `1.38e-14`. The focused test passes on Windows/Linux. Issue count remains 14 (6 open, 8 resolved), with rough overall parity about 95%.
### Full Windows/Linux Release checkpoint - 2026-12-12

After the latest host-specific fixture and test-gate updates, the full .NET 8 Release suite passes 1,938/1,938 on Windows and 1,938/1,938 on Linux, with no skips or failures. The issue register remains 14 notes (6 open, 8 resolved), Phase 1 remains complete, and rough overall flo_curves parity remains about 95%. Remaining work is broader behavior coverage and native macOS validation, including the separately documented zero-width stroke behavior.
### Full Linux three-lobed seam sweep - 2026-12-12

The 0.8.0 three-lobed loop now has Linux Rust output for all 256 seam positions. Windows/Linux preserve row structure and curve counts, but rotation 28 differs numerically by up to 0.7481, so the tests use separate fixtures. Full suite remains 1,938/1,938 on both hosts; issue register remains 14 notes (6 open, 8 resolved), rough parity about 95%.

### Linux neck-width sweep recheck - 2026-12-12

Reproduced the 63-case, nine-width opposing-notch neck oracle twice from the published 0.8.0 archive on Linux; both outputs match the pinned fixture SHA-256. Windows/Linux retain the same 504 contour-query results but differ in path topology at one near-ULP case, so the C# differential selects host-specific fixtures and passes on both. Issue count remains 14 notes (6 open, 8 resolved), and the rough overall parity estimate remains about 95%.

### Near-equal-hole Linux oracle - 2026-12-12

Added the regenerated Linux fixture for the 14-seed, 0.00001-gap hole matrix. The two host outputs match in row structure, graph counts/order, and 84 contour queries; twelve numeric fields differ by at most `2.84e-14`. The host-aware C# differential passes 14/14 on Windows and Linux. Issue count remains 14 notes (6 open, 8 resolved), and rough overall parity remains about 95%.

### Three-hole C-shape Linux oracle - 2026-12-12

Pinned a reproducible Linux fixture for the 23-seed, three-hole C-shape matrix. Both hosts match all 253 contour results and path/graph ordering; 448 numeric geometry fields differ by at most `4.12e-13`. The full ordered path/graph C# differential passes on Windows and Linux. Issue count remains 14 notes (6 open, 8 resolved); rough parity remains about 95%.

### Asymmetric three-circle 0.3.1 Linux recheck - 2026-12-12

Confirmed the six existing Linux fixtures against their manifest hashes and ran all six insertion orders on both Windows and Linux. Each host-specific C# differential passes; the test now explicitly skips unsupported platforms rather than assuming Linux fixtures apply to macOS. The register remains 14 notes (6 open, 8 resolved), with rough overall parity about 95%.

### Threshold-fit Linux oracle - 2026-12-12

Ran all eight fit tolerances for both exact baselines twice on network-disabled Linux Rust 1.100.1. Both outputs match the pinned Windows fixtures byte-for-byte (24 curves for 0.3.1 and 22 for 0.8.0); the focused C# tests now run on Windows/Linux and skip other hosts. Issue count remains 14 (6 open, 8 resolved), with rough overall parity about 95%.

### Increasing-frequency chirp Linux oracle - 2026-12-12

Regenerated both baseline chirp outputs twice in network-disabled Linux Rust 1.100.1. Each matches its existing Windows fixture byte-for-byte (95 curves for 0.3.1 and 92 for 0.8.0), and both focused C# tests pass on Windows/Linux. Issue count remains 14 notes (6 open, 8 resolved), with rough parity about 95%.

### Staircase corridor Linux oracle - 2026-12-12

Pinned the 13-seed Linux staircase fixture. The 410-row matrix preserves path/curve order and all 156 contour answers; 20 numeric fields differ from Windows by at most `2.27e-13`. Its focused C# differential passes on both hosts. Issue count remains 14 notes (6 open, 8 resolved), with rough parity about 95%.

### Current Windows Release suite - 2026-12-12

After restoring Windows test dependencies from the local NuGet cache, the Windows .NET 8 Release suite passes 1,939/1,939. An elevated, network-disabled Docker check reaches Linux Docker Engine 29.3.1; the full Linux Release suite also passes 1,939/1,939. After the host-specific reversed C-shape fixtures were added, the focused differential passes 1/1 on each host. Issue count remains 14 notes (6 open, 8 resolved), with rough parity about 95%.

### Cross-host fitter edge matrices — 2026-12-12

Pinned Linux Rust 1.100.1 outputs for the reversed near-cusp and cusp-between-samples profiles, plus the 28-scale underflow and six-profile subnormal matrices, against both exact flo_curves baselines. Their ordered curve outputs match Windows after LF normalization; the subnormal values match bit for bit. All eight affected C# tests pass on both hosts. Full .NET 8 Release suites pass 1,950/1,950 on Windows and Linux with no skips; the path-foundation subnormal matrix was enabled after its Linux oracle matched all 79 rows bit for bit. The register remains 14 notes (6 open, 8 resolved), Phase 1 is complete, and rough overall parity remains about 95%; native macOS and broader behavior coverage remain open.
