# flo_curves C# Porting Plan

This repository is an independent C# porting effort for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves). It is not a fork and contains no copied Rust implementation.

## Pinned Rust baselines

| Baseline | Reference | Exact source commit | Notes |
|---|---|---|---|
| 0.3.1 | [`0.3.1`](https://github.com/Logicalshift/flo_curves/tree/0.3.1) | `fccd933942532562557be2a61a706ebc0a1f1888` | Git release tag exists. |
| 0.8.0 | [crate release source](https://crates.io/crates/flo_curves/0.8.0) | `59e235e20cf1d2de919d257a9eead53f49671128` | No `0.8.0` Git tag exists; this pinned commit's manifest identifies version 0.8.0. Do not substitute the later 0.8.1 tag. |

## Responsibilities and major modules

flo_curves provides 2D geometry and cubic Bézier tools: coordinate traits and operations (`geo`), curve evaluation/subdivision/search/intersection/fitting, lines, arcs, path construction and arithmetic, plus debug helpers. The 0.8.0 baseline has a substantially expanded API, including 1D/3D coordinates, curve length and walking, nearest-point, rasterization/vectorization, and additional path operations. These responsibilities and module inventories must be rechecked against the pinned clones as porting proceeds.

## Initial source-code snapshot and QA scope

The supplied scope figures are an initial source-code snapshot and must be rechecked against the cloned baseline tags/commits:

| Baseline | Production LOC | Test LOC | Reported tests |
|---|---:|---:|---:|
| 0.3.1 | 4,018 | 6,182 | 331 |
| 0.8.0 | 9,068 | 1,823 | 77 |

A static inventory at the pinned commits counted test attributes in both source and integration-test files. For 0.3.1 it found 58 inline and 273 integration tests (331 total). For 0.8.0 it found 77 inline and 613 integration tests (690 total); therefore the supplied count of 77 describes only inline tests, not the full Rust QA suite. Raw physical line counts are 8,939 across 63 `src/` files and 6,528 across 40 `tests/` files for 0.3.1; and 17,893 across 106 `src/` files and 14,629 across 67 `tests/` files for 0.8.0. Physical lines are not normalized production/test LOC. Exact-tag `cargo test --target wasm32-wasip1` passed all 330 discovered tests for 0.3.1. One of the 331 static attributes is in `tests/bezier/path/arithmetic_intersect.rs`, which is not declared by the test module tree and is therefore not discovered by Cargo. The 0.8.0 run could not compile host-side procedural-macro dependencies because `link.exe` is unavailable in this Windows environment, so its Rust suite remains unverified.

Use each pinned Rust test suite as a behavioral reference. Translate assertions and fixtures into version-labelled C# tests, preserve numerical tolerances and degenerate cases, and compare outputs for algorithms with source-informed fixtures. Current C# coverage includes coordinate operations; cubic evaluation, subdivision, and reversal; derivatives, tangents, normals, bounds, sections, bounds-pruned search, curve-line/ray intersections, curve-overlap detection and recursive curve-curve clipping in both baselines; curve-feature classification and self-intersection in both baselines; and path segments, path-to-curve conversion, reversal, tight/fast path bounds, clockwise-orientation checks, path-line/path-path intersections, point containment, and line/cubic builders in both baselines. The 0.8.0 surface also covers mapping/offset, connected-curve construction, path-level closest-point queries, GraphPath construction/traversal/merge, cross-path collision splitting, self-collision, nearby-point merging, short-edge cleanup, exterior path extraction, union/intersection/subtraction/cut, chain addition, recursive path-combine expressions, and full-intersection operations, edge kind/label mutation, propagation across non-branching runs, and line-versus-graph ray collisions with vertex, tangent, collinear-run, and branch filtering. The initial `PathLabel` ray classifier applies caller-supplied inside predicates to per-path signed crossing counts and orders coincident edge groups; tests cover single and disjoint perimeters, overlapping rectangles, and identical rectangles. Translated graph fixtures also cover proper crossing rectangles, disjoint paths, a shared endpoint, a self-crossing path, multiple crossings on the same edges in both directions, near-touching edges, connected edge-kind propagation, simple ray hits, glancing-corner suppression, collinear boundaries, and rays along crossing seams. The x-axis bounding-box candidate sweep follows the pinned active-edge ordering; exact behavior for dense max-X ties and partially coincident edge sets still needs broader differential coverage. Graph ray collision behavior still needs the large overlap and many-angle upstream fixtures. `edge_collision_count` is ported with square and pinned converging-curve fixtures. The 0.8.0 surface also has uneven/even/varying-step walking and nearest-point solving. Other coverage includes baseline-specific length estimators, direct 0.8.0 FatLine tests covering all four pinned clipping cases, source-derived straight-line endpoint and near-endpoint intersection tests, and exact identical/reparameterized overlap boundary fixtures. The current suite has 228 passing test cases, including translated 0.8.0 nearest-point fixtures `nearest_point_on_curve_9`, `_10`, `_11` (the 10,000-point grid), the root-finder and Newton far-away-point sweeps, loop-query checks against walked references, and `nearest_point_on_curve_newton_raphson_6`, plus the pinned self-intersection fixtures for both baselines. The 0.3.1 and 0.8.0 overlap modules' simple, reversed, known-positive/negative, and version-specific collinear fixtures are translated. The first nine dense clipping fixtures run against both versioned implementations, with the 0.3.1 endpoint matrix, off-center crossing, and near-end case also directly covered. Other translated clipping fixtures include `intersection_curve_5`, `intersection_curve_6`, `intersection_very_close_to_start_1`, and `solve_t_close_to_start`. The classifier tests cover pinned point, linear, arch, cusp, loop, non-loop, reversal, single/double-inflection, and degenerate cases across their relevant baselines. The clipping tests also compare forward/reverse intersection points against each other at the source's 0.02 tolerance. Upstream explicitly marks `find_intersection_on_line_end_to_end_3` as a TODO/failing case, and the `<=9` assertion for `intersections_with_nearby_curves_3` is commented out in Rust; these are recorded as upstream caveats rather than treated as required passing assertions. A 10,000-case differential check against roots-dotnet 0.0.6/0.0.8 found no root-set mismatches at 1e-6 tolerance (max observed delta 6.11e-11); upstream Rust and adversarial solver checks remain. The current pinned-module differences are recorded in `docs/API_DIFFERENCES.md`; the full crate audit is not complete.

## Dependencies and duplicated versions

The 0.3.1 manifest depends on `roots` 0.0.6 and older `itertools`/`smallvec` ranges. The 0.8.0 manifest depends on `roots` 0.0.8, newer ranges, and `ouroboros`. VTracer directly consumes flo_curves 0.8.0, while VisionCortex 0.9.3 brings in 0.3.1; those versions in turn require roots 0.0.8 and 0.0.6. Keep both flo_curves API and behavior baselines distinct. The C# code currently uses `FloCurves.V0_3_1` and `FloCurves.V0_8_0` namespaces for curve types and algorithm wrappers. Do not collapse shared-looking methods without comparing signatures, edge cases, and behavior.

Known differences preserved in the current C# slice: 0.3.1 curve length estimation samples fixed parameter intervals up to (but not including) `max_t`; 0.8.0 uses adaptive full-curve length estimation with an error tolerance. Curve-line endpoint slop also differs: 1e-8 in 0.3.1 versus `SMALL_DISTANCE` (0.001) in 0.8.0. Other API differences still need inventory and tests.

## Licensing and attribution findings

Both pinned Cargo manifests declare Apache-2.0. The 0.8.0 source tree contains Apache license text; the 0.3.1 tree has no bundled license text, so its declared license metadata is recorded as source evidence rather than a separate legal interpretation. This target currently uses the Apache-2.0 license profile and carries `LICENSE` and `THIRD_PARTY_NOTICES.md`. Recheck copyright headers, notices, and any newly ported material against the actual source files as modules are added; escalate ambiguous provenance or terms for review rather than treating this plan as a legal conclusion.

## Proposed C# structure

- `src/FloCurves/Geometry/`: coordinate abstractions and geometry primitives shared only where source behavior supports sharing.
- `src/FloCurves/V0_3_1/` and `V0_8_0/`: versioned APIs and behavior.
- `src/FloCurves/Internal/`: implementation helpers that are not exposed as public compatibility API.
- `tests/FloCurves.Tests/`: xUnit tests organized by baseline and module.
- `FloCurves.slnx`: library and test projects.

## Milestones

1. **Repository and baseline audit:** pin release commits, inventory modules, dependencies, API differences, tests, and license evidence. Baselines are pinned; API inventory and differences remain in progress.
2. **Foundational geometry:** coordinate primitives and operations, cubic basis evaluation, curve creation, reverse, subdivision, both length estimators, derivatives, tangents/normals, bounds, and curve sections. This slice is implemented with 30 passing C# tests; broaden it with more upstream fixtures and version-specific differences.
3. **Core curve algorithms:** differentially verify the parameter solvers against both pinned roots versions and complete the upstream curve-curve clipping fixtures before expanding offsets and deformation coverage. Curve-line/ray intersections, basic search, the 0.8.0 nearest-point root finder, and curve overlap/clipping in both baselines now have initial tests. Derivatives, tangents/normals, bounds, sections, parameter solving, basic bounds search, curve-line/ray intersections, and 0.8.0 walking have initial C# coverage.
4. **Path and geometry surface:** path segments, builders, conversion, reversal, tight/fast bounds, clockwise orientation, and path-line/path-path intersections are implemented for both baselines with source-derived tests; 0.8.0 additionally covers mapping/offset, connected-curve construction, path-level closest-point queries, GraphPath construction/traversal/merge, cross-path/self-collision splitting, nearby-point merging, short-edge cleanup, the x-axis active-edge candidate sweep, edge kind/label mutation with connected-run propagation, line ray collisions, and initial predicate-driven ray classification. The many-angle overlap-ray fixtures and dense coincident-edge ordering remain; union, intersection, subtraction, cut, chain addition, recursive combination, and full-intersection APIs are implemented; translated cleanup fixtures now cover nested loops and a self-intersecting polygon; complex crossbar overlaps and broader upstream arithmetic fixtures remain open. Complex ray-collision edge cases and remaining path operations, lines/arcs, remaining boolean/path arithmetic, rasterization/vectorization, and remaining modules still require parity work in baseline-specific order.
5. **Parity review:** recheck the supplied source counts, run every feasible upstream suite at the pinned commits, complete translated behavioral tests, inspect numerical edge cases, and publish a module-by-module coverage report.

## First-phase non-goals

- Do not port VTracer or VisionCortex integration into this repository yet.
- Do not merge 0.3.1 and 0.8.0 into one behavior surface or discard either version.
- Do not optimize before correctness and behavioral coverage are established.
- Do not add implementation back to either upstream repository.
- Do not expand or change licensing without reviewing the affected source provenance and notices.
