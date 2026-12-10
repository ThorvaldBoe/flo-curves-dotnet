# FLO-011: adversarial 0.8.0 path-foundation inputs

**Triage:** bounded coverage gap; the focused audit reports no missing public path-foundation symbol or known mismatch.  
**Phase:** Phase 1 candidate discovery.

## Baseline and current coverage

The baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257aeead53f49671128`; `roots` 0.0.8). The target surface is `FloCurves.V0_8_0.Bezier.Path` path construction, conversion, reversal, and bounds.

Current tests cover empty/connected paths, builder controls, built-in and tuple-backed path forms, lazy generic conversion, custom factories, reversal, bounds, and winding. The focused audit explicitly leaves broader adversarial path construction and cross-platform numeric coverage open.

## Gap

The remaining coverage statement does not identify a known failure. A useful bounded extension is to exercise repeated/zero-length and near-coincident segments through builder construction, `ToCurves`, reversal, exact/fast bounds, and winding, plus extreme but finite coordinate scales and translations. This remains distinct from the specialized GraphPath, fill, and stroke issues.

## Phase 2 acceptance

1. Compare proposed inputs against existing `BezierPathV080Tests`, `SimpleBezierPathV080Tests`, `StreamingBezierPathTests`, and path-bounds fixtures to avoid duplication.
2. Generate the same inputs from the exact archive and compare ordered path segments, reversal order/control swaps, exact and fast bounds, and winding results.
3. If a discrepancy appears, isolate the consuming API and add a focused regression; otherwise record the added matrix as supplementary coverage without claiming general proof.

**Dependencies:** path construction feeds bounds, intersection, fill, and GraphPath consumers. Preserve baseline-specific behavior and review those consumers only if a concrete mismatch is found.

See [the path-foundation audit](../API_AUDIT_V080_PATH_FOUNDATION.md), [path-bounds audit](../API_AUDIT_V080_PATH_BOUNDS.md), and [API differences](../API_DIFFERENCES.md).