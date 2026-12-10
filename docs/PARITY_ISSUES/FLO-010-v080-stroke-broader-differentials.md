# FLO-010: additional bounded 0.8.0 path-stroke differentials

**Triage:** bounded output-coverage gap; no mismatch is established by the aggregate audit statement.  
**Phase:** Phase 1 candidate discovery. FLO-001 separately tracks zero/negative nonempty widths whose Rust output is not bounded.

## Baseline and current coverage

The baseline is the published `flo_curves` 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257aeead53f49671128`; `roots` 0.0.8). Current source-derived tests cover default/exceptional settings, closed paths, joins, cleanup, a three-cubic S path across two widths and three joins, and finite edge boundaries. The 0.8.0 path-stroking API is absent from the 0.3.1 baseline.

## Gap

`API_DIFFERENCES.md` says broader stroke differential checks remain outstanding. The focused stroke audit maps the active source assertions but does not claim broad coverage over arbitrary path shapes and width/accuracy combinations.

## Phase 2 acceptance

Choose a finite, non-duplicate multi-cubic path with short and long segments and at least one sharp transition; test a bounded set of positive widths and join modes using the exact published Rust archive. Compare output path count, ordered segment count, and every start/control/end coordinate. Keep cap settings as no-op checks because the pinned source stores but does not use them. Do not use zero/negative widths as ordinary fixtures; those remain under FLO-001.

**Dependencies:** path stroke uses 0.8.0 adaptive offset and fitting; any mismatch in those shared helpers should be isolated and covered by their direct APIs as well as stroke.

See [the 0.8.0 stroke audit](../API_AUDIT_V080_PATH_STROKING.md) and [generator notes](../../tests/FloCurves.Tests/Fixtures/Generators/README.md).