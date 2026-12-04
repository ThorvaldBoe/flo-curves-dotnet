# flo_curves C# Porting Plan

Upstream: [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves)  
Required baselines:
- 0.3.1 tag, commit fccd933942532562557be2a61a706ebc0a1f1888.
- 0.8.0 crate release source commit 59e235e20cf1d2de919d257a9eead53f49671128. No 0.8.0 Git tag exists remotely.

## Responsibilities and modules
A geometry library focused on Bézier curves and paths: coordinates and geometry traits, Bézier evaluation and fitting, line and arc utilities, curve intersections, path construction and path arithmetic, and debug helpers. Both baselines expose bezier, line, arc, and geo areas; 0.8.0 adds substantial APIs and dependencies and is a distinct behavioral baseline.

## Initial source scope
Original supplied snapshots (counting method unspecified): 0.3.1 — 4,018 production LOC, 6,182 test LOC, 331 tests; 0.8.0 — 9,068 production LOC, 1,823 test LOC, 77 tests. The 77 count matches only test attributes embedded under `src/` in 0.8.0.

Rechecked Rust source inventory at each pinned commit using raw physical line counts:

| Baseline | `src/` Rust files / physical lines | `tests/` Rust files / physical lines | Static test attributes (`src/` + `tests/`) |
|---|---:|---:|---:|
| 0.3.1 | 63 / 8,939 | 40 / 6,528 | 331 (58 + 273) |
| 0.8.0 | 106 / 17,893 | 67 / 14,629 | 690 (77 + 613) |

Physical lines include blank lines, comments, documentation, and inline unit tests; they are a transparent file-line inventory, not normalized production/test SLOC. Test attributes were counted statically; the Rust suites were not run. Preserve the 0.8.0 integration-test scope when building C# behavioral QA.

Use each release's own Rust tests as behavioral QA. Keep baseline-specific fixtures and test groups; compare curve evaluation, subdivision, nearest points, intersections, path operations, and degenerate cases with explicit tolerances. Differences between suites are evidence to investigate, not permission to collapse versions. Passing Rust tests alone does not establish C# parity.

## Dependencies and duplicated versions
Version 0.3.1 depends on roots 0.0.6 and older itertools/smallvec ranges. Version 0.8.0 depends on roots 0.0.8, changes dependency ranges, and adds ouroboros. VTracer uses 0.8.0 directly while VisionCortex brings in 0.3.1. Preserve both API/behavior baselines; decide later whether the target uses separate namespaces, packages, or versioned branches after an API comparison.

## Licensing and attribution
Both manifests declare Apache-2.0. The 0.8.0 source contains a root LICENSE with Apache 2.0 terms. The 0.3.1 tagged tree has no root license text file, although its manifest declares Apache-2.0. Record this gap and review package/source attribution before selecting or copying a license. This is not a legal conclusion.

## Proposed C# structure
- src/FloCurves/: numeric/geometry abstractions, curves, paths, lines, and arcs.
- tests/FloCurves.Tests/: shared harness with baseline-specific fixtures and suites.
- docs/baselines/: API difference inventory and parity notes for 0.3.1 and 0.8.0.
- FloCurves.sln: library and test projects.

## Milestones
1. Compare APIs, tests, and modules for both commits; record differences.
2. Choose a versioning shape that preserves both baselines without silent merging.
3. Port shared primitives and 0.3.1 behavior with its test suite.
4. Port 0.8.0 additions and changes as traceable work.
5. Run baseline-specific parity suites and review numerical edge cases.

## First-phase non-goals
No C# implementation yet; no unreviewed API unification; no version collapsing; no benchmark-driven optimization; no license choice before review; no upstream changes.
## QA approach

Use the matching Rust release tests as behavioral reference while porting. Translate test intent and fixtures into C# tests, preserve edge cases, and compare numeric or geometric outputs with explicit, source-informed tolerances. Keep C# tests separate from the Rust suite; passing Rust tests alone does not establish C# parity.


## License readiness proposal

Working profile: Apache-2.0, matching both pinned Cargo manifests. The 0.3.1 manifest declares Apache-2.0, but its published source listing has no bundled license text; include the standard Apache-2.0 text in target notice materials and record package/source commit provenance. Keep 0.3.1 and 0.8.0 provenance distinct.
Pinned evidence: [0.3.1 manifest](https://github.com/Logicalshift/flo_curves/blob/fccd933942532562557be2a61a706ebc0a1f1888/Cargo.toml), [0.8.0 manifest](https://github.com/Logicalshift/flo_curves/blob/59e235e20cf1d2de919d257a9eead53f49671128/Cargo.toml), [0.8.0 license](https://github.com/Logicalshift/flo_curves/blob/59e235e20cf1d2de919d257a9eead53f49671128/LICENSE), [0.3.1 package file listing](https://docs.rs/crate/flo_curves/0.3.1/source/). This is a proposal, not a legal conclusion.
