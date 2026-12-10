# FLO-007: additional pathological offset families

**Triage:** bounded coverage gap; the existing finite matrices report no mismatch.  
**Phase:** Phase 1 candidate discovery.

## Baselines and current coverage

- 0.3.1: exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, `roots` 0.0.6.
- 0.8.0: published crate SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8.

Both baselines have seeded offset matrices, scale/translation cases, and bounded cusp or repeated-control profiles; Windows and Linux Rust outputs match on the covered rows. Their offset implementations differ by version.

## Gap

The offset audit leaves additional pathological families and macOS output open. The 0.3.1 audit specifically excludes non-finite curve coordinates and other potentially non-terminating inputs. No mismatch is currently identified for these untested inputs.

## Phase 2 acceptance

Inventory offset-specific source branches not reached by current fixtures, then choose bounded cases for non-finite controls, cusp-adjacent normals, degenerate curves, and large/small translated coordinates. For each case, run the exact versioned Rust oracle under a time limit before invoking C#. Record non-returning source cases separately. Compare full ordered output segments and coordinates; preserve separate fixtures if host results differ.

**Dependencies:** direct offset APIs and adaptive offset subdivision feed path stroking in 0.8.0. Any implementation change must test direct offset, scaling, LMS sampling/subdivision, and the relevant stroke suite without collapsing the two baseline algorithms.

See [the 0.3.1 offset audit](../API_AUDIT_V031_OFFSET.md) and [the 0.8.0 offset audit](../API_AUDIT_V080_OFFSET.md).