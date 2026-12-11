# FLO-003: residual GraphPath matrix coverage and audit reconciliation

**Triage:** bounded distribution and operation-specific coverage gaps; the aggregate arithmetic wording is reconciled, and no C# mismatch is established by the remaining open items.
**Phase:** Phase 1 candidate discovery.

## Baselines and current coverage

- 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6. Current merge coverage includes 215- and 230-path grids, a 1,286-path signed large-coordinate layout, 1,030 diagonal-band paths, accuracy/affine checks, and a 15-case curved-ray matrix.
- 0.8.0 published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with `roots` 0.0.8. Current pair coverage includes 48 rectangles, 48 circles, 240 irregular six-cubic pairs, and 24 affine transforms, alongside pinned collision and arithmetic cases.

## Gap

The 0.8.0 affine successor-link assertion gap is now closed: both Rust generators serialize each edge successor ordinal, both affine C# matrices check all mappings, and both host fixtures include the mapping. Exact-source Windows output and verified host-topology equality support the indices; native Linux Rust successor output was not independently rerun. The two focused affine tests and full Windows suite pass. Broader GraphPath distributions remain open; this does not establish traversal parity for all curve geometries.

The exact 0.3.1 `arithmetic_chain_add.rs` gaps for `add_two_overlapping_circles` and `rectangle_add` are now covered by `PathBooleanV031Tests.PathAddChainForOverlappingCirclesMatchesPinnedV031Output` and `PathAddChainForOverlappingRectanglesMatchesPinnedV031BoundaryOrder`. The circle chain oracle output matches the existing direct-add fixture on Windows; the rectangle test checks all eight ordered segments against its exact release chain output. The focused tests pass 2/2. No runtime mismatch was found.

The focused audits leave wider seeds and arrangements open. The aggregate `API_DIFFERENCES.md` says audited 0.8.0 arithmetic source cases have explicit C# counterparts and identifies wider GraphPath pair distributions as open. The two exact 0.3.1 chain-add cases are resolved as described above. No general arithmetic assertion is treated as absent solely because the API names differ.

The second-chat curved-vertex probe has since characterized one additional matrix case on topic-branch commit `200173e759405f70a58dabb299b7deaa6bbb3dc5`: a closed cubic arch crosses a closed multi-edge path at an existing vertex and another edge interior. The exact 0.3.1 oracle produces eight points and ten directed edges; the focused C# differential compares point slots, ordered edge endpoints/labels/controls/following references, and edge kinds, and passed 1/1. No behavior mismatch was found. This is test-only coverage work, not a production fix; the commit is on `origin/codex/flo-curves-080-coordinate-edge-audit` and is not yet in local `main`. Track it as pending integration. Wider distributions and additional reversed traversal geometries remain within FLO-003.
A proposed 0.3.1 curved self-collision follow-up was screened against the source and target tests. The pinned `arithmetic_add.rs` and `arithmetic_complicated_paths.rs` already call `self_collide` on multi-cubic paths, and C# `PathComplicatedArithmeticV031Tests.ComplexTwoWithoutHealingMatchesPinnedV031FullGraphTopology` compares the fixture-backed full graph. The separate 15-case `GraphPathV031Tests.CurvedPathCollisionsMatchPinnedRust031Graph` matrix checks complete ordered graph structure for curved collision inputs. No distinct self-collision issue or mismatch was found. Three explicit 0.3.1 mid-crossing matrix cases now reverse the first cubic path, second cubic path, or both, independently of operand order. The 20-case Windows C# differential passes without a mismatch. Native Linux Rust outputs for these three cases remain unverified; additional orientations and geometries remain part of this coverage gap.

## Phase 2 acceptance

1. For the genuine distribution gap, add one independent deterministic seed/layout beyond the existing 0.3.1 merge and 0.8.0 irregular-pair families; a reversed curved traversal is one candidate if the focused matrices confirm it is absent. Preserve exact inputs and compare complete ordered graph state, including point slots, edge labels/kinds, controls, and successor references where applicable.
2. Only classify a Phase 2 item as a defect if the pinned Rust and C# results differ on the same bounded input.

**Dependencies:** graph collision, arithmetic classification, and ray tests share GraphPath behavior; any implementation change requires both versioned graph suites. Source inventory and fixture planning do not depend on a code fix.

See the linked focused audits under `docs/API_AUDIT_V031_GRAPH_PATH*` and `docs/API_AUDIT_V080_GRAPH_PATH*`.
