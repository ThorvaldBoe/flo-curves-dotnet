# FLO-006: 0.3.1 curve-classifier distribution

**Triage:** bounded randomized coverage gap; current pinned cases have no confirmed mismatch.  
**Phase:** Phase 1 candidate discovery.

## Baseline and current coverage

The exact 0.3.1 tag is commit `fccd933942532562557be2a61a706ebc0a1f1888`, whose manifest pins `roots` 0.0.6. The target is the versioned curve characteristic/feature classifier in `FloCurves.V0_3_1.Bezier`.

Pinned fixtures cover point, line, arch, cusp, loop, single/double inflection, degenerate, reversed, and the 0.3.1 reversed-collinearity behavior. The main API-difference audit explicitly says broader randomized classifier comparisons remain open.

## Phase 2 acceptance

Create a deterministic classifier input set across scales, translations, near-collinear control points, repeated controls, and reversed curves. Run the exact tag in bounded Rust processes; compare category, feature kind, parameter ordering, and whether reported parameters lie on the original curve. Preserve the tag's recursive reversed-classification behavior rather than using the 0.8.0 classifier as an oracle.

**Dependencies:** classifier output seeds 0.3.1 self-intersection and curve-solver conveniences; a behavior change requires focused regressions for those consumers.

See [the 0.3.1 classifier audit](../API_AUDIT_V031_CURVE_CHARACTERISTICS.md) and [the cross-version API differences](../API_DIFFERENCES.md).
## Specific pinned-case coverage follow-up

At exact tag `fccd933942532562557be2a61a706ebc0a1f1888`, the declared `tests/bezier/characteristics.rs::detect_loop_1` classifies the cubic from `(110,150)` through controls `(287,227)` and `(70,205)` to `(205,159)` as `Loop`. The 0.3.1 C# classifier suite currently tests other loop inputs but not this exact source case. The same input is covered by the 0.8.0 C# characteristics suite. This is a bounded deterministic coverage gap under FLO-006; no runtime mismatch is claimed. Phase 2 can add the exact 0.3.1 assertion against the pinned tag.
