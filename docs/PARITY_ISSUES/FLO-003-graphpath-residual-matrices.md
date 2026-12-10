# FLO-003: residual GraphPath matrix coverage and audit reconciliation

**Triage:** bounded distribution gap plus an aggregate-documentation discrepancy; no new C# mismatch is established by the open statements.  
**Phase:** Phase 1 candidate discovery.

## Baselines and current coverage

- 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6. Current merge coverage includes 215- and 230-path grids, a 1,286-path signed large-coordinate layout, 1,030 diagonal-band paths, accuracy/affine checks, and a 15-case curved-ray matrix.
- 0.8.0 published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with `roots` 0.0.8. Current pair coverage includes 48 rectangles, 48 circles, 240 irregular six-cubic pairs, and 24 affine transforms, alongside pinned collision and arithmetic cases.

## Gap

The affine-scale matrix has a specific assertion gap: graphpath-affine-circle-0.8.0 and graphpath-affine-irregular-cubic-0.8.0 fixtures record counts, ordered points, edge endpoints, labels, controls, and kinds, but omit following-edge references; their C# affine tests likewise do not assert continuation mappings. The 0.8.0 affine audit previously claimed those references were included. Phase 2 should add successor indices to both generators/fixtures and compare them in the affine tests, then keep the audit wording aligned with the actual assertions.

The exact 0.3.1 `arithmetic_chain_add.rs` crosswalk found two bounded operation-specific coverage gaps. `add_two_overlapping_circles` uses `path_add_chain` for two overlapping circles; C# pins the same geometry with `PathAdd`, while its chain tests use other inputs. `rectangle_add` uses `path_add_chain` for rectangles `(1,1)-(5,5)` and `(3,3)-(7,7)` and checks the ordered eight-edge boundary; C# uses those same coordinates through `PathAdd` but currently checks loop/segment counts, and its chain tests use other inputs. No runtime mismatch is established. Phase 2 should add exact-input `PathAddChain` behavioral comparisons for both cases, including the ordered rectangle boundary.

The focused audits leave wider seeds and arrangements open. The aggregate `API_DIFFERENCES.md` now says audited 0.8.0 arithmetic source cases have explicit C# counterparts and identifies wider GraphPath pair distributions as open. That is consistent with the 0.8.0 function-level crosswalk. The two 0.3.1 `arithmetic_chain_add.rs` cases remain operation-specific gaps: their C# coverage uses matching geometry through `PathAdd`, while the Rust tests call `PathAddChain`. Direct comparisons for those exact inputs remain in this issue. No general arithmetic assertion is being treated as absent solely because the API names differ.

The second-chat curved-vertex probe has since characterized one additional matrix case on topic-branch commit `200173e759405f70a58dabb299b7deaa6bbb3dc5`: a closed cubic arch crosses a closed multi-edge path at an existing vertex and another edge interior. The exact 0.3.1 oracle produces eight points and ten directed edges; the focused C# differential compares point slots, ordered edge endpoints/labels/controls/following references, and edge kinds, and passed 1/1. No behavior mismatch was found. This is test-only coverage work, not a production fix; the commit is on `origin/codex/flo-curves-080-coordinate-edge-audit` and is not yet in local `main`. Track it as pending integration. Wider distributions and reversed curved traversal remain within FLO-003.
A proposed 0.3.1 curved self-collision follow-up was screened against the source and target tests. The pinned `arithmetic_add.rs` and `arithmetic_complicated_paths.rs` already call `self_collide` on multi-cubic paths, and C# `PathComplicatedArithmeticV031Tests.ComplexTwoWithoutHealingMatchesPinnedV031FullGraphTopology` compares the fixture-backed full graph. The separate 15-case `GraphPathV031Tests.CurvedPathCollisionsMatchPinnedRust031Graph` matrix checks complete ordered graph structure for curved collision inputs. No distinct self-collision issue or mismatch was found. Reversed curved input traversal is still a possible unverified matrix dimension, but it belongs to this issue rather than a new count entry.

## Phase 2 acceptance

1. Reconcile each aggregate open arithmetic/ray statement against `API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md`, `API_AUDIT_V031_GRAPH_RAY_COLLISIONS.md`, `API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md`, `API_AUDIT_V080_GRAPH_RAY_COLLISIONS.md`, and the source-test inventories. Close stale statements or name the exact unmapped source assertions.
2. For the genuine distribution gap, add one independent deterministic seed/layout beyond the existing 0.3.1 merge and 0.8.0 irregular-pair families; a reversed curved traversal is one candidate if the focused matrices confirm it is absent. Preserve exact inputs and compare complete ordered graph state, including point slots, edge labels/kinds, controls, and successor references where applicable.
3. Only classify a Phase 2 item as a defect if the pinned Rust and C# results differ on the same bounded input.

**Dependencies:** graph collision, arithmetic classification, and ray tests share GraphPath behavior; any implementation change requires both versioned graph suites. Source inventory and fixture planning do not depend on a code fix.

See the linked focused audits under `docs/API_AUDIT_V031_GRAPH_PATH*` and `docs/API_AUDIT_V080_GRAPH_PATH*`.
