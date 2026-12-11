# FLO-010: additional bounded 0.8.0 path-stroke differentials

**Status:** Resolved for the bounded positive-width multi-cubic output scope below; no remaining mismatch is identified.
**Phase:** Phase 2 completed on 2026-12-11. FLO-001 separately tracks zero/negative nonempty widths whose Rust output is not bounded.

## Baseline and current coverage

The baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257aeead53f49671128`; `roots` 0.0.8). Current source-derived tests cover default/exceptional settings, closed paths, joins, cleanup, a three-cubic S path across two widths and three joins, and finite edge boundaries. The 0.8.0 path-stroking API is absent from the 0.3.1 baseline.

## Resolution

The exact-archive `path_stroke_hairpin_cleanup_oracle_080.rs` covers an open three-cubic hairpin with long legs, a short turning section, and sharp transitions. Its 24 cases combine positive widths `1.0`, `1.9`, `2.1`, and `3.5`, bevel/round/miter joins, and cleanup disabled/enabled. C# compares path counts, ordered path starts and segment counts, and every cubic coordinate. The fixture is Windows/Linux Rust byte-identical; the focused `PathStrokingV080Tests` suite passes 25/25. Source archive SHA-256 is `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8. This closes the bounded positive-width multi-cubic scope, not every possible shape/setting combination. Zero/negative nonempty widths remain under FLO-001.

**Dependencies:** path stroke uses 0.8.0 adaptive offset and fitting; any mismatch in those shared helpers should be isolated and covered by their direct APIs as well as stroke.

See [the 0.8.0 stroke audit](../API_AUDIT_V080_PATH_STROKING.md) and [generator notes](../../tests/FloCurves.Tests/Fixtures/Generators/README.md).
