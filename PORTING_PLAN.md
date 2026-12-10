# flo_curves C# Porting Plan

This repository is an independent C# porting effort for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves). It is not a fork and contains no copied Rust implementation.

For the 0.8.0 release baseline, this port follows the checksum-pinned published crate archive. The `v0.8.0` Git tag includes `fit_curve_cubic_with_predicted_t`, which the published archive does not; that archive/tag API discrepancy remains an explicit source distinction, and the tag-only function is not part of the target API.

## Current parity snapshot — 2026-12-10
The complete Windows and Linux .NET 8 Release suites pass 1,713/1,713. The randomized offset corpus covers 64 cases; both pinned Rust baselines match across hosts. The 0.8.0 root/nearest-point audit covers an exact double root, exact cubic triple- and fifth-multiplicity roots, and the exact central nearest-point critical query, with matching Rust and C# results on Windows/Linux. For `(t - 0.5)^5`, the source solver returns an approximate root about `3.19e-4` from the analytic value; the port preserves that observed behavior. Linux validation runs in Docker after WSL access is denied. The 0.3.1 GraphPath merge audit includes a 12-point dense bucket/non-transitive chain, separated and dense fixed-seed distributions (215 and 230 paths), and two clipping observations in both operand orders. The 0.8.0 irregular-cubic GraphPath collision oracle now covers eight affine scale/translation cases. No production code changed. Rough parity remains approximately 83%, and the two-baseline API/behavior audit remains incomplete.

### 2026-12-10 — 0.8.0 exact root and nearest-point multiplicities
Added the exact query height `7/12` for the symmetric cubic arch whose squared-distance stationarity polynomial has a central triple root; the published Rust oracle returns `t = 0.5` and point `(0.5, 0.75)` on Windows and Linux. Also added the exact double-root polynomial `(t - 0.5)^2` (no returned crossing), cubic `(t - 0.5)^3` (`t = 4.99999999999999833e-1`), and quintic `(t - 0.5)^5` (`t = 4.99681004384915251e-1`) on both hosts. The quintic candidate is about `3.19e-4` from its analytic root, and C# matches the published solver rather than replacing this observed behavior. Focused tests pass 2/2 and complete Windows/Linux .NET 8 Release suites pass 1,712/1,712. Updated the generator, pinned output rows, and audit records. No production or upstream source changed. These cases close four specific multiplicity probes; arbitrary higher-multiplicity inputs and the overall API/behavior audit remain open. Rough parity remains approximately 83%.

### 2026-12-10 — expanded randomized offset corpus
Added 16 deterministic offset cases across four curve scales, four coordinate translations, and random, arch, S-curve, and near-linear controls. The original 48 inputs remain byte-for-byte unchanged. Regenerated 0.3.1 and published-archive 0.8.0 Rust references in release mode; their original 173 and 2,177 rows reproduce exactly, and the expanded fixtures contain 204 and 2,584 rows. Linux Rust outputs match all Windows rows for both versions; focused differential tests pass 2/2 on Windows and Linux, and full .NET 8 Release suites pass 1,712/1,712 on both hosts. WSL returned `Wsl/E_ACCESSDENIED`, so Linux verification ran in Docker. Documentation, deterministic test inputs, and oracle fixtures only; no production or upstream source changed. Overall parity remains approximately 83%; broader random seeds and macOS output remain open.

### 2026-12-10 — 0.3.1 GraphPath larger merge buckets
Added a pinned full-graph oracle for 12-point dense fan-in and a five-point non-transitive chain. It checks all 34 point slots, 34 directed edges, controls, labels, and successor links. Focused Windows regression passes 1/1; full Windows and offline Linux Release suites pass 1,710/1,710. Windows and Linux Rust 1.100.1 oracle output matches byte-for-byte after newline normalization. Test and audit documentation only; no production implementation change. Broader randomized point-distribution coverage remains open.

### 2026-12-10 — 0.3.1 seeded GraphPath merge distribution
Added a fixed-seed xorshift differential for 215 paths across 32 separated spatial clusters, comparing all 430 point slots, edges, controls, labels, and successor links. Focused Windows regression passes 1/1; full Windows and offline Linux Release suites pass 1,711/1,711. The exact 0.3.1 Rust 1.100.1 outputs match byte-for-byte after newline normalization. Test and audit documentation only; no production change. Additional seeds and spatial distributions remain open.

### 2026-12-10 — 0.3.1 excluded clipping observations
Added Rust release-mode observations for two previously excluded clipping cases, in both operand orders. The upstream line-intersection TODO produces one accurate endpoint hit in this build; the nearby-curve case produces two ordered hits. Host-specific Rust fixtures and focused C# tests compare counts, parameters, points, and positional accuracy; focused Windows and Linux runs pass. Full Windows and offline Linux suites pass 1,712/1,712. Tests and audit documentation only; the upstream source remains unchanged.



At the previous 1,620-test checkpoint, added the remaining exact-tag flo_curves 0.3.1 characterization assertions omitted from the existing direct fixtures: `not_loop_1`, `not_loop_3`, and `arch_1`, from source commit `fccd933942532562557be2a61a706ebc0a1f1888`. The focused Windows regression passes 1/1; complete Windows and offline Linux .NET 8 Release suites pass 1,620/1,620 with no skips. Updated `docs/API_AUDIT_V031_CURVE_CHARACTERISTICS.md` to map these active source assertions. This changes tests and audit documentation only. Estimated parity remains approximately 83%; no quarter milestone crossed, and the full API/behavior audit remains incomplete.
Added a published-source GraphPath `following_edge_ref` oracle for a counter-clockwise square normalized to a directed loop: the Rust 0.8.0 output pins a forward edge `0 -> 1`, reverse edge `0 -> 3`, and reverse continuation `3 -> 2`, including direction, label, and endpoints. The focused Windows test passed 1/1; the complete Windows and offline Linux .NET 8 suites passed 1,619/1,619 on both hosts with the GraphPath and 25-row arbitrary-degree differentials, the version-boundary reflection test, direct 0.3.1 curve-default coverage, and direct 0.8.0 curve-search/extremity default coverage included. The `de_casteljau_n` fixture is generated from the checksum-pinned published 0.8.0 crate; the exact 0.3.1 tag has no such export. The fixture and disposable archive-generation procedure are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. No production code changed.

At the prior checkpoint, the full Windows and offline Linux .NET 8 suites passed 1,619/1,619 tests with no skips. A direct 0.3.1 `subdivide4` regression now maps both active upstream parameter-range tests, checks output control ordering, generic coordinate dispatch, and endpoint splits; its focused test passes 1/1. A direct interface regression also exercises the 0.3.1 `IBezierCurve.SearchWithBounds` and `FindExtremities` defaults; the focused test passes 1/1. The three new exact-source 0.8.0 concave-fill tests translate the circle and doughnut gap-omission callbacks, exact seeds, loop counts, and radial bounds; the focused concave-fill suite passes 16/16. The focused PathContour source-count correction passes 1/1. The source-test mapping is in [docs/API_AUDIT_V080_CONCAVE_FILL_SOURCE_TESTS.md](docs/API_AUDIT_V080_CONCAVE_FILL_SOURCE_TESTS.md). The 0.8.0 shared-edge crossbar oracle pins complete ordered union, intersection, and subtraction outputs across operand order and winding permutations; reversing operands changes union/intersection order and yields empty subtraction, while all winding variants match byte-for-byte. Six archive-backed PathContour classifications now cover repeated-y ledges in the irregular C-shape concave-fill case. The focused 0.3.1 fitting slice passes 8/8 on main. The 0.3.1 finite-line near-parallel oracle passes 1/1 and confirms the tag has no determinant cutoff and no ray-intersection API; adjacent 0.8.0 determinant probes confirm the strict 2e-12 cutoff applies only to ray-ray intersection, with the focused oracle passing 1/1. The 0.8.0 cubic third-order inflection contact now has a pinned differential in both operand orders; Rust returns forward parameters about 0.501006882 and reverse parameters 0.5, and C# matches both. The same probe in 0.3.1 produced the same ordered result, so no duplicate 0.3.1 fixture was added. A separate 0.3.1 common-tangent shared-endpoint case returns `(1,0)` and `(0,1)` in reversed operand order; this endpoint geometry was missing from the 12-pair corpus and is now pinned. Since the prior checkpoint, 0.3.1 generic fitting factory dispatch and direct cubic-fit zero/one-point exception behavior are pinned in regression tests. The 0.3.1 curved GraphPath collision audit found no missing cases in its existing 15-case matrix (focused 15/15); the 0.8.0 multi-path tie and irregular concave-fill audit found its existing coverage sufficient (focused 45/45). A new 0.8.0 concave-fill `Step` differential tests the adjacent `f64` values below, at, and above 10: Rust returns 13, 13, and 12 curves respectively; the focused fill slice passes 5/5. A closed cubic figure-eight stroke-cleanup differential covers bevel, round, and miter joins; each produces three closed paths with 32, 32, and 35 total segments respectively, and the focused stroke suite passes 33/33. Since the prior 1,559-test checkpoint, the 0.8.0 `Space1D<TData>.Clone(Func<TData,TData>)` mapping and regression tests were added; the focused clone test passes 1/1. A source-derived convex-fill regression also pins nearest-hit tie ordering: equal-distance candidates retain the first item because the Rust comparator replaces it only for a strictly smaller squared distance; reversing callback order changes the selected label. The concave-fill FitError oracle also compares all ordered curves for exact zero, one ULP below/default/one ULP above 0.5, and positive infinity; Rust produces 95 curves at zero, 18 at each value near 0.5, and no output paths for positive infinity after cleanup. At that earlier 1,565-test checkpoint, the focused test and full suites passed on Windows and offline Linux. Negative finite, NaN, and negative-infinity `FitError` values are excluded for this concave-fill probe because Rust panics at a zero split index; the C# path also does not validate them, and no specific exception mapping is claimed. A new 512-case 0.8.0 control-polygon root oracle covers degrees 1–11 and y scales from `1e-6` to `1e6`, with ordered root counts/values matching Rust within `1e-6`. The profile `[1,-1,1,-1]` represents `(1-2t)^3`; static analysis of the unbounded source and C# loops identifies a minimum-subnormal fixed-point crossing state, so it is recorded as a nontermination limitation and excluded from the finite differential corpus. The suite also includes pinned Rust differentials for 0.8.0 coordinate edge behavior, complete 0.3.1 GraphPath ray-hit tuples, and 0.8.0 GraphPath ray-hit tuples. Linux validation ran from a clean temporary copy in the network-disabled .NET 8 container with the cached NuGet packages mounted read-only. The 0.3.1 hit-tuple fixture covers square crossings, a diagonal through square vertices, cubic crossings and tangent suppression, and a figure-eight branch; its generator output reproduces the checked-in fixture byte-for-byte from the exact-tag Rust checkout. The 0.8.0 hit-tuple fixture covers cubic crossings, an exact corner, tangent suppression, and self-intersection multi-hits; its Rust 1.100.1 output is byte-identical between Windows/MSVC and network-disabled Linux, and the C# fixture passes on both hosts. The generic 0.3.1 coordinate-default oracle now also covers custom five-dimensional values; its expanded Rust output is byte-identical on Windows and Linux, and the C# suite passes on both. The rough parity estimate remains approximately 83%, in the final stretch. The item-by-item API and behavior audit is incomplete; randomized coverage beyond the classifier, root-finder, and existing offset/graph corpora, additional fill boundaries, and macOS validation remain open.

## 0.3.1 convex fill close-hit threshold — 2026-12-09

A disposable Rust harness built from exact tag `fccd933942532562557be2a61a706ebc0a1f1888` pins the strict squared-distance `0.01` ray-step transition: hit radius `0.0999999999` produces 63 outline samples, while `0.1` and `0.1000000001` produce 5. The new C# regression matches all three cases; focused and full Windows/Linux suites pass. The upstream checkout remains unchanged.

## 0.8.0 finite variable-walk exhaustion — 2026-12-09

The finite `VaryBy([1, 2])` differential against the published 0.8.0 archive pins 141 sections from the `even_walk_1` curve. After the two supplied distances, both built-in and generic C# walkers retain the final step of 2 until the endpoint; every non-final chord matches within the source's 0.1 tolerance. Full Windows and offline Linux suites pass 1,616/1,616 without skips.
## 0.8.0 Newton nearest-point source cases — 2026-12-09

Translated three active source assertions for the feature-seeded Newton helper: a straight-line query, an interior point on the standard cubic, and a query nearest its start endpoint. The focused roots/nearest suite passed 34/34; complete Windows and offline Linux suites pass 1,619/1,619 without skips. The known commented-out upstream case remains excluded.
## 0.3.1 solver and roots dependency audit — 2026-12-09

Mapped the exact tag's public `bezier::solve` functions and its private `roots` 0.0.6 dependency. flo_curves 0.8.0 separately adds a public `bezier::roots` module and pins roots 0.0.8; C# keeps both solver backends and endpoint policies versioned. The seven active 0.3.1 solver tests and existing root/dependency differential corpora are mapped in `docs/API_AUDIT_V031_CURVE_SOLVING.md`. Documentation-only; current full Windows/Linux suites remain 1,619/1,619 with no skips.
Historical coverage snapshot: the complete C# suite passed 1,392/1,392 tests with no skips on Windows and offline Linux (.NET 8) at the 2026-12-08 checkpoint after adding the pinned 0.3.1 identical-circle union case, the 0.8.0 three-way GraphPath junction, the endpoint-touching line-intersection case, and the 24-case curved-hairpin stroke-cleanup differential. The contour, topology, concave-fill, offset, arithmetic, graph, raster/vector, and numerical coverage listed here records the breadth present at that historical checkpoint; later changes are summarized in the current validation addendum and dated entries below. The hairpin differential exposed and corrected a short-edge reverse-connection mismatch; the C# port now follows the pinned Rust incremental `connected_from` update. The identical-circle 0.3.1 fixture is host-specific, while the 0.8.0 GraphPath, line-intersection, and hairpin Rust outputs match byte-for-byte across Windows/MSVC and Linux. Empty-input short-circuit behavior for path add/intersect/subtract is pinned in both baselines; cut/full-intersect empty semantics are covered in 0.8.0 only, consistent with its pinned API. The 0.3.1 identical-circle union Rust outputs differ slightly between Windows/MSVC and Linux, so its fixtures are host-specific. The Linux run used the cached .NET 8 SDK container, mounted this target checkout at `/src`, mounted the cached NuGet package directory read-only, disabled network access, and wrote Linux-specific assets under the checkout `obj` and `bin` directories. The exact Rust 0.3.1 and 0.8.0 baseline suites have also been run from pinned sources; macOS remains unverified. Recent source-derived coverage includes curve-fitting and solver differential corpora, randomized curve-feature classification, adversarial scale/translation fitting, Linux/Windows randomized offset oracle comparison, irregular GraphPath tie-cluster collision coverage, non-collinear cubic overlap parameterizations including an inflection cubic, six-case irregular concave-fill geometry differentials, complicated-path arithmetic output differentials, collinear curve-clip parameter ordering, asymmetric-origin path distance fields, path boolean and GraphPath collision cases including 0.3.1 tricky-path and looped-rectangle ray parity after self-collision, counter-463 path-derived scaled-brush distance-field and intercept tracing, the 0.8.0 fractional-position circular-daub trace, rasterization/vectorization behavior, and both flo_curves version namespaces. The API comparison remains partial, so this snapshot does not claim complete parity; unresolved and unverified areas are called out in the relevant sections below.

The randomized classifier corpus now adds 4,096 deterministic curves per baseline, covering general random controls, nearly collinear controls, repeated controls, and wide coordinate scales/translations. The C# port matches Rust categories and feature kinds exactly across all rows for both versions; non-loop feature parameters are compared within `1e-6`. Loop results use an unordered geometric point-pair comparison within the requested `0.01` accuracy because recursive clipping and endpoint rounding can produce materially different parameters for spatially equivalent hits. Row 1867 is a concrete parameter-level divergence: Rust selects a hit effectively at the half-curve seam while C# selects the nontrivial crossing, with the point pairs within requested accuracy. Row 2155 confirms that Rust itself can emit equal loop parameters. The existing row 347 remains an upstream degenerate case whose returned pair is about 4,545 units apart in both Rust and C#; the oracle preserves that behavior. The 4,096-row Windows/Linux Rust outputs have identical inputs and category/kind results; their feature parameters differ on 15 rows for 0.3.1 and 14 rows for 0.8.0 by at most about `4.31e-16`. Checksums and regeneration details are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. These results extend classifier coverage but do not establish complete classifier parity beyond this corpus.

The adversarial curve-fitting corpus adds 60 deterministic cases (1,770 samples) across looping/hairpin paths, cusp-like sharp turns, near-linear data, and repeated samples. Geometry scales range from `1e-8` to `1e8`, with zero and large scale-relative translations, and each case uses a scale-relative fitting error. Exact Windows Rust outputs contain 801 fitted segments for 0.3.1 and 792 for 0.8.0; the distinct outputs are kept separately. Both C# baselines match the full ordered output under an ULP-aware, local-bounds-scaled tolerance. This expands the earlier 48-case moderate-scale fit corpus; all 1,188 C# tests now pass on both Windows and Linux.

## 0.8.0 root-finder boundary and numerical coverage — 2026-12-08

Extended the direct Rust oracle from 10 to 18 polynomials. New cases cover roots near 0 and 1, a clustered pair, odd and even multiplicity, and coefficient scales from `1e-12` to `1e12`. The corpus records source behavior rather than idealized mathematical roots: for example, the pinned algorithm reports only the simple root for an even-multiplicity pair, and its absolute Newton/flatness thresholds shift roots for tiny-scaled coefficients. Added explicit tests for the asymmetric endpoint rule: a root at `t=0` is reported for one sign direction and omitted for the other; the same holds at `t=1`. The focused 0.8.0 arbitrary-degree Bézier tests pass (8/8), and the complete Windows and offline Linux suites pass (1,315/1,315, no skips). This expands fixed-case differential coverage; broader randomized root distributions remain open.

## 0.3.1 generic bounding-box transform API — 2026-12-08

Source review found that Rust's public `transform_bounding_box_axis_aligned<TBoundingBox>` accepts any `BoundingBox` and returns the same type; the trait is implemented for both `Bounds<Point>` and `(Point, Point)`. The C# method previously accepted only `Bounds<TPoint>`. Added a generic `IBoundingBox<TSelf,TPoint>` overload that preserves custom implementations, a tuple-bounds overload that normalizes reversed corners, and retained the original `Bounds<TPoint>` overload. Focused coverage checks both custom result-type preservation and tuple behavior. The complete Windows and offline Linux suites both pass 1,317/1,317 with no skips.

## 0.8.0 raster/vector clone APIs — 2026-12-08

Added clone operations to five types whose pinned Rust counterparts implement `Clone`: `PathContour`, `PathDistanceField`, `RayCastContour`, `ScaledContour`/`ScaledColumnContour`, and `DaubBrushDistanceField`. Path contours copy their stored entries, path distance fields share their contour and field references, and ray-cast wrappers share their delegate. Generic scaled contours and daub fields accept a caller-supplied element-clone function because C# cannot express Rust's conditional `Clone` bound on the existing generic type parameter; daub indexes are rebuilt from the cloned values. The five focused suites pass (55/55); complete Windows and offline Linux suites pass 1,322/1,322 with no skips. Rust closures may deep-clone captured state while a C# delegate clone shares its target; that limitation is recorded in `docs/API_DIFFERENCES.md`.

## 0.3.1 path API boundary correction — 2026-12-08

The previous C# surface exposed `MapPoints` and `WithOffset` in the versioned 0.3.1 path API, but neither operation exists in the exact Rust tag `fccd933942532562557be2a61a706ebc0a1f1888`. Removed the extra methods from built-in and tuple-backed paths, the self-typed interface, and the shared versioned helper; removed the tests that asserted those non-baseline members. The 0.8.0 mapping and offset API remains. Full Windows and offline Linux suites pass 1,325/1,325 with no skips.

## Generic graph-label surface — 2026-12-08

Removed the C# value-type-only restriction from both baselines' `GraphPath`, `GraphEdge`, partial graph operations, and collision result types. Rust declares each `GraphPath<Point, Label>` without a struct-level bound; operational implementations use `Label: Copy`. C# cannot place that conditional constraint on the existing class, so the port now also supports reference labels. Default copies retain reference identity, while `Clone(Func<TLabel,TLabel>)` allows explicit deep-copy behavior for mutable reference labels. String-label regressions cover graph construction, edge labels, and graph/collision-result cloning for both baselines. Complete Windows and offline Linux suites pass 1,326/1,326 with no skips.

## Pinned Rust baselines

### Line API audit

The 0.8.0 line API surfaces (coefficients, signed distance, parameter queries, perpendicular and nearest-point helpers, intersections, clipping, Bézier conversion, angle, and side tests) have direct C# coverage. A version-comparison fixture also pins `PosForPoint` behavior: 0.3.1 uses the first varying line coordinate even when the probe has zero offset in that coordinate, while 0.8.0 skips to the next coordinate. Both baselines have a fixture for an upstream `WhichSide` quirk: the method documents `-1/0/+1`, but applies Rust `f64::signum()` and reports `+1` for a collinear point producing positive zero. Preserve these behaviors for compatibility unless a later API decision explicitly changes them.

| Baseline | Reference | Pinned source evidence | Notes |
|---|---|---|---|
| 0.3.1 | [`0.3.1`](https://github.com/Logicalshift/flo_curves/tree/0.3.1) | `fccd933942532562557be2a61a706ebc0a1f1888` | Git release tag exists. |
| 0.8.0 | [crates.io 0.8.0 release](https://crates.io/crates/flo_curves/0.8.0) | SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` | Exact archive is stored outside this target repo at `../../baselines/flo_curves-0.8.0.crate`; extracted under `../../baselines/flo_curves-0.8.0/flo_curves-0.8.0/`. No matching Git tag exists. Embedded `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; do not substitute 0.8.1. |

The archive was downloaded from static.crates.io, and its SHA-256 was independently checked against the crates.io API release metadata before extraction. The extracted baseline and archive are kept outside this target repository so Rust source is not copied into the C# repository. The full upstream Git clone remains unchanged.

## Responsibilities and major modules

flo_curves provides 2D geometry and cubic Bézier tools: coordinate traits and operations (`geo`), curve evaluation/subdivision/search/intersection/fitting, lines, arcs, path construction and arithmetic, plus debug helpers. The 0.8.0 baseline has a substantially expanded API, including 1D/3D coordinates, curve length and walking, nearest-point, rasterization/vectorization, and additional path operations. These responsibilities and module inventories must be rechecked against the pinned clones as porting proceeds.

## Initial source-code snapshot and QA scope

The supplied scope figures are an initial source-code snapshot and must be rechecked against the pinned baseline sources:

| Baseline | Production LOC | Test LOC | Reported tests |
|---|---:|---:|---:|
| 0.3.1 | 4,018 | 6,182 | 331 |
| 0.8.0 | 9,068 | 1,823 | 77 |

A static inventory at the pinned commits counted test attributes in both source and integration-test files. For 0.3.1 it found 58 inline and 273 integration tests (331 total). For 0.8.0 it found 77 inline and 613 integration tests (690 total); therefore the supplied count of 77 describes only inline tests, not the full Rust QA suite. Clean full `cargo test --offline` runs at Rust 1.100.1 discover 330 tests for 0.3.1 (all pass) and 694 for 0.8.0 (693 pass, one ignored), showing the static inventories undercount the discovered suite. Both baselines now pass on native Windows/MSVC; the exact 0.8.0 baseline also passes in the offline Linux container. Raw physical line counts are 8,939 across 63 `src/` files and 6,528 across 40 `tests/` files for 0.3.1; and 17,893 across 106 `src/` files and 14,629 across 67 `tests/` files for 0.8.0. Physical lines are not normalized production/test LOC. Exact-tag `cargo test --target wasm32-wasip1` passed all 330 discovered tests for 0.3.1. One of the 331 static attributes is in `tests/bezier/path/arithmetic_intersect.rs`, which is not declared by the test module tree and is therefore not discovered by Cargo. The full 0.8.0 Rust suite ran from exact source commit `59e235e20cf1d2de919d257a9eead53f49671128` (693 passed, one ignored).

Use each pinned Rust test suite as a behavioral reference. Translate assertions and fixtures into version-labelled C# tests, preserve numerical tolerances and degenerate cases, and compare outputs for algorithms with source-informed fixtures. Current C# coverage includes coordinate operations; cubic evaluation, subdivision, and reversal; derivatives, tangents, normals, bounds, sections, bounds-pruned search, curve-line/ray intersections, curve-overlap detection and recursive curve-curve clipping in both baselines; curve-feature classification and self-intersection in both baselines; and path segments, path-to-curve conversion, reversal, tight/fast path bounds, clockwise-orientation checks, path-line/path-path intersections, point containment, and line/cubic builders in both baselines. The 0.8.0 surface also covers mapping/offset, connected-curve construction, path-level closest-point queries, GraphPath construction/traversal/merge, cross-path collision splitting for overlapping circles while preserving original point slots, self-collision with shared-point and near-touching line fixtures, nearby-point merging, short-edge cleanup, one- and two-edge exterior gap healing, exterior path extraction, union/intersection/subtraction/cut, chain addition, recursive path-combine expressions, and full-intersection operations, edge kind/label mutation, propagation across non-branching runs, and line-versus-graph ray collisions with vertex, tangent, collinear-run, and branch filtering. The initial `PathLabel` ray classifier applies caller-supplied inside predicates to per-path signed crossing counts and orders coincident edge groups; ray collision tests also verify stable label ordering across duplicate edges from identical rectangles; tests cover single and disjoint perimeters, overlapping rectangles, and identical rectangles. Translated graph fixtures also cover proper crossing rectangles, disjoint paths, a shared endpoint, a self-crossing path, multiple crossings on the same edges in both directions, near-touching edges, connected edge-kind propagation, simple ray hits, glancing-corner suppression, convex and concave seam rays, self-intersection ray hits, tangent and near-tangent circle rays, exact vertex and forward/backward far-corner ray cases, all six pinned tiny-line ray cases (including long-coordinate and curved-boundary fixtures), collinear boundaries, and rays along crossing seams, and the pinned high-coordinate curved endpoint collision case that adds two edges. The x-axis bounding-box sweep tests pin exact self- and cross-set pair order for fully coincident bounds, partial maximum-X extents, and dense mixed-Y clusters; three- through six-path collision-order matrices are now covered and documented in docs/API_AUDIT_V080_PATH_FILL.md. GraphPath ray coverage now includes the pinned near-intersection doughnut ray, the upstream 3,607-sample doughnut sweep, and a supplemental 3,607-sample full-circle sweep. The upstream angle expression divides by 360 twice and therefore samples only a one-degree span; the separate full-circle test checks broader angular behavior. `edge_collision_count` is ported with square and pinned converging-curve fixtures. The 0.8.0 surface also has uneven/even/varying-step walking and nearest-point solving, plus the sampled-contour contract, `RayCastContour` clipping/scaling/rounding, boolean and byte bitmap contours, edge-coordinate encoding, and edge-cell scanning with the upstream 2×2 mask layout and y-major/x-major order; fractional-circle consistency checks and analytic circular distance-field fixtures pass, including row/column intercepts and offset grid sizes; 0.8.0 path contours now solve even-odd row/column crossings, suppress short duplicate joins, center paths with source-coordinate offsets, and support point queries, with circle and doughnut scan fixtures; the 0.8.0 one-dimensional marching-parabolas lower-envelope iterator now matches the pinned occlusion, duplicate-source, and distance fixtures; a duplicate-center/different-height degeneracy is documented upstream as only semi-deterministic. The two-pass 0.8.0 signed squared-distance raster now propagates inside/outside signs and exposes distance, point-membership, row/column span, and edge-scan queries; circle, rectangle, and thin-sliver source fixtures pass, including the upstream zero-distance boundary inclusion. the generic sampled signed-distance-field interface and path-based `PathDistanceField.FromPath`/`CenterPath` wrappers now connect that transform to path contours; circle values match analytic signed distances within 2 pixels and centered-path signs/offsets are covered. The 0.8.0 `MarchingParabolaDistanceField.FromPathRegion` and automatic four-pixel-border `FromPath` constructors now use pinned commit `59e235e20cf1d2de919d257a9eead53f49671128`; circle fixtures cover explicit and automatic bounds. The function-based F64 creator now samples row-major integer coordinates, exposes the source-compatible strict-negative contour adapter, and returns `double.MaxValue` outside the field; F32 and U8 sampled field storage now preserves the pinned double.MaxValue/127-offset semantics and strict-negative row spans; the analytic 0.8.0 circular distance field now covers signed distances, row/column intercepts, center offsets, centered placement, and span-derived edge scans; daub-union fields now cache row/column coverage, take the minimum overlapping distance, merge fractional spans, and expose CircularBrush placement; variable-radius curve/path brush sampling and distance-field/intercept-based stroke tracing now preserve the 3D radius channel, global bounds offsets, walk-section midpoint sampling, path-join de-duplication, and restored source-coordinate offsets; scaled contours and bilinear signed-distance scaling match the pinned multi-scale circle errors and tracing geometry/segment-count limits; ScaledBrush and both pinned variable-width brush cases also pass contour/smoothness checks; EdgesByScanlineIterator now groups ordered edge cells by consecutive scanline while preserving input order; the translated circular-brush stress cases cover smooth traces for counters 464–506 and 370–389, four contour edge scans, and the 300-daub doughnut distance trace. Further vectorization cases and the full crate API audit remain. U8 retains the Rust source unchecked flat-index access behavior. The upstream source appears to cross-apply x/y origins in `FromPathRegion` and passes unshifted paths from `FromPath`, which can crop asymmetric or nonzero-origin paths; this behavior is preserved pending differential review. Marching-squares sample loops, signed-distance zero-crossing interpolation, near-point cleanup, fitted distance-field paths, row/column intercept-refined coordinates, intercept-fitted paths, and sample-only contour-to-path fitting now have single-pixel/block, circle, and centered-chisel fixtures; the chisel samples remain within the pinned 0.01 path-distance tolerance. Chisel marching-squares edge spacing and intercept-traced points now meet the pinned 0.1-to-2.0 spacing bounds, and intercept-fitted chisel paths meet the Rust limits of <0.4 non-corner error, <1 corner error, and <32 curves. Circle row and column intercepts produce identical rounded raster pixels after matching the pinned circular-arc arithmetic order. Other coverage includes baseline-specific length estimators, direct 0.8.0 FatLine tests covering all four pinned clipping cases, source-derived straight-line endpoint and near-endpoint intersection tests, and exact identical/reparameterized overlap boundary fixtures. At that earlier checkpoint, the suite had 892 passing test cases and one skipped test (893 total), including translated 0.8.0 nearest-point fixtures `nearest_point_on_curve_9`, `_10`, `_11` (the 10,000-point grid), the root-finder and Newton far-away-point sweeps, loop-query checks against walked references, and `nearest_point_on_curve_newton_raphson_6`, plus the pinned self-intersection fixtures for both baselines. The 0.3.1 and 0.8.0 overlap modules' simple, reversed, known-positive/negative, and version-specific collinear fixtures are translated. The first nine dense clipping fixtures run against both versioned implementations, with the 0.3.1 endpoint matrix, off-center crossing, and near-end case also directly covered. Other translated clipping fixtures include `intersection_curve_5`, `intersection_curve_6`, `intersection_very_close_to_start_1`, and `solve_t_close_to_start`. The classifier tests cover pinned point, linear, arch, cusp, loop, non-loop, reversal, single/double-inflection, and degenerate cases across their relevant baselines. The clipping tests also compare forward/reverse intersection points against each other at the source's 0.02 tolerance. Upstream explicitly marks `find_intersection_on_line_end_to_end_3` as a TODO/failing case, and the `<=9` assertion for `intersections_with_nearby_curves_3` is commented out in Rust; these are recorded as upstream caveats rather than treated as required passing assertions. A prior 10,000-case differential check found no root-set mismatches at 1e-6 tolerance against roots-dotnet 0.0.6/0.0.8, but it exercised the previous enhanced backend and is not evidence for the current source-aligned quadratic/cubic port. The 0.8.0 direct quadratic tests now translate the published roots 0.0.8 crate fixtures; the former 18-case scaled matrix and non-finite rejection assertions came from the later Git tag source and were removed. The published roots 0.0.6 and 0.0.8 crate archives have identical reviewed quadratic/cubic formulas; the current v0.0.8 Git tag has a later scaled quadratic implementation not present in the crate archive. C# dispatch retains separate versioned call paths and follows the published dependency archive for each flo_curves baseline. Standard and stress polynomial-root corpora now cover 2,048 deterministic inputs across both published roots baselines; broader randomized distributions beyond these fixed families remain open. The current pinned-module differences are recorded in `docs/API_DIFFERENCES.md`; the full crate audit is not complete.

## Rasterization and vectorization 0.8.0 parity progress

The C# port includes supplemental `RangeContour`, `ColumnRangeContour`, and `RectRegion` utilities for interval-backed scanlines, two-axis contour accumulation, and rectangle-union slicing; these types are not present in the pinned Rust 0.8.0 crate archive and do not count as baseline API parity. Twenty-eight C#-authored checks cover range insertion/overlap and fractional offsets, row/column sampling, rectangle intercepts and boundaries, slices and contour sizes, empty/nonempty and complex region merges, bounding-box conversion, and axis-aligned transforms. These are supplemental behavior checks, not translations of Rust fixtures. The circle-distance-field translation includes all six pinned radius/offset sweeps (5,990 fields), the `<8` empty-scanline and exact edge-raster checks, unusual offsets, the radius-2345 fixture, and five circle-to-path geometry cases covering sample, intercept, and distance-field tracing. Daub-field tests cover source single-circle sample/distance traces, duplicate-circle tracing, and the pinned variable-radius brush intercept fixture. Marching-squares tests now cover all 14 pinned integration scenarios: isolated/diagonal components, filled regions and holes, circle-edge transitions and fit, an analytic sampled-distance circle, and the chisel sample/distance-field fixtures. Sampled-contour parity now includes the five pinned cell-shift cases, merge, and exact U8 edge-cell fixtures for a filled field, bordered field, and perimeter with a hole. The 0.8.0 brush-stroke stress translation now also checks the pinned counters 370–389 through path-based intercept tracing, alongside the curve and path distance-field pipelines. Continue auditing remaining source corner cases and the rest of the 0.8.0 vectorization modules. At that earlier vectorization checkpoint, the target suite had 897 passing tests and one skipped test (898 total); the full 0.8.0 Rust suite passed in Docker (693 passed, one ignored).

## GraphPath 0.3.1 parity progress

The C# 0.3.1 GraphPath baseline now has winding-preserving construction, append-only graph merge, point/edge enumeration, reverse-edge views, edge labels and kinds, kind reset and non-branching propagation, the pinned no-op `Round` operation, cross-path collision splitting, self-collision splitting, exterior path extraction, exterior gap healing, and a separate graph-ray collision pipeline. Thirty-eight focused graph cases cover constructor/traversal, merge slots, winding divergence from 0.8.0, mutation/rounding, rectangle and circle collisions, shared/disjoint paths, multiple hits on one edge, crossing/near-touching self-collision, cycle extraction, gap healing, sorted ray hits, exact/glancing vertices, branches, concave collinear runs, tiny-line geometry, long-coordinate offsets, tangent/near-secant circles, a curved-boundary ray, and the pinned 3,607-sample doughnut sweep; graph links are checked after splitting. Twenty-four focused arithmetic cases cover union, intersection, subtraction, chain addition, recursive combination, winding rules, nested contours, circle/doughnut operations, all rectangle winding combinations, shared vertices, ring/crossbar ray handling, self-intersecting cleanup, and source empty-input behavior. The collision implementation follows the pinned `path_collision.rs` pair traversal, endpoint filtering, close-hit tolerance, split ordering, and grid-bucket point joining. The ray implementation follows the 0.3.1 collinear-run, vertex, glancing, tangent, ordering, and winding-aware classification pipeline; broader arithmetic and ray differential fixtures remain. Keep these APIs under `FloCurves.V0_3_1` and preserve the separate 0.8.0 implementation.

## Dependencies and duplicated versions

The 0.3.1 manifest depends on `roots` 0.0.6 and older `itertools`/`smallvec` ranges. The 0.8.0 manifest depends on `roots` 0.0.8, newer ranges, and `ouroboros`. VTracer directly consumes flo_curves 0.8.0, while VisionCortex 0.9.3 brings in 0.3.1; those versions in turn require roots 0.0.8 and 0.0.6. Keep both flo_curves API and behavior baselines distinct. The C# code currently uses `FloCurves.V0_3_1` and `FloCurves.V0_8_0` namespaces for curve types and algorithm wrappers. Do not collapse shared-looking methods without comparing signatures, edge cases, and behavior. The official crates.io roots 0.0.6 archive SHA-256 is `84348444BD7AD45729D0C49A4240D7CDC11C9D512C06C5AD1835C1AD4ACDA6DB`; roots 0.0.8 is `082F11FFA03BBEF6C2C6EA6BEA1ACAFAADE2FD9050AE0234AB44A2153742B058`. Their published archive sources match for the analytical quadratic/cubic files reviewed. The exact crates.io archives are retained outside this target at `../../baselines/roots-0.0.6.crate` and `../../baselines/roots-0.0.8.crate`. The current upstream `roots` v0.0.8 Git tag includes a later scaled/Kahan quadratic solver absent from the published 0.0.8 crate; flo_curves 0.8.0 resolves the crate archive, so the C# baseline now follows that archive.

Known differences preserved in the current C# slice: 0.3.1 curve length estimation samples fixed parameter intervals up to (but not including) `max_t`; 0.8.0 uses adaptive full-curve length estimation with an error tolerance. Curve-line endpoint slop also differs: 1e-8 in 0.3.1 versus `SMALL_DISTANCE` (0.001) in 0.8.0. Other API differences still need inventory and tests.

## Licensing and attribution findings

Both pinned Cargo manifests declare Apache-2.0. The 0.8.0 source tree contains Apache license text; the 0.3.1 tree has no bundled license text, so its declared license metadata is recorded as source evidence rather than a separate legal interpretation. This target currently uses the Apache-2.0 license profile and carries `LICENSE` and `THIRD_PARTY_NOTICES.md`. Recheck copyright headers, notices, and any newly ported material against the actual source files as modules are added; escalate ambiguous provenance or terms for review rather than treating this plan as a legal conclusion.

## Proposed C# structure

- `src/FloCurves/Geometry/`: coordinate abstractions and geometry primitives shared only where source behavior supports sharing.
- `src/FloCurves/V0_3_1/` and `V0_8_0/`: versioned APIs and behavior.
- `src/FloCurves/Internal/`: implementation helpers that are not exposed as public compatibility API.
- `tests/FloCurves.Tests/`: xUnit tests organized by baseline and module.
- `FloCurves.slnx`: library and test projects.

## Current parity progress

Only the pinned 0.8.0 baseline exports path stroking; 0.3.1 has no stroking module, so this API is version-specific in C#. For 0.8.0, the pinned closed-loop regression and straight-path cap checks are translated. The published 0.8.0 archive exposes `LineCap` settings but leaves their non-butt behavior marked TODO in `stroke.rs`, so they are no-ops at this baseline; the newer checkout adds cap and closed-stroke behavior and must not be used as the 0.8.0 contract. A direct probe against the published archive also pins the join segment counts (8 bevel, 8 round, 9 miter) and the outer-corner points/controls. A self-crossing line-path cleanup case now has a full differential; broader curved-path combinations and more complex overlap-cleanup cases remain. Convex path filling uses version-specific option types and defaults: 0.3.1 `FillOptions` defaults to step 2 and fit error 1; its tracer begins at angular step 0.1 and updates the step to `atan(step / nearestDistance)` after sufficiently distant hits. In contrast, 0.8.0 `FillSettings` defaults to step 2, fit error 0.5, and minimum gap 5; its tracer uses four initial intervals and stack-based adaptive subdivision. Both select nearest forward hits within their versioned APIs and fit the sampled outline. The earlier 0.3.1 C# implementation incorrectly reused the 0.8.0 stack algorithm; it has now been replaced with the exact 0.3.1 incremental ray-stepping structure, and the 0.3.1 convex-circle regression passes. Concave tracing now handles long edges, escape rays, generated self-intersection hits, and minimum-gap repair; concave flood fill fits the outline and removes interior overlaps. All nine pinned convex/concave fill integration fixtures have C# translations, including sparse-ray and doughnut cases. Source audit correction: GraphPath exists at both pinned 0.3.1 and 0.8.0 baselines. The 0.3.1 port now includes its construction, traversal, collision splitting, exterior extraction/gap healing, signed ray-crossing classification, union/intersection/subtraction/cut/full-intersection/chain-add, recursive combination, and interior/overlap cleanup APIs. Rounded row/column circle pixels and centered-chisel contour constraints are also covered.

## Milestones

1. **Repository and baseline audit:** pin release commits, inventory modules, dependencies, API differences, tests, and license evidence. Baselines are pinned; API inventory and differences remain in progress.
2. **Foundational geometry:** coordinate primitives and operations, cubic basis evaluation, curve creation, reverse, subdivision, both length estimators, derivatives, tangents/normals, bounds, and curve sections. 0.8.0-only Coord3 and the 0.3.1-only axis-aligned bounds transform are exposed in their versioned namespaces; scalar f64 uses supplemental Coord1 adapters in both baselines; versioned bounds types and generic `IBoundingBox` contracts cover point-extrema, unions, and overlaps in 1D/2D/3D; both baselines expose versioned x-axis self-sweep and cross-set candidate operations using the pinned descending-max-X active set and LIFO collision order; and Space1D supports split regions, half-open point lookup, range lookup, and per-query data de-duplication; broader upstream fixtures and version-specific differences remain under review.
3. **Core curve algorithms:** compare the parameter solvers against both pinned roots versions; the four upstream 0.8.0 fat-line intersection fixtures now have direct Rust-parameter differential checks against both pinned versions, while broader curve-clip edge coverage remains. Curve-line/ray intersections, basic search, the nearest-point APIs present in both baselines (with translated fixtures currently in 0.8.0), curve overlap/clipping in both baselines, the upstream move_point deformation fixtures in both baselines are translated; the 0.8.0 sine-wave curve fixture now follows the source even-distance walk sampling and retains denser supplemental probes, while a separate path-distortion fixture checks start mapping; Schneider least-squares cubic fitting now preserves the 0.3.1 versus 0.8.0 reparameterization and batching differences, including 0.8.0 loop fitting. The 0.8.0 nearest-point root finder Newton intercept seed follows the pinned baseline-line x-intercept calculation. The line/nearest.rs::nearest_1 regression also compares the public nearest point with the source's dense parameter scan. Derivatives, tangents/normals, bounds, sections, parameter solving, basic bounds search, curve-line/ray intersections, and curve walking in both versioned namespaces have initial C# coverage; its translated walking fixtures are currently 0.8.0-only.
4. **Path and geometry surface:** path segments, builders, conversion, reversal, tight/fast bounds, clockwise orientation, and path-line/path-path intersections are implemented for both baselines with source-derived tests; versioned circle and circular-arc conversion to cubic curves and paths is now covered for both baselines; the 0.3.1 and 0.8.0 line fixtures have been translated into C# coverage for normalized and unnormalized coefficients, signed distance, perpendicular coefficients, nearest-point projection outside segment bounds, angle conventions, finite segment and line/ray intersections, reversed clipping, and segment-to-cubic conversion; these fixtures pass for both versioned APIs; both versions now have independent GraphPath APIs. The 0.3.1 graph preserves supplied winding during construction, then provides traversal/merge, collision splitting, exterior extraction/gap healing, and signed ray-crossing classification, plus path union/intersection/subtraction/cut/full-intersection/chain addition, recursive path combinations, and self-overlap cleanup. Twenty-seven focused arithmetic cases cover overlapping rectangles and circles, mixed winding, chain union, nested expressions/contours, doughnut operations, shared vertices, all rectangle winding combinations, ring/crossbar handling, self-intersecting cleanup, and source empty-input behavior; broader coincident-boundary and upstream arithmetic fixtures remain. The 0.8.0 graph additionally covers nearby-point merging, short-edge cleanup, its separate boolean implementations; additional 0.8.0 crossbar and arithmetic cases remain under audit. Complex ray-collision edge cases and the 0.3.1 feature-split offset and 0.8.0 LMS sampling, scaling, subdivision, and default offset APIs are implemented; the pinned 0.8.0 offset quality thresholds for cusp, overlap, resizing, movement, and ordinary curves are translated and passing; additional degeneracy checks and the broader line API review remain, along with rasterization/vectorization and other modules in baseline-specific order. The source-defined 0.8.0 zero-length line coefficients are now pinned: unnormalized coefficients are zero, while normalization yields NaNs despite the source doc comment promising zeros. The 2e-12 near-parallel ray divisor cutoff is also pinned. The full line API slice is not yet a complete compatibility audit.
5. **Parity review:** recheck the supplied source counts, run every feasible upstream suite at the pinned commits, complete translated behavioral tests, inspect numerical edge cases, and publish a module-by-module coverage report.

## Line edge-case parity

Zero-length line behavior is pinned for both baselines: unnormalized coefficients are `(0,0,0)`, while normalized coefficients are NaNs because the source divides that tuple by a zero magnitude, despite both Rust doc comments promising zeros. The 0.8.0 ray/ray helper's rejection threshold for divisor magnitudes at or below `2e-12` is also pinned. Both C# versions now use the source-equivalent finite line-intersection operation without a separate segment alias; the 0.3.1 namespace also excludes the line/ray and ray/ray helpers added by 0.8.0. The 0.3.1 coefficient functions now return named tuples as in Rust, while 0.8.0 keeps its `LineCoefficients` type; nearest-point/position and angle members stay exclusive to 0.8.0. The broader line API audit remains open.

## Point-solving API parity

Both published `roots` baselines implement cube root as signed `powf(1/3)`. A Windows .NET experiment replacing the C# `Math.Pow` expression with `Math.Cbrt` failed 5 of the 24 focused point-solver tests, so the source-shaped `Math.Pow` implementation remains. Native Windows Rust outputs are now available for the pinned random and scale/offset corpora; both Rust baselines themselves differ slightly between Linux and Windows. The C# tests select host-matched fixtures instead of bypassing the affected cases. No algorithm workaround is applied for these measured platform differences; broader numerical fuzzing remains necessary.

The 0.3.1 Rust baseline exposes `solve_curve_for_t(curve, point)` with a fixed `SMALL_DISTANCE * 50` tolerance. Its C# namespace exposes the matching generic `BezierAlgorithms.SolveCurveForT` wrapper; the 0.8.0 namespace keeps its accuracy-taking axis solver, while both `Curve.TForPoint` methods use their source default tolerance. Scalar root fixtures, direct comparisons against the respective published `roots` archives, the pinned `solve.rs` cases, a fixed-seed 1,280-query monotone-curve matrix per baseline, generic custom-curve checks, and a 39-pair by six-sample scale/offset matrix per baseline cover point solving. The monotone and scale matrices compare against the pinned source at 1e-10 tolerance. A second deterministic xorshift corpus contains 512 non-monotone, near-threshold, off-curve, and near-endpoint queries per baseline across scales 1e-8 to 1e20 and offsets -1e15 to 1e15. The 0.3.1 corpus is sourced from tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; 0.8.0 uses the checksum-verified crate archive listed above. Each Rust solver corpus has identical generated inputs on Linux and Windows, but Rust output differs on 11 of 512 rows per baseline: ten values shift slightly and remain within 1e-10, while case 511 is `t≈0.9999999` on Linux and `None` on Windows. Each scale matrix has identical 234 inputs across hosts and four Rust output differences; the scale-1e20 case 18/sample 0 is `None` on Linux and approximately `0.01` on Windows. C# selects the Windows Rust fixtures on Windows and the Linux fixtures on Linux for both corpora and baselines; macOS has not been validated and currently falls back to the Linux fixture. The focused Windows comparisons pass without skipping any rows. The Windows Rust oracles used exact flo_curves sources and exact roots 0.0.6/0.0.8; to work offline they used cached semver-compatible remaining dependencies (the 0.8.0 temporary copy omitted Criterion and regenerated the lockfile because crates.io DNS was unavailable). The Windows fixtures, hashes, and provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. A previous Linux .NET 8.0.34 / Debian 12 run matched all 512 Linux rows for both baselines. A one-step Bernstein-Newton refinement experiment was rejected because it introduced 73 and 72 false `Some` results in the 0.3.1 and 0.8.0 Linux corpora, respectively. This documents measured host-dependent libm results, not an unresolved mismatch for the tested corpora. Direct polynomial-root QA has a standard 1,024-case deterministic corpus (512 quadratic, 512 cubic) compared with both published `roots` archives. A second stress corpus adds 1,024 cases with independent coefficient exponents, disparate and near-repeated roots, and zero-leading/depressed/normalized dispatch; root counts are checked for every stress row, and values are compared when normalized polynomial residual is at most 1e-10. Standard comparison uses 1e-10 relative / 1e-14 absolute tolerance; stress comparison uses 1e-9 relative / 1e-14 absolute. Wider randomized distributions and solver fuzzing remain open.

## Pre-divided GraphPath vertex intersections

The pinned 0.8.0 `graph_path_tests.rs` cases `collision_at_same_point`, `collision_exactly_on_edge_src`, and `collision_exactly_on_edge_tgt` now have C# regressions. Together they cover a collision vertex already present in both input graphs, only the source graph, or only the target graph. The tests verify the four intersection nodes, their adjacent endpoint topology, and the source allowance for one orphaned duplicate point.

## Bounding-box sweep tie-order parity

The 0.8.0 GraphPath collision search now reuses the public sweep implementation, removing a separate stable tie insertion that differed from Rust's `Vec::binary_search_by` active-edge placement. Candidate edges are ordered by Rust-compatible total comparison on minimum X. Equal-maximum-X fixtures pin pair sequences for self-sweep and cross-set sweep with fully coincident bounds, mixed maximum-X extents, and overlapping or disjoint Y spans. The pinned `self_collide_divides_lines_1` and near-touching `_2` fixtures check the two appended collision points in exact Rust order, including the close intersection coordinates, in addition to graph edge counts. Cross-path rectangle fixtures now pin the four appended intersection nodes in exact Rust order for both matching and opposed edge directions; a direct probe against the 0.8.0 crate archive confirmed the opposed-direction ordering. GraphPath regressions also retain both directed edges along a partially shared line segment, including the pinned collinear-cubic overlap whose endpoints require collision splitting. Supplemental non-collinear cubic subcurve overlaps now pass against the exact 0.8.0 Rust source for reversed binary-parameter boundaries, same-direction non-binary boundaries, and reversed non-binary boundaries; the last case compares all graph point slots and edges against native Windows/Linux outputs. Triple-identical rectangles pin the 12-point/12-edge tie-cluster order, and four sequentially collided identical rectangles now pin the exact 16-point/16-edge order against the published 0.8.0 archive. A three-path case with tied minimum-X values and differing extents now pins a 17-point/26-edge graph against identical Windows/Linux Rust outputs. Broader irregular graph-level tie clusters and other non-collinear parameterizations remain to test.

## Curve flatness parity

The 0.8.0 source exposes `BezierCurve2D::flatness()` as the maximum absolute signed distance of the two control points from the endpoint baseline. `CurveGeometryExtensions.Flatness` now provides the corresponding 2D-only API, with both pinned line-flatness fixtures translated into tests. Inspection of the pinned 0.3.1 `src/bezier/curve.rs` confirms that baseline does not expose this method, so the API remains version-specific. The C# suite currently has 897 passing tests and one skipped test (898 total).

## Adaptive curve-length parity

The 0.8.0 `length.rs` fixtures now all compare adaptive curve length against 1,000 unevenly walked chord sections: the stationary point and four pinned cubic curves. The point case also retains the source's near-zero length bound. The C# suite currently has 897 passing tests and one skipped test (898 total).

## Near-aligned path arithmetic parity

The 0.8.0 `exterior_paths_ordering.rs` regression fixtures are translated using the source's fixed xorshift seed and 120-point narrow jittered spike. Both addition against the tall rectangle and subtraction against the cutter assert a nonempty result, exercising exterior-loop reconstruction after boolean operations.

The 0.8.0 `arithmetic_add.rs::remove_interior_for_ring_with_cross_removes_center` fixture is now translated with its concentric rings and crossing horizontal/vertical crossbars. The C# cleanup returns one path with the same four outer-circle endpoints within the source tolerance; this closes one of the previously open crossbar cases.

The 0.8.0 `arithmetic_add.rs::add_two_overlapping_circles_with_one_reversed` fixture now has its own version-specific translation: one input circle is reversed, and the union checks two unique vertices on each source circle plus the two shared intersections.

The 0.8.0 `arithmetic_add.rs::add_two_overlapping_circles_via_combination_chain` fixture now exercises `PathCombination` with the same six boundary-vertex assertions as direct path addition, verifying that the recursive combination route preserves the source result.

The pinned 0.8.0 arithmetic_add.rs cases add_circle_inside_circle and add_two_non_overlapping_circles verify that nested addition keeps only the outer boundary and disjoint addition returns two loops.

The pinned 0.8.0 arithmetic_add.rs::add_two_close_circles fixture verifies that the large, nearly tangent circles produce one union loop whose vertices remain within the Rust tests 10-unit radial tolerance.

The direct path_add case add_two_overlapping_circles_further_apart now checks the exact four/four/two per-circle and shared-vertex counts, complementing the existing chain-add case.

The pinned 0.8.0 arithmetic_add.rs::add_two_very_close_circles fixture now requires exactly one loop and checks every output point against the first circle using the Rust 0.1 radial tolerance; the identical-circle fixture also matches the source four-point result.

The pinned 0.8.0 rectangle_add and rectangle_add_graph_path cases now verify the eight-point union boundary order and the 12-edge collision graph for the same overlapping rectangles.

The pinned 0.8.0 remove_interior_points_basic case now checks the complete five-point output set, and remove_overlapped_for_ring_with_crossbar_in_space checks the three retained loops. The remove_overlapped_for_ring_does_not_remove_center fixture also checks that both nested ring point sequences survive in order. The remove_interior_from_circle_removes_nothing case now verifies an unchanged single-circle boundary.

The 0.8.0 `arithmetic_add.rs::add_series_of_circles_via_combination_chain` fixture now verifies that four overlapping circle operands recursively combine into one output loop.

## 0.3.1 rectangle subtraction parity

The pinned `arithmetic_sub.rs::cut_corners` fixture is translated with its exact rectangle coordinates and ordered six-vertex result contour, including the clipped corner's two intersection points.

## 0.3.1 complex self-overlap parity

The `arithmetic_complicated_paths.rs::remove_interior_points_1` (with and without the explicitly marked failing section), `_3`, `_4`, `remove_interior_points_complex_2`, and `remove_interior_points_complex_2_without_healing` cubic-path regressions are translated with their pinned control points and endpoint data. They verify nonempty cleanup results; `_3` checks three exterior loops and the endpoint-continuation invariant, while the complex-2 no-healing variant checks one loop and that invariant without applying gap healing. The active Rust complex-2 cleanup test asserts a nonempty result, which the C# counterpart also checks. The Rust repeated-self-collision stability check is commented out: its source comment records that extra points are currently generated, so the C# port does not treat idempotence as a passing baseline requirement. The source calls out `_1` as a prior zero-output failure and `_3` as a missed-collision failure from a separate application.

## 0.3.1 graph arithmetic stability

The `arithmetic_add.rs` graph cases now cover repeated self-collision stability for a self-intersecting polygon and the pinned overlapping-rectangle graph collision that produces twelve edges.

The pinned 0.3.1 `arithmetic_add.rs` circle-union cases now additionally cover the source's reversed-winding overlapping circles and its wider overlap at centers 5.0 and 12.9, checking the exact per-circle and shared intersection endpoint counts. The full C# suite currently has 897 passing tests and one skipped test (898 total).

The pinned 0.3.1 `arithmetic_sub.rs::subtract_circles` case now checks the exact source-circle arc counts in the one-loop difference of overlapping circles. The full C# suite currently has 897 passing tests and one skipped test (898 total).

The pinned 0.8.0 `arithmetic_sub.rs` now has C# cases for `create_doughnut_1` through `_4` (all four subject/cutter winding combinations), `erase_all`, `subtract_from_self_circles`, `subtract_from_self_rectangles_1` through `_6`, `subtract_rect_1_a` through `_3_b`, and both `subtract_triangle_from_partial_circle` cases. The latter use the exact near-coincident cubic controls, check one output loop, and verify the graph ray classifies every hit edge as interior. The rectangle cases cover every winding pair, the two multi-contour orders, and the source loop-count variants. The full `subtract_permutations_1` and `_2` grids are translated (256 and 320 start-point/winding combinations); all assert the pinned loop counts, and the first grid also asserts four segments per loop. `subtract_center_overlapping` covers its 192 path/winding permutations, and `subtract_chequerboard` runs all eight outer-square rotations/windings with 50 sequential cuts each and checks ten ray crossings per row and column. These translated cases pass. The full C# suite now has 897 passing tests and one skipped test (898 total). Source commit: `59e235e20cf1d2de919d257a9eead53f49671128`.

That pinned 0.8.0 source commit's `arithmetic_intersect.rs::full_intersect_two_non_overlapping_circles` is translated with two radius-4 circles ten units apart. The test asserts no intersecting loop and one four-segment exterior remainder from each input.

The same source file's `full_intersect_interior_circles_2` fixture is translated with the smaller circle as the first input. It verifies one shared intersection, no first-input exterior loop, and two second-input exterior loops.

The pinned 0.8.0 `arithmetic_intersect.rs::full_intersect_two_fully_overlapping_circles` case verifies one shared circle path and no exterior remainder from either input.

## First-phase non-goals

- Do not port VTracer or VisionCortex integration into this repository yet.
- Do not merge 0.3.1 and 0.8.0 into one behavior surface or discard either version.
- Do not optimize before correctness and behavioral coverage are established.
- Do not add implementation back to either upstream repository.
- Do not expand or change licensing without reviewing the affected source provenance and notices.

## 0.8.0 line fixture parity audit

The pinned 0.8.0 Rust line tests for coefficients/projection, axis-aligned queries, perpendicular lines, line/ray intersections, rectangle clipping, nearest points/parameters, angles, and line-to-Bezier conversion now have corresponding C# assertions grouped by fixture family. The horizontal and vertical `pos_for_point` fixtures are explicit (`t = 0.5`) in `LineV080Tests`; nearest and angle fixture families are in `LineRustFixturesV080Tests`, while coefficient queries, perpendicular projection, intersections, and clipping are in `LineExtendedV0_8_0Tests`. The 0.3.1 line suite has corresponding coefficient, distance, finite intersection, clipping, and line-to-Bezier checks. This is fixture coverage, not a claim of exhaustive API or edge-case equivalence; the broader API difference inventory remains open.

## 0.8.0 rasterize/vectorize API boundary

The pinned Rust `bezier::rasterize` and `bezier::vectorize` modules export distinct APIs. The C# 0.8.0 surface and source folders now mirror that split: path rasterization and distance-field creation are under `V0_8_0.Rasterize`; sampled contours, brushes, contour tracing, scanline/edge iterators, and sampled distance fields are under `V0_8_0.Vectorize`. `RangeContour`, `ColumnRangeContour`, and `RectRegion` are helper additions absent from both pinned crates and now live under `Supplemental.V0_8_0.Vectorize`. The 0.3.1 supplemental adapters remain outside the 0.3.1 baseline namespace. Full suite after the API namespace correction: 897 passed, 1 skipped (898 total).

## Latest parity run: 0.8.0 graph self-collision and ray casting

Compared `GraphPath::self_collide` with the published `flo_curves` 0.8.0 crate and corrected the C# self-collision path to discard edge-end hits (either parameter at or above 1.0) while allowing the adjacent edge pair to handle shared endpoints. Previously, those hits were reassigned to successor edges, creating one extra graph edge in the pinned tricky-path fixture. Added two regressions translated from `src/bezier/path/graph_path/test.rs`: the difficult ray returns eight hits both before and after self-collision; the post-collision graph has 88 points and 130 edges, and midpoint-normal rays across its edges total 766 intersections with every count even. Both focused tests pass. Full C# suite: 916 passed, 1 skipped (917 total).

## Latest parity run: remaining 0.8.0 GraphPath ray fixtures

Added C# translations of the published `graph_path/test.rs` overlapping-rectangle fixed-ray case and the looped-rectangle per-edge midpoint-normal sweep. Both preserve the source assertion that collision counts are even after `self_collide(0.01)`. The C# suite passes 918 tests; one test is skipped (919 total). The remaining `find_gaps` source test exercises a private helper; equivalent gap healing is covered through the target’s public `HealExteriorGaps` tests, while direct private-helper fixture parity is not claimed.
## Windows-host Rust baseline validation

After Visual C++ tools were installed, the exact published flo_curves 0.8.0 crate archive compiled with MSVC and its 77 inline Rust unit tests passed on Windows (`cargo test --lib`: 77 passed, 0 failed). To run offline, this validation used a temporary copy of the archive, omitted only the Criterion benchmark dev-dependency, and regenerated its lockfile against cached semver-compatible dependencies; the host could not resolve `index.crates.io`, so this is a native-host source validation, not an exact published-lock dependency run. The archive and upstream Git checkout were not modified. The exact-lock/full-source Rust test result remains the separately recorded Docker run above; keep the Windows native run as supplemental cross-host evidence.
## Latest parity run: 0.8.0 Space1D randomized coverage

The published `geo/space1.rs::random` test performs 2,000 seeded rounds with 10–99 randomly generated ranges per round and checks the region-count lower bound, nonempty/non-overlapping regions, point lookup, range coverage, and complete data retrieval. The C# counterpart now runs 2,000 rounds (seed 148902) and uses the same interval-count and coordinate/length ranges while retaining the independent naive-membership assertions. Focused Space1D tests pass (4/4); the full C# suite passes 918 tests with 1 skipped (919 total). The generated values use .NET `Random`, so this expands property coverage but does not claim byte-for-byte reproduction of Rust `StdRng` inputs.

## Latest parity run: host-specific point-solver oracle validation

Ran the exact 0.3.1 Git-tag source and published 0.8.0 crate source natively on Windows using the same generator inputs as the Linux Rust fixtures. All 512 random inputs and all 234 scale/offset inputs matched exactly across hosts for both baselines. Rust itself differs on 11 random outputs and four scale-matrix outputs per baseline; the C# point-solver tests now choose the host-specific oracle instead of exempting the endpoint and scale-1e20 queries. Both focused random-oracle and scale-matrix comparisons pass on Windows. Full C# suite: 919 passed, 0 skipped. The offline Rust runs used exact `roots` baselines, cached compatible other dependencies, and no modifications to either pinned source.

## Reverse-direction repeated path intersection

Enabled the 16-slice reverse-direction PathFullIntersect stress test after it passed on Windows (.NET 8). The test checks each shared slice, both exterior remainders at each cut, and final radial bounds; no production change was needed. The full suite now passes 919 tests with no skips. The exact Git source commit `59e235e20cf1d2de919d257a9eead53f49671128` contains this fixture as `repeatedly_full_intersect_circle_reverse_direction`, marked `#[ignore]` upstream with a comment citing a known GraphPath ordering defect. Running it explicitly from an isolated archive of that exact commit on Windows passed (1 passed, 0 failed); Cargo resolved cached semver-compatible dependencies offline and used the exact `roots` 0.0.8 release. The C# translation passes the same 16-step geometry assertions. The upstream checkout and ignored attribute were not changed.


## Windows full-suite validation of the pinned 0.8.0 Git source

Exported commit `59e235e20cf1d2de919d257a9eead53f49671128` into a temporary directory and ran `cargo test --offline -- --include-ignored` under the installed MSVC x64 toolchain. All 694 tests passed: 77 library unit tests, 584 `bez` integration tests, 7 bounds tests, 9 coordinate tests, 1 README test, 9 sweep tests, and 7 doc tests. The upstream-ignored reverse-direction full-intersection test passed when included. Cargo resolved cached semver-compatible dependencies offline and used the exact `roots` 0.0.8 crate. This validates the pinned source and tests on Windows, but does not reproduce the published crate's exact locked dependency graph. The upstream checkout was not changed.
## Generic line API audit

Compared the exact 0.8.0 `src/line` exports and trait methods with the C# line namespaces. Public operations are represented, including generic `ILine` interpolation/parameter lookup, generic line-to-curve factories, coefficient and 2D blanket operations, finite line/ray intersections, ray/ray intersection, and bounds clipping. Added tests using custom line types (not the built-in `Line<TPoint>`) for both baselines. They verify default interface interpolation and each version's distinct `PosForPoint` component-selection rule, 2D signed distance/nearest-point/angle operations, generic intersection and clipping, and generic Bézier conversion. Focused tests pass (2/2); the complete C# suite passes 921 tests with no skips. This closes the line export/signature audit; numerical edge-case and cross-platform behavior review continues.
## Windows Rust curve-fitting differential coverage

Added a direct output corpus for `fit_curve` at both pinned baselines. Four deterministic inputs cover a hand-authored arch, a sampled S-curve, 201 polynomial samples crossing the versions' distinct batch-size boundaries, and repeated adjacent points. The tests compare every fitted segment's start, controls, and end against native Windows Rust output within a scale-aware 5e-9 tolerance. Both baseline-specific oracle tests pass (2/2), and the full C# suite passes 923 tests with no skips. Oracle source, commit/dependency provenance, and fixture hashes are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. Windows and Linux Rust produced value-identical outputs for both baselines. macOS has not been validated. No C# production algorithm change was needed.
## 12-pair curve-curve clipping differential — 2026-12-06

Expanded the direct Rust oracle from the four named 0.8.0 clip fixtures to all 12 pairs in the pinned curve-curve clip test corpus. Each pair is checked in forward and reverse order against both Rust baselines, for 48 ordered comparisons plus a direct overlap regression. The corpus passes 25/25 focused C# checks, and the complete suite passes 956/956 with no skips on Windows (.NET 8) and Linux (.NET 8); macOS remains unvalidated.

The differential led to three baseline-fidelity corrections: line coefficients now follow the `roots` crate's dominant-axis construction and normalization order; perpendicular fat-line construction follows Rust's midpoint and half-offset arithmetic; and the short-linear-section midpoint fallback is enabled only for 0.8.0, where Rust introduced it. The legacy shared-start fixture is asymmetric in the source: both Rust baselines report zero forward hits and one reverse hit. The fixture expectations now preserve that result. Another near-tangent fixture intentionally differs by baseline: 0.3.1 reports no hit while 0.8.0 reports one; keep these behaviors separate until an API and behavior review justifies otherwise.

Host-specific oracle CSVs are retained for Windows and Linux because several parameters differ by up to approximately 1.3e-14 between Rust hosts. The test compares ordered parameters within 1e-6 and verifies geometric separation within the source accuracy. Fixture inputs and generator provenance are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; the upstream checkout was not modified.
## 96-pair curve-curve clipping differential — 2026-12-06

Expanded curve-curve clipping QA with 96 deterministic input pairs spanning unrelated random cubics, small translated near-overlaps, and tiny cubics around a shared center. Each pair runs in forward and reverse order against both pinned Rust baselines, for 384 ordered C# comparisons. The input rows were generated with .NET `System.Random` seed `260612`; the saved input CSV is the canonical corpus. Per-host Rust oracle output is stored separately because floating-point values vary slightly by host.

The focused Rust-oracle test class passes 217/217 checks on Windows. The full Windows .NET 8 suite passes 1,148/1,148 with no skips. The prior full Linux suite passed 956 tests; this expanded corpus has not yet been rerun on Linux because the Docker Desktop Linux engine is unavailable in the current session. The Rust oracle outputs were already generated on Windows and Linux: hit counts agree between hosts for both baselines, and parameter values differ by at most approximately `7.61e-15`. The 0.3.1 and 0.8.0 baselines differ in hit count on four directed rows, so baseline-specific expected outputs remain separate. C# comparisons retain the `1e-6` ordered-parameter tolerance and source-accuracy point-separation assertion. macOS remains unvalidated.

See `tests/FloCurves.Tests/Fixtures/Generators/README.md` for inputs, oracle files, provenance, and measured host/version differences. This is broader differential evidence, not exhaustive proof of floating-point equivalence. No upstream checkout was modified and no commit or push was made.

## Offset curve Rust differential — 2026-12-06

Added exact-source offset-output checks for both versioned algorithms. Four inputs cover parallel endpoint normals (a line-like cubic), a broad arch with varying offsets, an S-curve requiring legacy unsafe subdivision, and a closed degenerate loop. The requested offset varies linearly from 3 to 17.

The 0.3.1 feature-split `offset` is compared with the exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` using `roots` 0.0.6. All returned segment counts and eight control-point coordinates match; finite coordinates use a 1e-6 tolerance. In the loop case, both Rust and C# produce NaN control coordinates in the first two segments, and the test explicitly checks that source behavior rather than filtering it away.

The 0.8.0 baseline is compared with the published crate source commit `59e235e20cf1d2de919d257a9eead53f49671128` and `roots` 0.0.8. All four APIs (`offset`, `offset_scaling`, `offset_lms_sampling`, and `offset_lms_subdivisions`) match segment counts and control coordinates within 1e-6. Oracle generators, fixture hashes, and exact source provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

The two focused oracle tests pass, and the full Windows .NET 8 suite passes 1,150/1,150 with no skips. This is a Windows-only targeted differential: randomized offset fuzzing and Linux/macOS offset output checks remain open. The Linux Rust oracle outputs from the prior curve-clipping corpus are unaffected; Docker's Linux engine remains unavailable for expanded C# runs. The pinned upstream checkout was not modified, and no commit or push was made.

## Seeded randomized offset differential — 2026-12-06

Added a reproducible 48-curve corpus with three groups of 16 inputs: independently random cubic controls, broad arches, and S-curves. Inputs use .NET `System.Random` seed `260612`; the PowerShell generator reproduces the checked-in input CSV byte-for-byte. Each curve has independent initial/final offsets in [-10, 10].

The exact 0.3.1 Rust feature-split oracle emitted 173 segments across the corpus. The exact 0.8.0 offset, scaling, explicit LMS sampling, and adaptive LMS subdivision oracles emitted 2,177 combined segments. Both baseline-specific C# tests compare segment count, ordering, and all eight control coordinates per segment; finite values use 1e-6 tolerance and non-finite values are checked explicitly. Both tests pass on Windows. The earlier targeted corpus additionally covers all four 0.8.0 offset APIs.

Input and output hashes, generators, exact-source provenance, and corpus shape are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The full Windows .NET 8 suite passes 1,152/1,152 with no skips. Linux/macOS offset differential runs and wider randomized distributions remain open; Docker's Linux engine is inaccessible in this session.

## Pinned Rust baseline suite rerun — 2026-12-06

Ran the complete 0.3.1 Git-tag test suite from an isolated `git archive` export on Windows/MSVC with `cargo test --offline`: 330 passed, 0 failed. The source uses exact `roots` 0.0.6; other dependencies were resolved from the offline cache because the tag has no committed lockfile.

Ran the complete 0.8.0 source suite from pinned commit `59e235e20cf1d2de919d257a9eead53f49671128` on Windows/MSVC with ignored tests included: the full retry passed 694 tests (77 unit, 584 `bez`, 7 bounds, 9 coordinates, 1 README, 9 sweep, and 7 doc tests). The first full attempt had one failure in `circle_path_from_contours`; that test's own comment describes its error as semi-random due to hash-table ordering. An isolated rerun passed, followed by a complete passing retry. No source changes were made. The exact `roots` baseline was used, with remaining dependencies selected offline from the local cache.

## 0.8.0 offset-crossbar arithmetic output differential — 2026-12-06

Added a direct translation of `arithmetic_add.rs::remove_interior_for_ring_with_offset_crossbar_removes_center_2` from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The fixture places the offset crossbar endpoint exactly at x=4.0, where the prior x=3.8 case does not touch the outer circle boundary. An isolated Rust oracle confirms that path removal yields one 12-segment path. C# matches the exact ordered start/control/end coordinates for all 12 segments within 1e-6. This avoids assuming that the output retains the original four-segment circle representation.

The focused test passes, and the full Windows .NET 8 suite passes 1,153/1,153 with no skips. The oracle generator and fixture hash are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; the upstream checkout was not modified.

## 0.8.0 overlapping-crossbar path output differential — 2026-12-06

Strengthened the existing translation of `arithmetic_add.rs::remove_overlapped_for_ring_with_overlapping_crossbar` at pinned 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The Rust oracle records all five ordered output paths, each path's start and segment count, and every segment's start/control/end coordinates. C# matches the complete topology and coordinates within 1e-6. The previous test checked only that five loops were returned.

The oracle generator and fixture checksum are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; no production algorithm change or upstream modification was required.

## Windows/MSVC parity checkpoint — 2026-12-06

With the Visual C++ desktop workload installed, ran `cargo test --manifest-path C:\Code\Temp\flo-curves-0.8.0-source-tests-20261206\Cargo.toml -- --test-threads=1` from an isolated export of pinned 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`. Every default Rust test target, including doc tests, passed on Windows/MSVC; the contour conversion case that had varied with hash-table order passed in this run. The separate full run with ignored tests included is recorded above. This validates the Windows linker path against the pinned source without touching the upstream checkout.

Then ran `dotnet test tests\FloCurves.Tests\FloCurves.Tests.csproj --no-restore --verbosity minimal` on Windows/.NET 8: 1,153 passed, 0 failed, 0 skipped. At the time of this Windows-only checkpoint, cross-platform validation remained open; subsequent Linux results are recorded below.
## Linux cross-host baseline checkpoint — 2026-12-06

Ran the full C# test suite on Linux x64 in `mcr.microsoft.com/dotnet/sdk:8.0`: 1,153 passed, 0 failed, 0 skipped. The container received the target tree as a read-only bind mount, copied it to a disposable container directory, restored from the host NuGet cache, then built and tested the copy. The target worktree was not used as a build directory.

Ran the exact 0.3.1 Git-tag source suite in `rust:1.100.1` on Linux with `--offline` and no network: 330 passed, 0 failed. Cargo used the pinned `roots` 0.0.6 and cached semver-compatible remaining dependencies. Ran pinned 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` with ignored tests included: 694 passed, 0 failed. Cargo used `roots` 0.0.8 and cached dependencies. Both source exports were read-only bind mounts copied inside disposable containers; neither upstream checkout was modified.

The Windows C# full run at this same 1,153-test state also passed with no skips. Linux host validation now covers the complete current C# suite and both Rust baseline suites. macOS host behavior remains unverified; no macOS runner was available locally.

## Expanded point-to-parameter differential — 2026-12-06

Expanded the fixed-seed Rust oracle from 512 to 2,048 queries for each flo_curves baseline. The four modes still exercise exact curve points, points offset within and outside the acceptance threshold, and near-endpoint parameters across scales `1e-8` to `1e20` and translations up to `±1e15`. The generator accepts a count argument and preserves the original 512-case prefix.

Generated separate 0.3.1 and 0.8.0 outputs natively on Windows/MSVC and in offline Linux Rust containers; the exact pinned Rust source and roots baseline were used for each. Host-specific output files are checked in because Rust's floating-point results differ on some queries. Fixture hashes and the exact generator workflow are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

Both C# oracle tests pass on each host (2/2 focused tests per host). The full .NET 8 suite passes 1,153/1,153 on Windows and Linux with no skips. No production algorithm change was required. Larger adversarial distributions and macOS output comparison remain open.
## Randomized difficult-curve fitting differential — 2026-12-06

Added 48 deterministic curve-fitting cases (2,532 input points) shared by both baselines. The cases include wavy cubic samples, random walks, reversing/looping x coordinates, cusps, sharp alternating samples, and repeated points, with varying sample counts, scales, and scale-relative error limits. Rust oracle outputs include every returned segment and all start/control/end coordinates: 1,926 rows for 0.3.1 and 1,855 for 0.8.0. Each baseline's native Windows and Linux oracle files are byte-identical. Input and output checksums plus the reproducible generators are recorded in tests/FloCurves.Tests/Fixtures/Generators/README.md.

The differential found a source-order mismatch in the shared fitter's b1 basis term: C# evaluated 3*t*(1-t)*(1-t) left-to-right while Rust groups (1-t)^2 first. The C# expression now follows the pinned Rust operation order. The added corpus passes both baseline-specific C# comparisons on Windows and Linux, including an upstream NaN-control result. Full .NET 8 suites pass 1,155/1,155 on both hosts with no skips. Broader adversarial curve-fit families and macOS remain open.
## Windows/MSVC source-oracle rerun — 2026-12-06

After installing the Visual C++ desktop workload, reran both exact Rust source baselines with `cargo test --offline` in the Windows/MSVC developer environment. The 0.3.1 tag source (commit `fccd933942532562557be2a61a706ebc0a1f1888`) passed 330 tests with no failures. The 0.8.0 baseline (source commit `59e235e20cf1d2de919d257a9eead53f49671128`) passed 694 tests total: 693 passed and one upstream test remained ignored. These runs used isolated source exports under `C:\Code\Temp`; neither upstream checkout was changed.

This verifies that both pinned Rust oracle suites compile and run natively with the installed Windows linker. It does not by itself establish C# parity for every upstream behavior; existing differential fixtures and the Windows/Linux C# test runs remain the evidence for covered C# behavior. Wider arithmetic/collision coverage and macOS validation remain open.
## 0.8.0 overlapping-doughnut union differential — 2026-12-06

Upgraded the existing `add_two_doughnuts` translation from a four-path count assertion to an exact output comparison against the pinned Rust 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8. Native Windows/MSVC and offline Linux Rust oracles return four ordered paths with 24 total segments; a few values differ at floating-point roundoff. C# selects the host-specific fixture. The C# test now checks each path's order and start, segment count, and all segment start/control/end coordinates within `1e-6`; the focused comparison passes.

The generator, fixture checksum, and provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The complete .NET 8 suite passes 1,155/1,155 with no skips on both Windows and Linux using host-specific outputs. This closes one output-level arithmetic overlap case; broader overlap and cross-path collision sweeps remain open.

## 0.8.0 two-doughnut full-intersection differential — 2026-12-06

Strengthened `arithmetic_intersect.rs::full_intersect_two_doughnuts` with native Windows/MSVC and offline Linux Rust oracles from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128` and `roots` 0.0.8. The fixture contains the two shared loops plus six exterior loops for each input. The C# test compares all 14 ordered paths, their segment counts, and all 40 segments' start/control/end coordinates within `1e-6`; the focused comparison passes.

Fixture provenance and the native Windows/Linux checksums are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The complete .NET 8 suite passes 1,155/1,155 with no skips on Windows and Linux using host-specific outputs. This complements the overlapping-doughnut union output check; broader arithmetic and collision cases remain open.
## 0.8.0 partial-circle full-intersection differential — 2026-12-06

Added native Windows/MSVC and offline Linux Rust outputs for `arithmetic_intersect.rs::full_intersect_two_partially_overlapping_circles` from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8. The oracle contains the shared path and both exterior remainders (three ordered paths, 18 segments total). The C# test uses the shared full-intersection oracle assertion helper to compare topology and every coordinate within `1e-6`; the focused comparison passes.

Host-specific fixture hashes and provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. After adding this case, the complete .NET 8 suite passes 1,155/1,155 with no skips on Windows and Linux. Broader arithmetic and collision coverage remains open.
## 0.8.0 nested-circle full-intersection differential — 2026-12-07

Upgraded both pinned cases `full_intersect_interior_circles_1` and `_2` to compare complete results against native Windows/MSVC and offline Linux Rust oracles from source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8. In each direction the common inner path is returned, and the two exterior loops are assigned to the input containing the larger circle; the other exterior set is empty. The C# tests compare the three ordered paths, 12 segments, and every coordinate within `1e-6` against host-specific fixtures. Both focused tests pass on Windows. The full .NET 8 suite passes 1,155/1,155 on Windows and Linux with no skips.

The source generator and four fixture checksums are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.
## 0.8.0 disjoint-circle full-intersection differential — 2026-12-07

Strengthened `full_intersect_two_non_overlapping_circles` from counts and segment-length checks to a complete comparison against native Windows/MSVC and offline Linux Rust outputs from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8. The expected result has no shared path, one exterior path per input, and eight total segments. C# checks both ordered source remainders and every coordinate within `1e-6`; the focused test passes on Windows.

The generator, host fixture checksums, and provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The complete .NET 8 suite passes 1,155/1,155 with no skips on Windows and Linux.
## 0.8.0 coincident-circle full-intersection differential — 2026-12-07

Upgraded the identical-circle case `full_intersect_two_fully_overlapping_circles` to compare the full shared path against native Windows/MSVC and offline Linux Rust outputs from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8. The result is one shared four-segment path and empty exterior sets. C# checks topology and all ordered coordinates within `1e-6`; the focused comparison passes on Windows.

The native fixture hashes and generator provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The complete .NET 8 suite passes 1,155/1,155 with no skips on Windows and Linux.
## 0.8.0 reversed non-binary cubic collision differential — 2026-12-07

Added `B(t)=(t,t^3)` overlapped by `B(1.6-2t)`, reversing the shared cubic between non-binary parameters. A Rust oracle from pinned source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8 serializes the complete graph. Native Windows/MSVC and offline Linux outputs are byte-identical and contain seven ordered point slots and nine outgoing edges. The C# test compares every point position, outgoing edge order, endpoint index, label, and cubic control coordinate; the focused test passes.

Generator provenance and the shared fixture checksum are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. Broader graph tie clusters and parameterizations remain open.## 0.8.0 curved edge-end collision differential — 2026-12-07

Translated the upstream `collisions_with_edge_ends_2` GraphPath case using the exact pinned 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` and `roots` 0.0.8. The unusual rounded source control point is retained. Native Windows/MSVC and offline Linux Rust outputs are byte-identical and serialize the full 14-point, 16-edge result. C# now checks point order and coordinates, every outgoing edge in order, endpoint indices, path labels, and both cubic controls. The focused comparison passes, and the complete .NET 8 suite passes 1,157/1,157 with no skips on Windows and Linux.

Generator provenance and the shared fixture checksum are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.## 0.8.0 rectangle endpoint-seam collision differential — 2026-12-07

Upgraded the C# translation of upstream `collisions_with_edge_ends_1` from a seam-edge count check to a complete graph comparison. The pinned Rust source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8 produces identical native Windows/MSVC and offline Linux outputs: eight ordered point slots and ten outgoing edges. The C# test compares all point positions, edge directions and ordering, endpoint indices, labels, and controls. The focused comparison passes.

The full 1,157-test .NET 8 suite passes with no skips on Windows and Linux after both endpoint collision cases were added to the differential coverage. Fixture checksums and generator provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.## 0.8.0 pre-divided rectangle collision differentials — 2026-12-07

Extended `CollideRectanglesWithPreDividedVertexHitsMatchesPinnedRustCases` to compare full graph outputs for the three upstream cases `collision_at_same_point`, `collision_exactly_on_edge_src`, and `collision_exactly_on_edge_tgt`. The cases cover both rectangles having a vertex at the same collision point, only the source path having it, and only the target path having it. Pinned 0.8.0 Rust outputs from source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8 produce 12 ordered point slots and 16 edges each; Windows/MSVC and offline Linux outputs are byte-identical per case. C# compares ordered point coordinates, every outgoing edge and its indices/label, and both cubic controls.

Generator provenance and all three fixture hashes are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

## 0.8.0 simple GraphPath self-collision differential — 2026-12-07

Strengthened the C# translation of upstream `self_collide_simple_path` with a full graph comparison against the exact pinned 0.8.0 Rust source commit `59e235e20cf1d2de919d257a9eead53f49671128` and `roots` 0.0.8. The fixture checks the 7-point/8-edge result, ordered points, edge indices, labels, and controls. Native Windows/MSVC and offline Linux outputs are byte-identical; the focused differential passes.

Generator provenance and the fixture checksum are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

## 0.8.0 host-specific crossbar oracle verification — 2026-12-07


## Linux seeded randomized offset oracle parity — 2026-12-07

Generated Linux outputs for all 48 seeded randomized offsets from the exact 0.3.1 and 0.8.0 sources in an offline Rust 1.100.1 container. The 0.3.1 oracle produced 173 segment rows; the 0.8.0 oracle produced 2,177 rows across `offset`, `offset_scaling`, LMS sampling, and LMS subdivisions. Both Linux outputs are byte-identical to their existing Windows Rust fixtures (SHA-256 `BDA7DC573F70D8390713C64055F1DB1C29A2E67AA8BFB94EADC816A61311C01B` and `EEEF6022FE3AB966DCB73000162E6306D4EC95053CBFAB74DB09509DD4F200C8`, respectively). Since the pinned outputs are identical, the target uses the shared fixture files instead of carrying duplicate host copies. The C# offset-oracle tests passed as part of the complete 1,185/1,185 Windows and Linux suite runs. macOS remains unvalidated.

## 0.8.0 irregular GraphPath tie-cluster differential — 2026-12-07

Added a full graph comparison for three sequentially collided rectangles sharing minimum X but having different widths and Y extents. The result contains 17 point slots and 26 directed edges. The fixture includes point order, outgoing-edge order, labels, and controls. Exact pinned 0.8.0 Rust outputs generated natively on Windows/MSVC and offline Linux Rust 1.100.1 are byte-identical (SHA-256 `BF8214C8705FEE2C992C1ED056AB6077562333E089110E10D5BFF6A1DF3F7B99`). The C# comparison passes on both hosts; full suites pass 1,186/1,186 on Windows and Linux. More varied tie clusters and non-collinear overlap parameterizations remain open.

## 0.8.0 same-direction binary cubic overlap differential — 2026-12-07

Added the non-collinear overlap `A(t) = (t, t^3)` and `B(t) = A(-0.5 + 2t)`, which overlaps in the extended curve at the binary parameters 0.25 and 0.75. The full collided graph contains 7 point slots and 9 directed edges. Native Windows/MSVC and offline Linux Rust 1.100.1 outputs match byte-for-byte (SHA-256 `81C129C9E94EA94E3160AC86FC047FC4D15B6B5BF97BD593D029045BDB0B2D77`). The C# full-graph comparison passes on both hosts; the complete suite passes 1,186/1,186 without skips on Windows and Linux. Other cubic parameterizations and wider tie-cluster combinations remain open.

## 0.8.0 non-collinear cubic overlap parameter matrix — 2026-12-07

Added an eight-case matrix that maps the shared curve `A(t) = (t, t^3)` into same-direction and reversed extended curves with both binary and non-binary overlap endpoints. Rust records the complete graph for each case; results have either 7 point slots/9 directed edges or 9 point slots/13 directed edges. The exact pinned 0.8.0 source produced byte-identical Windows/MSVC and offline Linux Rust 1.100.1 outputs (shared fixture SHA-256 `BF0EA0EB958B8529CAAA62F79CA07F24A0EEC35DF1A4FCCF7BF3BDF08D860B94`). The C# parameter-matrix comparison and complete 1,187-test suites pass on both Windows and Linux. Other cubic forms and more varied multi-path tie clusters remain open.

## 0.3.1 rectangle endpoint-seam GraphPath differential — 2026-12-07

Added a 0.3.1 differential for the endpoint-seam rectangle collision geometry also covered by the 0.8.0 GraphPath regression. The oracle runs against the exact 0.3.1 release source at tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6. It produces eight ordered point slots and nine directed edges; the 0.8.0 baseline produces eight points and ten edges for the same input. The outputs are kept separate because this is observable version behavior. Native Windows/MSVC and offline Linux Rust 1.100.1 outputs for 0.3.1 are byte-identical (SHA-256 `7FBD12DE8064E806B396D72DC7EC7B45883CFE819A6BD07B3DF315E06D82A145`). The focused C# full-graph differential passes on Windows; complete Windows and Linux suites now pass 1,188/1,188 with no skips.

## 0.8.0 collinear curve-intersection parameter matrix — 2026-12-07

Strengthened the six existing collinear curve-clip cases from geometric hit-pair checks to ordered parameter comparisons against the exact Rust 0.8.0 output. The matrix includes reversed argument order for the large diagonal and partial vertical overlap cases, plus same-direction and complete reversed vertical overlaps. Windows/MSVC and offline Linux Rust outputs are byte-identical (SHA-256 `AED82C2F19E067E327BA06D0249A23EC76D49D8137BD379BF9BDC67836BDA0F9`). The focused C# differential passes at `1e-6` parameter tolerance; complete Windows and Linux .NET 8 suites pass 1,188/1,188 with no skips.

## 0.8.0 path distance-field asymmetric-origin differential — 2026-12-07

Added a 24-sample differential for `MarchingParabolaDistanceField::from_path_region` using an equal-origin control and both asymmetric origin orders `(5,15)` and `(15,5)`. This pins the source's x/y origin cross-use rather than replacing it with corrected geometry. The exact 0.8.0 Rust outputs are byte-identical on Windows/MSVC and offline Linux (SHA-256 `23DF0AE88D4B8CD085C629FE8CFA8A96FF96C61B71C7904D30238234DD89FB37`). The focused C# test passes within `1e-10`, and full Windows and Linux .NET 8 suites pass 1,189/1,189 with no skips. The separately pinned empty-envelope failure behavior remains documented.

## 0.8.0 inflection-cubic overlap parameter matrix — 2026-12-07

Added a second eight-case GraphPath overlap matrix using the distinct inflection cubic A(t) = (t, t^3 - t), with the same-direction and reversed affine parameter intervals used by the existing t^3 matrix. Each case compares the complete collided graph, including point slots and coordinates, outgoing edge order, endpoint indices, labels, and both control points. Pinned 0.8.0 Rust outputs from source commit 59e235e20cf1d2de919d257a9eead53f49671128 with roots 0.0.8 are byte-identical across Windows/MSVC and offline Linux Rust 1.100.1 (SHA-256 570D82F2E753262B7B54DF22621BE5811A9B8F64F7F884DF90816789160A99A0). The focused C# differential passes; full .NET 8 suites pass 1,190/1,190 without skips on Windows and Linux. Other cubic forms, broader arithmetic overlap cases, and more varied multi-path tie clusters remain open.
## 0.8.0 irregular concave-fill geometry differential — 2026-12-07

Upgraded the asymmetric C, asymmetric S, and diagonal-notch polygon stress cases from interior-topology checks to full path-geometry comparisons against the pinned 0.8.0 Rust implementation. The fixture records every returned path and each cubic start point, both controls, and end point. The Windows/MSVC and offline Linux Rust 1.100.1 oracle outputs are byte-identical (SHA-256 C6456B2EF85903161943321525C4C454D3F5F19636CD7C08AB721CCF345E18B3). The focused C# differential passes within 1e-6; complete .NET 8 suites pass 1,191/1,191 without skips on Windows and Linux. Other irregular boundaries remain open.
## 0.8.0 complicated path cleanup differential — 2026-12-07

Translated upstream arithmetic_complicated_paths.rs::remove_interior_points_4 from the exact 0.8.0 crate source. The fixture captures its 49-cubic input and the full path_remove_interior_points result (one path, 43 ordered curves). C# compares every point and control coordinate against host-specific Rust outputs within 1e-6 because Windows/MSVC and Linux Rust 1.100.1 differ slightly. The focused differential passes; full .NET 8 suites pass 1,192/1,192 without skips on Windows and Linux. Fixture hashes and generator provenance are recorded in tests/FloCurves.Tests/Fixtures/Generators/README.md. Other complicated-path and arithmetic cases remain open.
## 0.8.0 complicated path cleanup and exterior differential — 2026-12-07

Translated upstream arithmetic_complicated_paths.rs::remove_interior_points_3 from exact source commit 59e235e20cf1d2de919d257a9eead53f49671128. The source’s 76-cubic path now has host-specific Rust oracles for both path_remove_interior_points and GraphPath self-collision/interior classification/exterior path extraction. C# compares all ordered curve geometry across the three cleaned paths from both operations, then checks the source invariant that every exterior edge ends at a point with a following exterior edge. Windows and Linux Rust outputs differ slightly; comparisons use the matching host fixture and 1e-6 coordinate tolerance. The focused differential passes; full .NET 8 suites pass 1,194/1,194 without skips on Windows and Linux. Fixture hashes and generator provenance are in tests/FloCurves.Tests/Fixtures/Generators/README.md. The complex_2 second-pass result is documented in the following section.
## 0.8.0 complex_2 cleanup differential — 2026-12-07

Added an exact source-derived differential for both remove_interior_points_complex_2 variants from pinned flo_curves 0.8.0 crate commit 59e235e20cf1d2de919d257a9eead53f49671128 and roots 0.0.8. The 110-cubic input, cleanup output, first self-collision graph, and classified exterior path match the host-specific Rust oracle. A shared-clipper fix preserves Rust CurveSection interval length independently of rounded endpoints through recursive subsections. The second-pass graph now matches Rust point and edge counts and ordered topology on both hosts (447 points; 764 Windows edges and 762 Linux edges). Coordinates compare within 3e-6 (maximum Windows difference 1.9953841e-6); edge controls remain within 1e-6 and following-edge links match exactly. Rust's repeated-collision stability assertions remain commented out because that second pass adds points. The complete Windows and Linux suites pass 1,194/1,194 at this checkpoint. Fixture checksums and provenance are in tests/FloCurves.Tests/Fixtures/Generators/README.md.

The complete .NET 8 suite now contains 1,196 tests; Windows and Linux both pass 1,196/1,196 with no skips. Broader arithmetic and collision coverage, remaining 0.3.1 gaps, the full API audit, and macOS validation remain open.

## 0.8.0 FlowBetween omitted-section cleanup regression — 2026-12-07

Added the upstream arithmetic_complicated_paths.rs::remove_interior_points_1_without_failing_section case. It reuses the pinned 56-segment FlowBetween path and omits the one cubic explicitly commented out by that upstream test (55 input segments remain). Native Windows/MSVC and offline Linux Rust 1.100.1 runs each produce five cleaned paths containing 49 curves total. Host-specific fixtures serialize the full path geometry; C# compares every cubic coordinate within 1e-6 while the source nonempty-output assertion remains covered. The full-input source case is also covered. The current complete .NET 8 suite passes 1,195/1,195 with no skips on Windows and Linux.
## 0.3.1 FlowBetween omitted-section cleanup differential — 2026-12-07

Added the exact 0.3.1 arithmetic_complicated_paths.rs::remove_interior_points_1_without_failing_section case using the same 55-segment input as the 0.8.0 test. The pinned 0.3.1 implementation returns 3 paths and 46 curves, while 0.8.0 returns 5 paths and 49 curves for that input; fixtures and tests keep those version behaviors separate. Native Windows/MSVC and offline Linux Rust 1.100.1 outputs are serialized as host-specific fixtures, and C# compares every ordered cubic coordinate within 1e-6. Full .NET 8 suites pass 1,196/1,196 without skips on Windows and Linux.
## 0.3.1 remove_interior_points_3 differential — 2026-12-07

Added the 76-cubic arithmetic_complicated_paths.rs::remove_interior_points_3 source case against pinned flo_curves 0.3.1. The cleanup returns 3 paths containing 42 curves. Windows and Linux host-specific Rust fixtures agree on topology; one control coordinate differs by about 1.1e-13, so each host is compared with its own oracle fixture. C# compares every ordered cubic coordinate within 1e-6. This extends the 0.3.1 complex-path differential coverage; broader arithmetic and collision coverage and the full API audit remain open.

The new 0.3.1 remove_interior_points_3 differential is included in the current 1,197-test snapshot. Exact Rust 0.3.1 output for the 76-cubic source case contains three paths and 42 curves. Windows and Linux topology is identical; one coordinate differs by approximately 1.1e-13, so host-specific fixtures are used. C# compares the ordered output geometry within 1e-6.

| Host fixture | SHA-256 |
| --- | --- |
| remove-interior-points-3-0.3.1-windows.csv | 33832CBB30C5D7EF9C918D4D389D3E08E22510CDF850D2C9A0F53312962E571F |
| remove-interior-points-3-0.3.1-linux.csv | 0D0C0E739F49E51C0E9F52DA2D49AFF2CB8AA6DA925FBA964047F7CC5AA15A49 |

## 0.8.0 seeded randomized sweep differential — 2026-12-07

Added the source test sweep.rs::sweep_self_1000_random as an exact pair-set differential. The pinned StdRng seed and generation rules produce 1,000 ordered bounds and 71,159 collision pairs. The C# sweep output matches the complete Rust pair set. Windows and offline Linux Rust outputs are byte-identical; the shared fixture SHA-256 is `7E299AC2742C8EADB8A945D9C3E0AC202274EB2E7DB463C7977F427D41E8A4BC`. The full .NET 8 suite passes 1,198/1,198 without skips on Windows and Linux. This covers the pinned randomized sweep dataset and does not establish exhaustive sweep correctness for all bounds arrangements.

## 0.3.1 complex_2 cleanup geometry differential — 2026-12-07

Added the pinned `remove_interior_points_complex_2` cleanup case from the 0.3.1 release tests. The source uses the same 110-cubic input as 0.8.0. Both versions return one path containing 43 curves, but their output geometry differs materially: maximum coordinate delta is approximately 50.662. The 0.3.1 C# namespace matches every ordered Rust coordinate within 1e-6 using host-specific fixtures. Windows and Linux Rust outputs differ by about 2.3e-13 in one coordinate. The full .NET 8 suite passes 1,199/1,199 without skips on Windows and Linux. The 0.3.1 graph/exterior variants and broader arithmetic cases remain open.

| Host fixture | SHA-256 |
| --- | --- |
| remove-interior-points-complex-2-0.3.1-windows.csv | A07DCA3325115AD2DCDCD2293EB10321957234B70A8F1D5759C9EC5443B1B1C1 |
| remove-interior-points-complex-2-0.3.1-linux.csv | E518129D5D3958F9A9519BA7B61702E58921788CFF63510A5BB3435C951C652C |

## 0.3.1 complex_2 without-healing exterior differential — 2026-12-07

Added the `remove_interior_points_complex_2_without_healing` source case. The exact 110-cubic input is shared with the 0.8.0 fixture. The pinned 0.3.1 graph run returns one exterior path with 43 ordered curves; the C# graph matches its host-specific Rust geometry within 1e-6 and verifies that every marked exterior edge has a following exterior edge, as the upstream test requires. Windows/MSVC and offline Linux Rust outputs differ only by about 2.3e-13 in a coordinate. The source's second-pass collision fixed-point assertions are commented out because the upstream implementation adds collisions on a repeated pass; those are recorded as an upstream caveat rather than asserted as a required invariant. The complete .NET 8 suites pass 1,200/1,200 without skips on Windows and Linux.

| Host fixture | SHA-256 |
| --- | --- |
| remove-interior-points-complex-2-without-healing-0.3.1-windows.csv | 44F6688DE71E17423EDAEAF1ABD13306EACA846D4293C84ACBE80B0817DB3C44 |
| remove-interior-points-complex-2-without-healing-0.3.1-linux.csv | C80CE6FEB13A76F146D1E110AD679686BA339780246BC02811B8B52E583B4EE2 |

## 0.3.1 remove_interior_points_4 cleanup differential — 2026-12-07

Added the 0.3.1 `remove_interior_points_4` source case. The pinned 0.3.1 and 0.8.0 tests use byte-identical 49-cubic inputs. Rust 0.3.1 produces one path with 42 curves, while 0.8.0 produces one path with 43 curves; C# keeps the versioned results separate and compares all 0.3.1 coordinates within 1e-6. Windows/MSVC and offline Linux 0.3.1 results are host-specific. Full .NET 8 suites pass 1,201/1,201 without skips on Windows and Linux.

| Host fixture | SHA-256 |
| --- | --- |
| remove-interior-points-4-0.3.1-windows.csv | 2B826C523327088DCDC3B29254A0F6166E1525D95D745095EAF7A9F6C8D59159 |
| remove-interior-points-4-0.3.1-linux.csv | 60932161C5E66BDFE3765AF84C7AAB2821810C2BD00C87DDE6EBF0DD308AEC32 |

## 0.3.1 remove_interior_points_3 exterior geometry differential — 2026-12-07

Added the GraphPath exterior stage from the pinned 0.3.1 `remove_interior_points_3` source case. Using the exact shared 76-cubic input, the Rust output has three exterior paths with 42 ordered curves total. The C# 0.3.1 graph matches all host-specific output coordinates within 1e-6 and verifies that every exterior edge has a following exterior edge. Windows/MSVC and offline Linux Rust outputs use separate fixtures. Full .NET 8 suites pass 1,202/1,202 without skips on Windows and Linux.

| Host fixture | SHA-256 |
| --- | --- |
| remove-interior-points-3-graph-0.3.1-windows.csv | DF03638BA9AF1C14847132071B9F78DB5DE30B3C5E0DF11CAF6752BA5018594E |
| remove-interior-points-3-graph-0.3.1-linux.csv | 87DF6D9B519FBD40FD7FB26900C645B01E3BF892E0818E223849DA9576FEBF4C |

## Full FlowBetween dual-baseline cleanup differential — 2026-12-07

Added exact geometry comparisons for the full 56-cubic `remove_interior_points_1` source case in both version namespaces. The 0.3.1 and 0.8.0 Rust test inputs are byte-identical. Rust 0.3.1 returns one path with 40 curves; Rust 0.8.0 returns two paths with 42 curves total. Both C# implementations are compared against their own host-specific Rust outputs within 1e-6. This extends 0.8.0's source assertion from nonempty output to full geometry. Windows and Linux full suites pass 1,203/1,203 without skips.

| Baseline and host fixture | SHA-256 |
| --- | --- |
| flowbetween-full-0.3.1-windows.csv | 190FA12719EC62CD5D2EC3B0CAE4D12981D8BCFAE7E83116CCA0F0F0CA130011 |
| flowbetween-full-0.3.1-linux.csv | 7D9C06C608BEDBA8FAFB4C6A6851555E74DD1B4C05C34E30CF9521D8A79E1020 |
| flowbetween-full-0.8.0-windows.csv | 4E5BCF9C93288FA97D2534F70878FE592676D48A8196E6B67AC7627C1192BC18 |
| flowbetween-full-0.8.0-linux.csv | 60E42238354741A1791DDDDE2BCDB77355517BD1C7538953EF8211371101D3A4 |

## 0.8.0 repeated circle slicing with single-precision round-trips — 2026-12-07

Translated the pinned `arithmetic_intersect.rs::repeatedly_full_intersect_circle_f32_intermediate_representation` stress test. The C# case cuts all 16 triangular slices from the radius-116 circle, checks that each fragment and the final remainder have vertices at the expected radial distances, and converts every remaining-path coordinate from `double` to `float` and back between cuts. It also checks the source's direct radial-edge collision counts before each full intersection. The focused case passes; full .NET 8 suites pass 1,204/1,204 with no skips on Windows and Linux. This verifies the pinned scenario and does not establish precision robustness for every input or conversion pattern.
## 0.8.0 direct intersection of two doughnuts — 2026-12-07

Added the missing `arithmetic_intersect.rs::intersect_two_doughnuts` case, alongside the existing full-intersection doughnut coverage. The C# `PathIntersect` result matches both ordered Rust output loops and all eight cubic segments within `1e-6`. The 0.8.0 Rust crate archive was run directly on Windows/MSVC and in the offline Linux Rust 1.100.1 container against the same pinned source and dependency versions; fixtures are kept host-specific for floating-point differences. The focused differential passes, and full .NET 8 suites pass 1,205/1,205 without skips on Windows and Linux.

| Host fixture | SHA-256 |
| --- | --- |
| path-intersect-doughnuts-0.8.0-windows.csv | F5EA61509E4E64D516F0F35FAFFA90604C006CE100EA21964E404B28FAAF2E65 |
| path-intersect-doughnuts-0.8.0-linux.csv | AE5414B625672F7B8E5E4F78F8AA5AE6BBF8A1F6A44505BFF6730B82FAA5311A |
## 0.8.0 direct intersection of identical circles — 2026-12-07

Added the pinned `arithmetic_intersect.rs::fintersect_two_fully_overlapping_circles` case (the upstream test name includes the `f` prefix). `PathIntersect` returns one loop for two identical radius-4 circles; C# matches its ordered four-cubic geometry within `1e-6`. Native Windows/MSVC and offline Linux Rust outputs are retained separately. The focused differential and full .NET 8 suites pass; the complete suite is 1,205/1,205 with no skips on both Windows and Linux.

| Host fixture | SHA-256 |
| --- | --- |
| path-intersect-identical-circles-0.8.0-windows.csv | 96E7E624F4BE4E9FCFAF7E24E69B5622ED5649298230370F3BF28365AD2DB0A6 |
| path-intersect-identical-circles-0.8.0-linux.csv | 3D19F905289D49FB3B858C8AA97FE37D45DB311D21D00B2D8205D77E9A7A9B1B |
## 0.8.0 overlapping-circle subtraction geometry differential — 2026-12-07

Strengthened the `arithmetic_sub.rs::subtract_circles` C# test, which previously checked the output loop and source-circle vertex classification but not complete curve geometry. It now compares the ordered six-cubic subtraction path, including all controls and endpoints, to native Rust 0.8.0 output within `1e-6`. The focused differential and full .NET 8 suites pass; Windows and offline Linux each pass 1,205/1,205 tests with no skips.

| Host fixture | SHA-256 |
| --- | --- |
| path-subtract-circles-0.8.0-windows.csv | 010C86C77B63DC71714DAAA318459E49E1AD6463D00878879EE052A778D4B8BA |
| path-subtract-circles-0.8.0-linux.csv | 0B0D2367B89719C03E1C849D728D1A6107309EF69A095ED7919B71E69E5F530F |
## 0.8.0 multi-path partial-overlap subtraction edge classification — 2026-12-07

Added a direct translation of `arithmetic_sub.rs::subtract_multiple_partial_overlap`, using its four-path base shape and precision-sensitive cutout. After graph collision, subtracting exterior classification, and gap healing, the C# test verifies that the source edge from `(256,392)` to `(256,496)` exists and remains `Exterior`. The focused test passes; the full suite passes 1,206/1,206 with no skips on Windows and offline Linux. The upstream case checks this edge kind when the edge is found; the C# translation also asserts its presence to prevent a vacuous pass.
## Path-ray wrapper documentation discrepancy — 2026-12-07

Both pinned Rust `path_intersects_ray` wrappers delegate to `curve_intersects_line`, which filters the parameter to `[0,1]`, despite the unbounded-ray API documentation. The 0.8.0 wrapper and its regression preserve this behavior. A source review found that the 0.3.1 C# wrapper had incorrectly called the unbounded curve-ray routine; it now calls the finite curve-line routine, and a matching regression exercises both the endpoint-pair and baseline-specific generic `ILine` overloads, compares each to `IntersectsLine`, and rejects a segment ending just before the circle. The corrected behavior passes focused and full tests; both Windows and offline Linux suites now pass 1,215/1,215 without skips.

## 0.8.0 tiny-curve threshold behavior — 2026-12-07

Extended the existing `curve_is_tiny` coverage to pin the exact inclusive `1e-6` control-polygon limit, rejection just beyond the endpoint-distance limit, and rejection when a closed curve has a control polygon longer than the limit. These assertions follow the pinned implementation’s `is_near_to` squared-distance check and inclusive control-polygon comparison. The focused test and full suites pass; Windows and offline Linux each report 1,215/1,215 tests with no skips.

## 0.8.0 arbitrary-degree Bézier audit — 2026-12-07

Compared the pinned 0.8.0 `basis.rs`, `subdivide.rs`, `derivative.rs`, `roots/find_roots.rs`, and `roots/polynomial_to_bezier.rs` implementations with the C# API. The existing port exposes generic de Casteljau evaluation, subdivision, derivative, polynomial conversion, root finding, and Newton-Raphson x-intercept refinement. Added regression checks that polynomial conversion evaluates to its power-basis polynomial over 101 unit-interval samples, arbitrary-degree derivative controls evaluate to the analytic derivative, and Newton refinement finds the linear Bézier intercept. The existing five-root fixture and arbitrary-degree subdivision equivalence test remain in place. All six focused behavior tests pass; the complete suite passes 1,219/1,219 without skips on Windows and offline Linux. No production change was indicated by this comparison. This is a targeted algorithm audit, not a complete 0.8.0 API parity claim; broader API coverage and macOS verification remain open.

The root-finder test also pins a source-level limitation: because 0.8.0 first counts control-polygon sign crossings, the endpoint root at `t=0` and the even-multiplicity tangent root at `t=0.5` in `(t-0.5)^2` are not reported by the algorithm. The C# port preserves that observed behavior. The six focused tests and full 1,219-test suites pass on Windows and offline Linux; wider root-finder differential coverage remains open.

Added a direct output corpus generated by the pinned flo_curves 0.8.0 source for ten power-basis polynomials of degrees 1–8, plus a polynomial with roots both inside/outside `[0,1]` and one with all roots outside the interval. The C# test compares root count and ordered parameter values to the Rust outputs within `1e-6`; all seven focused Bézier tests pass. The Windows-generated oracle corpus is also consumed by the offline Linux test run. Fixture SHA-256 is `2D8AB466DFF1C88DAADAA4A1C7C73704115871DE01439874461706B631CF7057`; generator source is `tests/FloCurves.Tests/Fixtures/Generators/bezier_roots_0_8_0.rs`. The exact 0.8.0 crate archive and dependency provenance are recorded in the generator README. The complete suite now passes 1,220/1,220 on both tested hosts.

## 0.3.1 complex_2 full GraphPath topology differential — 2026-12-07

Extended the pinned `remove_interior_points_complex_2_without_healing` case beyond its exterior-loop comparison. The native Rust 0.3.1 graph after self-collision and exterior classification contains 413 ordered points and 713 ordered edges. C# compares every point and edge slot, endpoint indices, control points, label, kind, and following-edge geometry; point/edge order, labels, kinds, and traversal links match exactly, while coordinates are within `1e-6`. Separate Windows/MSVC and offline Linux Rust 1.100.1 fixtures pass on their matching hosts. The source is pinned to flo_curves 0.3.1 commit `fccd933942532562557be2a61a706ebc0a1f1888` with `roots` 0.0.6. The complete .NET 8 suites now pass 1,221/1,221 without skips on Windows and offline Linux. This closes the 0.3.1 complex_2 graph topology gap for this fixture; broader arithmetic cases and the full API audit remain open.

## 0.8.0 curved stroking join geometry differential — 2026-12-07

Added a direct-output oracle generated from the checksum-pinned 0.8.0 crate archive (`09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`). The input is an open path with a straight segment joined to a cubic; C# now compares path count, segment count, and every ordered segment start, control point, and endpoint for bevel, round, and miter joins within `1e-6`. The same Windows/MSVC Rust fixture passes on Windows and offline Linux .NET 8. Focused test: 3/3; complete suites: 1,224/1,224 on both hosts, no skips. Fixture hash and generator provenance are recorded in the fixture README. More curved path combinations and complex self-overlap cleanup remain open; this is a targeted stroker differential, not complete stroking API parity.
## 0.8.0 self-crossing stroke overlap-cleanup differential — 2026-12-07

Added a bow-tie centerline path that crosses itself and enabled `with_remove_interior_points`. For bevel, round, and miter joins, C# compares the complete ordered output path set and each cubic start, both controls, and endpoint against native Windows/MSVC output from the checksum-pinned 0.8.0 archive (`09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`) within `1e-6`. Focused test: 3/3; full Windows and offline Linux .NET 8 suites: 1,227/1,227 without skips. Both the new source and the prior line-plus-cubic fixture generator are retained for reproducibility. More curved centerlines, self-overlap patterns, and host-specific Rust output checks remain open.
## 0.8.0 circular path stroking differential — 2026-12-07

Added a direct Rust output comparison for stroking the pinned `Circle::to_path` four-cubic perimeter at center `(100,200)`, radius `20`, width `3`, accuracy `0.002`, minimum sample distance `0.001`, and miter joins. The C# test compares output path/segment counts and all ordered segment start/control/end coordinates within `1e-6`. Windows/MSVC and offline Linux Rust 1.100.1 outputs are host-specific, so the test selects the native-host fixture; the Windows and Linux focused cases pass. The full C# suites pass 1,228/1,228 on Windows and offline Linux with no skips. This rounds out one representative multi-curve closed perimeter; other radii, widths, and joins remain unverified.
## 0.8.0 expanded irregular concave-fill corpus — 2026-12-07

Expanded the direct-output `flood_fill_concave` differential from three to six polygons. Added a U-shaped cavity, a multi-turn narrow channel, and a reversed-winding concave perimeter. The corpus compares output path counts and all ordered cubic start/control/end coordinates. Native Windows/MSVC and offline Linux Rust 1.100.1 fixtures are byte-identical (SHA-256 `B0343A8DD6FA89A8DB2F7E381B56B4F24F389B6FEEAB2B1D17A0130DB045B52B`). The focused differential passes on Windows and Linux; complete .NET 8 suites pass 1,228/1,228 without skips on both hosts. More irregular boundaries remain open.
## Empty path-set boolean short-circuits across versioned APIs — 2026-12-07

At flo_curves 0.3.1 commit `fccd933942532562557be2a61a706ebc0a1f1888`, only `path_add`, `path_intersect`, and `path_sub` are exported from the baseline arithmetic module; each returns a copy of the nonempty operand if either side is empty, including intersection/subtraction. The 0.8.0 crate source at commit `59e235e20cf1d2de919d257a9eead53f49671128` additionally exports `path_cut` and `path_full_intersect`: cut returns no paths for an empty subject and the full subject as exterior for an empty cutter; full-intersect returns no shared intersection and places the nonempty operand into its corresponding exterior slot. Added empty-input regression checks in both namespaces for their supported APIs. Focused tests pass 2/2; full Windows and offline Linux .NET 8 suites pass 1,230/1,230 without skips. Remaining arithmetic edge cases remain under audit.
## 0.3.1 GraphPath API boundary correction — 2026-12-07

The item-by-item GraphPath source comparison found that the C# 0.3.1 namespace exposed `ResetEdgeKinds`, `PathCut`, `PathFullIntersect`, and their result records, while the exact 0.3.1 tag has no `reset_edge_kinds` method and its `path/arithmetic` module contains no `cut.rs` or `full_intersect.rs`. Removed those 0.8.0-only public surfaces from the 0.3.1 namespace and deleted the 0.3.1 reset-kind test assertion. The APIs remain available under 0.8.0, where the pinned crate exports them. This corrects API parity rather than changing any supported 0.3.1 operation.

The same GraphPath signature audit found that 0.3.1 publicly exports `combine_overlapping_points`, but the C# method was private. Exposed the existing implementation as `CombineOverlappingPoints` and added a direct regression that merges two nearby nodes from separate paths, verifies edge remapping, and checks the false return for a non-colliding graph. The focused test passes (1/1), and the full .NET 8 suites pass 1,232/1,232 without skips on Windows and offline Linux.

## CircularDistanceField equality parity — 2026-12-07

The pinned 0.8.0 `CircularDistanceField` derives `PartialEq`, comparing radius, center X/Y, and diameter. The C# class previously used reference equality, so equal independently constructed fields compared unequal. Added `IEquatable<CircularDistanceField>`, field-based `Equals`/`GetHashCode`, and `==`/`!=` operators, plus a regression for equal constructions and differing radii/centers. The focused test passes (1/1), and full .NET 8 suites pass 1,232/1,232 without skips on Windows and offline Linux.

## Curve value equality parity — 2026-12-07

Both pinned Rust `Curve<Coord>` structs derive `PartialEq` from start point, both controls, and end point. Both versioned C# classes previously used reference equality. They now implement field-based equality and hashing with `==`/`!=`, using the point type's generic equality operator so NaN coordinates remain unequal as in Rust. Focused tests pass 2/2, including separately constructed equal curves, differing endpoints, matching hashes, and NaN coordinates. The complete .NET 8 suites pass 1,234/1,234 without skips on Windows and offline Linux.

## 0.8.0 sampled vectorization value equality — 2026-12-07

The pinned 0.8.0 `BoolSampledContour`, `U8SampledContour`, `F32SampledDistanceField`, `F64SampledDistanceField`, and `U8SampledDistanceField` tuple structs derive equality from contour dimensions and sample vectors. The corresponding C# classes previously used reference equality. Added structural equality and hashing; floating samples are compared with IEEE `==` to preserve Rust NaN behavior. `ContourFromDistanceField<T>` also derives equality from its wrapped field and now delegates to that field's equality implementation. Four focused tests cover all six wrappers, including mutable sample content and NaN samples. The focused suite passes 4/4, and the complete .NET 8 suites pass 1,238/1,238 without skips on Windows and offline Linux.

## 0.3.1 supplemental walking/distortion API boundary — 2026-12-07

The exact 0.3.1 source has no curve-walking module and no `distort.rs`; those APIs belong to the pinned 0.8.0 baseline. Moved the retained C# 0.3.1 walking and distortion helpers to `FloCurves.Supplemental.V0_3_1.Bezier`, consistent with the supplemental raster/vector namespace boundary. A reflection regression verifies the helpers no longer appear under `FloCurves.V0_3_1.Bezier`. The focused boundary test passes (1/1); complete .NET 8 suites pass 1,239/1,239 without skips on Windows and offline Linux.


## 0.3.1 supplemental geometry API boundary — 2026-12-07

The exact 0.3.1 `geo` tree has no `Coord3`, `Space1D`, or sweep module, and its spatial range APIs use Rust `Range<f64>` rather than an `Interval1D` type. Moved the retained C# convenience `Coord3`, `Interval1D`, `Space1D<T>`, and `SweepOperations` from `FloCurves.V0_3_1.Geometry` into `FloCurves.Supplemental.V0_3_1.Geometry`; supplemental raster/vector helpers and their tests now import them from there. A reflection boundary regression asserts these types are absent from the versioned namespace and present in the supplemental one. Full .NET 8 test suites pass 1,240/1,240 without skips on Windows and offline Linux. This is a source-surface correction; the complete item-by-item API audit remains open.


## Private FatLine helper API boundary — 2026-12-07

The exact 0.3.1 and 0.8.0 Rust intersection module trees declare `fat_line` privately and omit it from their public re-exports. Moved both C# `FatLine` wrapper types into their corresponding `FloCurves.Supplemental.V0_x_x.Bezier` namespaces and retained their source-derived helper tests there. The API boundary regression asserts neither wrapper appears under the versioned baseline namespace. Updated `API_DIFFERENCES.md` to describe the Rust export status accurately. Full .NET 8 test suites pass 1,241/1,241 without skips on Windows and offline Linux. The broader item-by-item API audit remains open.


## 0.3.1 AllPoints convenience boundary — 2026-12-07

The pinned 0.3.1 `Curve` and `CurveSection` expose their control data through fields/trait methods but do not define `all_points`; that trait method appears in 0.8.0. Removed the C# `AllPoints()` instance methods from both 0.3.1 types and retained tuple access through the supplemental `AllPointsExtensions` API. Oracle tests now import that extension explicitly. A reflection regression checks that the 0.3.1 instance members are absent and the 0.8.0 baseline member remains present. Updated the API inventory. Full .NET 8 suites pass 1,242/1,242 without skips on Windows and offline Linux. The broader API audit remains open.


## GraphEdgeRef opaque-handle API boundary — 2026-12-07

Both pinned Rust `GraphEdgeRef` types expose the handle and `reversed()` operation, while keeping the stored point index, edge index, and reverse flag crate-private. Changed the C# handles from public positional records to public opaque record structs with internal construction and data properties; graph methods and `Reversed()` remain available. A reflection regression verifies there is no public constructor or public index/direction property for either baseline. The full .NET 8 suite passes 1,243/1,243 without skips on Windows and offline Linux. The public API audit remains incomplete.


## GraphEdge stored-handle API boundary — 2026-12-07

In both pinned Rust baselines, a `GraphEdge` stores its graph and `GraphEdgeRef` privately, exposes edge state through methods, and implements conversion from `GraphEdge` into `GraphEdgeRef`. Changed the C# `EdgeRef` property from public to internal and added an explicit conversion operator, preserving the source conversion while hiding the stored member. A reflection regression verifies that neither `GraphEdge` exposes a public `EdgeRef` property and both expose the conversion operator. Full .NET 8 suites pass 1,244/1,244 without skips on Windows and offline Linux. The broader API and behavior parity audit remains open.


## GraphEdge reversal convenience boundary — 2026-12-07

The pinned Rust 0.3.1 `GraphEdge` exposes edge state and curve-trait operations; handle reversal belongs to `GraphEdgeRef::reversed()`. The C# 0.3.1 `GraphEdge.Reversed()` convenience returned a handle directly, exceeding the source edge API. Made the instance method internal and retained the convenience as `FloCurves.Supplemental.V0_3_1.Bezier.Path.GraphEdgeExtensions.Reversed`; the versioned `GraphEdgeRef.Reversed()` remains public. A reflection regression checks the separation. Full .NET 8 suites pass 1,245/1,245 without skips on Windows and offline Linux. The broader API/behavior audit remains in progress.


## ToCurve conversion helper API boundary — 2026-12-07

The exact Rust GraphEdge and CurveSection inherent APIs in both baselines do not define `to_curve`; conversion is available through the curve factory's `from_curve` operation. Internalized the C# `ToCurve()` implementation helpers on both GraphEdge types and all four built-in/generic CurveSection types. The existing C# `Curve<TPoint>.FromCurve(...)` factory remains the baseline conversion route. Added reflection coverage for all six versioned types and updated `API_DIFFERENCES.md`. Full .NET 8 suites pass 1,246/1,246 without skips on Windows and offline Linux. The API and behavioral audit remains open.

## Baseline-source audit correction — 2026-12-07

An API comparison accidentally read `src/` and tests from the mutable `upstream/flo_curves` working tree at commit `d48ab230fe0edfbc2303845ff05335166e37a1e9` (version 0.8.2) instead of the pinned 0.3.1 commit `fccd933942532562557be2a61a706ebc0a1f1888`. The exact 0.3.1 tree has no `GraphPath::edge_collision_count` and no `ray_cast_converging_curves` test. Removed the experimental 0.3.1 extension and test, corrected `API_DIFFERENCES.md` to keep the API in 0.8.0 only, and added a reflection regression enforcing that version boundary. The focused boundary test passes 1/1; full suites pass 1,249/1,249 without skips on Windows and offline Linux. The upstream checkout was not changed. This reinforces that all remaining API comparisons must read from the explicit baseline commits, not the current checkout state.

## 0.8.0 rectangle self-collision differential — 2026-12-07

Added the exact pinned `graph_path_tests.rs::collide_rectangle_with_self` case, which collides two graph paths built from the same rectangle with distinct labels. The prior self-collision coverage used a crossing path and did not cover this behavior. A Rust oracle from source commit `59e235e20cf1d2de919d257a9eead53f49671128` with `roots` 0.0.8 records all eight point slots and all eight labeled outgoing edges; the Windows/MSVC and offline Linux Rust outputs are byte-identical (fixture SHA-256 `8E190559DE57DAF370F9DED45EE5B70CEF1C0F6F038718BFCED5D75CB739949E`). The C# test checks the oracle and the upstream invariant of eight points with exactly four connected points. The focused test passes 1/1, and the full suite passes 1,247/1,247 without skips on Windows and offline Linux. API and behavior audits remain open.

## 0.8.0 two-rectangle collision differential — 2026-12-07

Translated the exact pinned `graph_path_tests.rs::collide_two_rectangles` case using the upstream coordinates and `0.1` collision tolerance. The existing rectangle-overlap check used a different geometry and asserted only the edge count. The new test compares the complete graph against Rust: 10 ordered point slots, 12 outgoing edges, two degree-2 intersections carrying both labels, and uncategorised edge kinds. Windows/MSVC and offline Linux Rust fixtures are byte-identical (SHA-256 `BF5991FE6B5A10DCC6EF9B0CA2934F9251FA1AF0A0339E1132CE398A52620A99`). Focused C# test passes 1/1; full suites pass 1,248/1,248 without skips on Windows and offline Linux. Broader collision-sweep and arithmetic parity audits remain open.

## 0.8.0 shared-vertex collision graph differential — 2026-12-07

Extended the existing exact-geometry translation of `graph_path_tests.rs::collide_at_shared_point` with a full Rust graph oracle. The fixtures preserve all 11 point slots, including the two separate slots at `(3,5)`, and all 12 outgoing edges. C# additionally verifies that the two labeled outgoing edges share one start-point index. The Rust outputs are byte-identical on Windows/MSVC and offline Linux (SHA-256 `745EAF4310E66767305D1ACDE49A23637ED1568997E691131548AF0AD42C5FF0`). The focused C# test passes 1/1; complete-suite verification remains at 1,248/1,248 on both hosts. Broader collision sweeps and arithmetic cases remain open.

## 0.8.0 reversed-winding crossbar cleanup — 2026-12-07

Added a regression that reverses the closed crossbar traversal in the pinned overlapping-ring cleanup input. A disposable export of exact source commit 59e235e20cf1d2de919d257a9eead53f49671128 with roots 0.0.8 produced one four-segment outer ring on Windows and offline Linux Rust 1.100.1. Both outputs match the existing host-specific forward-winding geometry fixtures byte-for-byte. The upstream checkout was not modified. The focused C# regression passes 1/1 on Windows and offline Linux .NET 8. The full suite was not rerun for this isolated addition.

## 0.8.0 three-cubic stroking width and join differential — 2026-12-07

Added an open three-cubic S-shaped centerline case matrix. It compares the complete ordered stroked geometry for widths 1.25 and 3.5 and bevel, round, and miter joins. Exact-source Rust outputs from commit 59e235e20cf1d2de919d257a9eead53f49671128 with roots 0.0.8 are byte-identical on Windows/MSVC and offline Linux Rust 1.100.1 (SHA-256 3C8B4FF93B783F8C44356A0A466AF09050D28A5DA34FF4640843320368D8A548). The six focused C# cases pass on Windows and Linux, comparing path/segment counts and every ordered start/control/end coordinate within 1e-6. Complete Windows and offline Linux .NET 8 suites now pass 1,256/1,256 without skips after both recent focused additions. The upstream checkout remains unchanged.
## 0.8.0 arithmetic_add rectangle full GraphPath differential — 2026-12-07

Strengthened the `rectangle_add_graph_path` translation from a 12-edge count assertion to a complete graph comparison. The Rust oracle preserves all 10 ordered point slots and 12 outgoing edges, including edge order, labels, endpoints, and control points. Exact source commit `59e235e20cf1d2de919d257a9eead53f49671128` with roots 0.0.8 produced byte-identical Windows/MSVC and offline Linux Rust 1.100.1 fixtures (SHA-256 `0AA9C3A2505828D07349F18C4EE1783209276B7D0896DB79BB98B5C7E4E89B01`). The focused C# case passes on both Windows and offline Linux .NET 8. Complete Windows and offline Linux .NET 8 suites pass 1,256/1,256 with no skips after strengthening this assertion; broader collision and arithmetic parity remains open.
## GraphPath copy-label bounds — 2026-12-07

Historical implementation checkpoint, superseded by the later “Generic graph-label surface” correction below. The value-type constraint was removed because Rust declares `GraphPath<Point, Label>` without a struct-level bound; C# now leaves labels unconstrained and offers explicit clone callbacks for mutable reference labels.

## Coordinate Copy-bound parity — 2026-12-07

The pinned Rust Coordinate trait requires Copy, while the C# generic coordinate interfaces previously permitted reference-type implementations. Added struct constraints to ICoordinate, ICoordinate2D, and ICoordinate3D and propagated them through generic library and test APIs. All production coordinate implementations in this checkout are value types; a reflection regression checks the public interface metadata. C# structs can contain references or mutable state, so this is an approximation of Rust Copy. The library build succeeds with zero warnings and errors. The complete .NET 8 suite passes 1,258/1,258 with no skips on Windows and offline Linux.

## Circle/arc Copy semantics — 2026-12-07

Both exact baselines derive Clone and Copy for Circle and CircularArc: 0.3.1 tag commit fccd933942532562557be2a61a706ebc0a1f1888 and 0.8.0 crate-source commit 59e235e20cf1d2de919d257a9eead53f49671128. The C# versions are now mutable Circle structs and readonly CircularArc structs. A regression checks all four runtime value kinds and verifies copied Circle mutations remain isolated in both namespaces. The complete .NET 8 suite passes 1,259/1,259 with no skips on Windows and offline Linux.

## Curve Copy semantics — 2026-12-07

Both pinned Rust `Curve<Coord>` types derive Clone and Copy: 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888` and 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`. Their C# counterparts are now mutable structs, with reflection and assignment-isolation regressions. Nullable-curve test helpers now unwrap successful nullable results explicitly, retaining their null-result behavior. The full .NET 8 suite passes 1,260/1,260 with no skips on Windows and offline Linux.

## Circular distance field Copy semantics — 2026-12-07

The pinned 0.8.0 Rust `CircularDistanceField` at source commit `59e235e20cf1d2de919d257a9eead53f49671128` derives Clone and Copy. Its immutable C# counterpart is now a readonly struct, and a reflection regression checks both value kind and readonly metadata. Rust 0.3.1 does not contain this type; its C# namespaced implementation remains a supplemental adapter. Rust-style generic interface constraints are represented through explicit contour interface views because C# variance does not convert value-type arguments. The existing `AsContour` test now checks value equality instead of object identity. The full .NET 8 suite passes 1,261/1,261 with no skips on Windows and offline Linux.

## Subdivision option Copy semantics — 2026-12-07

At 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`, Rust `SubdivisionOffsetOptions` derives Clone and Copy. The C# API is now a readonly record struct with an explicit parameterless constructor preserving the Rust default values; a regression checks value kind, readonly metadata, defaults, and copy-on-write builder behavior. C# `default(SubdivisionOffsetOptions)` still yields the all-zero bit pattern; callers should use `new SubdivisionOffsetOptions()` for the documented Rust defaults. The full .NET 8 suite passes 1,262/1,262 with no skips on Windows and offline Linux.


## Fill and stroke option Copy semantics — 2026-12-07

At 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`, both `FillSettings` and `StrokeOptions` derive Clone and Copy. Their C# counterparts are now readonly record structs with explicit parameterless constructors preserving source defaults. A regression checks value kinds, readonly metadata, and that builder methods return changed copies while leaving the original unchanged. `StrokeOptions?` remains a nullable value parameter; the path-stroking implementation resolves its default before reading the options. C# `default(T)` remains zero initialized at this historical checkpoint, so use the parameterless constructor for source defaults. Full .NET 8 suite passes 1,263/1,263 with no skips on Windows and offline Linux.

Later default-value correction: `FillSettings` now uses sentinel-backed fields so `default(FillSettings)` also resolves to the pinned 2.0 step, 0.5 fit error, and 5.0 minimum gap. Subsequent updates also made the zero-value forms of `SubdivisionOffsetOptions` and `StrokeOptions` resolve to their pinned defaults.


## ContourFromDistanceField Copy semantics — 2026-12-07

At 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128`, Rust `ContourFromDistanceField` derives Clone and Copy. The C# wrapper is now a mutable struct, retaining its settable `DistanceField` property; a regression verifies the value kind and that assigning then changing a copy leaves the original wrapper unchanged. This generic wrapper stores the C# field value directly, so a struct distance-field argument is copied along with the wrapper; Rust stores a borrow. A focused test now verifies that mutations through a reference-type field remain visible after wrapper construction. Struct fields are still copied; that distinction remains an approximation because C# does not expose a safe general-purpose stored borrow with this API shape. Rust 0.3.1 lacks this wrapper; its C# version remains supplemental. Full .NET 8 suite passes 1,264/1,264 with no skips on Windows and offline Linux.


## Rust PartialEq IEEE behavior — 2026-12-07

Rust-derived `PartialEq` uses IEEE floating-point `==`, so NaN is unequal to itself; generated .NET record equality instead follows `Double.Equals`, where NaN equals NaN. Added fieldwise Rust-compatible equality for shared `Bounds<TPoint>` and 0.8.0 `LineCoefficients`, `FillSettings`, and `StrokeOptions`. Regression coverage asserts NaN self-inequality for all four. Full .NET 8 suite passes 1,265/1,265 with no skips on Windows and offline Linux. Other derived floating-point equality and ordering contracts remain under audit.


## StrokeOptions partial ordering — 2026-12-07

The exact 0.8.0 `StrokeOptions` derives `PartialOrd`, comparing accuracy, minimum sample distance, join, start cap, end cap, then the interior-removal flag. Added `PartialCompareTo` in that order; it returns null when the first float comparison is unordered due to NaN. Tests cover forward/reverse comparisons, enum declaration order, field precedence, and NaN unorderedness. Full .NET 8 suite passes 1,266/1,266 with no skips on Windows and offline Linux.


## Correct 0.3.1 FillOptions API — 2026-12-07

The exact 0.3.1 source at tag commit `fccd933942532562557be2a61a706ebc0a1f1888` exposes `FillOptions`, with only step and fit error and defaults of 2.0 and 1.0. The C# 0.3.1 namespace had incorrectly copied the 0.8.0 `FillSettings` shape, including `MinGap` and a 0.5 fit-error default. Replaced it with a readonly `FillOptions` value type, restored the pinned defaults and builder surface, and removed the nonexistent 0.3.1 `FillSettings` API. Reflection coverage checks the type boundary and defaults. Full .NET 8 suite passes 1,267/1,267 with no skips on Windows and offline Linux.


## 0.3.1 convex fill behavior test — 2026-12-07

Translated the exact `tests/bezier/algorithms/fill_convex.rs::fill_convex_circle` case at 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. It uses the corrected `FillOptions` defaults and checks 100 samples per fitted cubic against the upstream radius tolerance. Full .NET 8 suite passes 1,268/1,268 with no skips on Windows and offline Linux.

## 0.3.1 convex-fill algorithm parity correction — 2026-12-07

Source comparison showed that 0.3.1 uses incremental ray stepping and plain point hits, while 0.8.0 uses interval subdivision and typed `RayCollision` hits. Replaced the accidental 0.8.0-style 0.3.1 implementation with the pinned 0.3.1 algorithm and updated the translated circle fixture to use point hits. Windows and offline Linux validation each pass 1,268/1,268 with no skips.

## 0.3.1 convex-fill behavior coverage — 2026-12-07

Replaced the simplified radial test callback with the exact circle/ray intersection formula from the pinned Rust test. Added direct trace checks for the default 17-sample angular progression, nearest-forward-hit selection (including a behind-ray candidate), and continuing with the previous angular step after a missed ray. Focused fill tests pass 4/4; the full .NET 8 suite passes 1,271/1,271 with no skips on Windows and offline Linux.

## 0.3.1 caller-selected fill path factory — 2026-12-07

Covered the generic Rust `flood_fill_convex<Path, ...>` factory contract with a caller-defined C# path factory and verified that a ray cast with no points returns the generic optional result as empty. Focused fill tests pass 5/5; the full .NET 8 suite passes 1,272/1,272 with no skips on Windows and offline Linux.

## 0.8.0 RayCollision public-field API — 2026-12-07

The pinned Rust `RayCollision<Coord, Item>` derives `Clone` and exposes mutable public `position` and `what` fields, but does not implement `PartialEq`. Replaced the C# positional record struct with a mutable struct exposing settable `Position` and `What` properties, removing record-generated equality operators and deconstruction. Added a reflection and mutation regression. Focused test passes 1/1; the full .NET 8 suite passes 1,273/1,273 with no skips on Windows and offline Linux.

## 0.8.0 Parabola field API — 2026-12-07

The pinned Rust `Parabola` and `ParabolaIntercept` derive `Copy`, `Clone`, and `Debug` but do not implement `PartialEq`. Replaced the C# positional record structs with mutable structs and settable properties, removing synthesized equality operators and deconstruction while preserving the constructor and rasterization behavior. Updated the constructor regression to compare fields and added reflection and mutability checks. Focused tests pass 10/10; the complete .NET 8 suite passes 1,274/1,274 with no skips on Windows and offline Linux.

## 0.3.1 GraphEdge Clone and 0.8.0 scanline iterator API — 2026-12-07

The pinned 0.3.1 Rust `GraphEdge` derives `Clone`; its C# view now exposes `Clone()` that creates a separate edge view over the same graph and edge handle. A regression verifies the cloned geometry and that graph mutations remain visible through the clone. The pinned 0.8.0 API exposes the generic `EdgesByScanlineIterator<TIterator>` with a `From` constructor; removed the extra C# static `GroupByScanline` helper and moved its empty-input, ordered-grouping, and lazy-consumption checks onto that generic iterator. Focused tests pass 4/4. The full .NET 8 suite passes 1,275/1,275 with no skips on Windows and offline Linux.

## 0.3.1 offset-crossbar ray collision oracle — 2026-12-07

Strengthened the exact `arithmetic_add.rs::ring_with_offset_crossbar_ray_casting_issue` scenario from a six-hit count check to an ordered Rust-output comparison. The oracle uses source commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6 and preserves each collision classification, edge ordinal, curve parameter, ray parameter, and hit coordinate. Windows/MSVC and offline Linux Rust 1.100.1 generated host-specific fixtures; C# compares topology exactly and numeric values within `1e-6`. The focused test passes 1/1 and the full .NET 8 suite passes 1,275/1,275 with no skips on Windows and offline Linux.

## Versioned PathLabel field and equality surface — 2026-12-07

Both pinned Rust `PathLabel` types derive `Clone`, `Copy`, and `Debug` but not equality or hashing. Replaced the C# record structs with mutable value structs and settable properties, removing synthesized equality, hash, and deconstruction APIs while preserving value-copy behavior and constructor shapes. Reflection and copy-mutation coverage exercises both versions. The full .NET 8 suite passes 1,276/1,276 with no skips on Windows and offline Linux.

## CollidedGraphPath clone ownership — 2026-12-07

Both pinned Rust `CollidedGraphPath` enums derive `Clone` without equality. Replaced the C# record result wrappers with ordinary classes and added `Clone()` that deep-copies the contained mutable `GraphPath`. Reflection checks the result surface has no record equality/deconstruction, and both graph suites verify cloned results retain the collision flag while edge-label mutations remain isolated. Focused tests pass 3/3; the full .NET 8 suite passes 1,277/1,277 with no skips on Windows and offline Linux.

## 0.8.0 contour encoding visibility — 2026-12-07

Matched the pinned Rust visibility of `ContourCell` and `ContourEdge`: raw constructors and encoded `Value` payloads remain internal in C#, as do `ContourEdge.AtCoordinates` and `ContourEdgeSide`; the supported corner factory and returned-edge accessors remain public. Added API-boundary reflection coverage and adjusted tests to use black-box tracing or an internal raw-pattern helper. Focused tests pass 14/14. The full .NET 8 suite passes 1,275/1,275 with no skips on Windows and offline Linux.

## 0.3.1 connected edge-kind propagation at collision branches — 2026-12-07

Translated the pinned `tests/bezier/path/graph_path_tests.rs::set_collision_as_exterior` fixture: colliding two rectangles, setting one connected edge to exterior, checking propagation in both edge directions around the original loop, and confirming propagation stops at newly introduced collision branches. The focused test passes 1/1; the complete .NET 8 suite passes 1,276/1,276 with no skips on Windows and offline Linux.

## Generic curve-factory conversion — 2026-12-07

Both pinned `BezierCurveFactory` traits define a default generic conversion from any same-coordinate curve type. Added the corresponding static virtual `FromCurve<TSource>` method to each versioned C# factory interface and tested it with a custom output factory in both namespaces. Focused tests pass 2/2; the full .NET 8 suites pass 1,278/1,278 with no skips on Windows and offline Linux.

## 0.3.1 cubic-endpoint ray counts — 2026-12-07

Translated the pinned outward- and inward-bowing `ray_hitting_start_and_end_of_curve` cases from `tests/bezier/path/rays.rs`. Both assert two ray hits at a cubic endpoint and exercise the 0.3.1 GraphPath ray policy independently of the already-covered 0.8.0 variants. Focused tests pass 2/2; the full .NET 8 suite passes 1,280/1,280 with no skips on Windows and offline Linux.

## Independent coordinate dimension traits — 2026-12-07

Matched both Rust baselines' independent `Coordinate2D`/`Coordinate3D` accessor traits by separating C# `ICoordinate2D` and `ICoordinate3D` from algebraic `ICoordinate`. Added `IVectorCoordinate2D` and `IVectorCoordinate3D` composites for algorithms that require both contracts, and updated versioned constraints accordingly. Dimension-only custom structs implement the accessor traits without arithmetic. The library builds with no warnings; the full .NET 8 suite passed 1,282/1,282 with no skips on Windows and offline Linux at this checkpoint.

## Tuple-backed line parity — 2026-12-07

Added `TupleLine<TPoint>` adapters for both baselines, matching Rust's `(Point, Point): Line` implementation. Direct tuple overloads cover interpolation and parameter lookup, supported 2D line operations, line intersections and clipping, curve conversion, path intersections, and GraphPath ray queries. Generic APIs that require the self-typed `ILine<TSelf,TPoint>` still use the adapter; the 0.8.0 direct generic curve-factory overload requires both output and point type arguments. Six focused tests pass; the full suite passes 1,288/1,288 with no skips on Windows/.NET 8 and offline Linux/.NET 8. No Rust upstream files were changed.

## Tuple-backed paths and 0.3.1 scalar coordinates — 2026-12-07

Added `TupleBezierPath<TPoint>` adapters for the Rust tuple-backed `SimpleBezierPath` representation in both version namespaces. The adapters expose the mutable start point and cubic list, implement the generic path/factory contracts, and provide concrete curve conversion, bounds, reversal, and version-specific mapping/offset/connected-curve operations. Added the supplemental C# `Coord1` adapter for Rust's `Coordinate for f64`; scalar dot product, absolute distance, and index-agnostic component access are pinned, and the wrapper works with generic 1D curves and bounds. Nine focused tests pass; full suites pass 1,297/1,297 with no skips on Windows and offline Linux .NET 8. No Rust upstream files were changed.

## 0.8.0 chain-add behavioral regressions — 2026-12-07

Added the pinned `arithmetic_chain_add.rs::rectangle_add` boundary-order assertion through `PathAddChain`, separate from the existing direct `PathAdd` case. Added the source endpoint classification checks for `add_two_overlapping_circles_with_one_reversed`: each endpoint lies on at least one input circle, with counts 2/2/2 for first-only, second-only, and shared endpoints. Both focused tests pass; full suites pass 1,299/1,299 with no skips on Windows and offline Linux .NET 8. No algorithm change was needed.

## 0.8.0 stroke join corner regressions — 2026-12-07

Translated the pinned private `bevel_join_90_degrees`, `rounded_join_90_degrees`, and `rounded_join_180_degrees` cases. The tests invoke the private generic helpers via reflection and assert the resulting curve endpoints within the source's 0.01 tolerance. Focused tests pass 3/3; the full suite passes 1,302/1,302 without skips on Windows and offline Linux .NET 8. No algorithm change was needed.

## GraphPath extraction, path subtraction, and stroke output factories — 2026-12-08

Strengthened the 0.3.1 exterior-cycle tests to preserve the pinned start point, returned cycle order, and segment endpoint order for one and two rectangles. Added the pinned 0.8.0 `arithmetic_sub.rs::cut_corners` case with its six-point boundary order and cyclic/reverse tolerance comparison. Added caller-selected output factory coverage for 0.8.0 `StrokePath<TPath,TPoint>`, with and without interior-point removal. The five focused cases pass; the full suite passes 1,307/1,307 with no skips on Windows and offline Linux .NET 8. No production algorithm changes were needed.

## 0.3.1 path intersection regressions — 2026-12-08

Added the pinned circle-circle path intersection case with two paired curve positions and point agreement within the Rust tolerance, plus the exact vertical-up, vertical-down, and 1e-15-offset near-vertical circle queries. These cover path-level intersection behavior beyond the existing single line/line crossing. Both focused tests pass; full suites pass 1,309/1,309 with no skips on Windows and offline Linux .NET 8.

## 0.8.0 multiple-region distance-field regression — 2026-12-08

Translated `tests/bezier/rasterize/marching_parabolas_tests.rs::rectangle_path_2`, which checks signed distances around two separated rectangular regions. The C# test now asserts all five source samples, including the one-pixel gap and distances beyond the second rectangle. Tightened the circular distance-field regression to match the Rust suite's strict error bound below 0.5 and positive exterior distances. Focused tests pass 2/2; the complete .NET 8 suite passes 1,310/1,310 with no skips on Windows and offline Linux.

## Rust-private fields and recursive enum surface — 2026-12-08

Corrected four public-surface categories found by comparing exact pinned derives and field visibility. Both `PathCombine` Rust enums derive `Clone`/`Debug` without equality, so the C# versioned record hierarchies are now classes with recursive deep-copy `Clone()` methods and no generated equality/deconstruction. The 0.8.0 `SubdivisionOffsetOptions` is now an ordinary readonly struct with private option fields and builder-only public access; `CircularDistanceField` radius and center accessors are internal. The `FillSettings` and `StrokeOptions` properties are also internal, matching their Rust crate-private/private fields while retaining public builders and comparison contracts. Reflection regressions guard the API boundary and clone ownership. Focused checks pass; complete suites pass 1,312/1,312 with no skips on Windows and offline Linux .NET 8.

## 0.8.0 DistanceSquared partial ordering — 2026-12-08

Added `DistanceSquared.PartialCompareTo` to represent the Rust-derived `PartialOrd::partial_cmp` result, returning null for unordered NaN comparisons. Regression coverage checks ordinary ordering, equality of positive and negative zero, NaN inequality, and false ordered operators involving NaN. The focused test passes 1/1; full suites pass 1,312/1,312 with no skips on Windows and offline Linux .NET 8.

## 0.8.0 path result type parity — 2026-12-08

Matched the pinned Rust `PathCut` and `PathIntersection` result derives. Replaced record wrappers with ordinary classes that retain public settable path collections but no generated equality or deconstruction; `PathFullIntersectionResult.Clone()` now deep-copies the intersection and both exterior path sets, matching `PathIntersection: Clone`. Reflection and clone-ownership coverage passes; complete suites pass 1,313/1,313 with no skips on Windows and offline Linux .NET 8.

## Rust Option adapter parity — 2026-12-08

Changed both versioned `OptionalValue<T>` adapters from positional record structs to readonly structs with `Some(value)` and `None` factories. This removes the arbitrary public bool/value constructor and unconditional record equality/deconstruction that do not match Rust `Option<T>`'s conditional equality contract. Reflection and Some/None behavior coverage passes; full suites pass 1,314/1,314 with no skips on Windows and offline Linux .NET 8.

## 0.8.0 RayCastContour conditional clone callback — 2026-12-08

Rust `RayCastContour<TFn>` derives `Clone` when its intercept closure type implements `Clone`. Added a C# `Clone` overload that accepts an explicit delegate-clone callback, allowing callers to copy mutable captured state; the existing parameterless overload continues to share the delegate. A regression verifies independent state after cloning. Focused tests pass 9/9, and full Windows and offline Linux .NET 8 suites pass 1,327/1,327 with no skips.

## Shared Bounds field mutability note — 2026-12-08

Historical checkpoint: the shared C# `Bounds<TPoint>` kept settable `Min`/`Max` properties for 0.8.0 public tuple fields, which also exposed setters to 0.3.1 callers. The later “0.3.1 read-only Bounds API” update below corrects the concrete 0.3.1 transform API. The shared mutable type remains available to callers who explicitly select it through shared generic output contracts; fully versioning those contracts remains open.

## 0.3.1 read-only Bounds API — 2026-12-08

Added `FloCurves.V0_3_1.Geometry.Bounds<TPoint>` with private storage and read-only `Min`/`Max` accessors, matching the pinned 0.3.1 private tuple fields. The concrete `BoundsOperations.TransformBoundingBoxAxisAligned` overload and its tuple adapter now use this versioned type; the shared mutable `FloCurves.Geometry.Bounds<TPoint>` remains for 0.8.0 public field mutation and supplemental helpers. Focused versioned-bounds tests pass; full Windows and offline Linux .NET 8 suites pass 1,341/1,341 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached dependencies restored and tests completed. Shared generic contracts still allow a caller to explicitly choose the common mutable type in 0.3.1 generic APIs.

## Versioned fill defaults and factory regressions — 2026-12-08

Made `default(FillOptions)` and `default(FillSettings)` resolve to their Rust `Default` values through sentinel-backed readonly storage, while builders preserve explicitly assigned zero or null values. Added the pinned 0.8.0 convex doughnut trace/fill cases, caller-selected convex and concave path-factory coverage, and empty optional-result checks. Focused fill tests pass 12/12; full Windows and offline Linux suites pass 1,344/1,344 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

## Zero-value stroke and subdivision defaults — 2026-12-08

Made `default(StrokeOptions)` and `default(SubdivisionOffsetOptions)` resolve to the pinned Rust defaults, matching the existing `FillOptions`/`FillSettings` handling. Their `With*` builders retain all other effective defaults when called on a zero-value instance. Added direct default and builder-preservation regressions. Focused option tests pass 4/4; full Windows and offline Linux suites pass 1,345/1,345 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed. The rough overall estimate remained about 76–77% at this checkpoint.

## 3D tuple paths and contour edge orientations — 2026-12-08

Translated all four pinned 0.8.0 `sampled_contour.rs` edge-coordinate cases (`left_at_coordinate`, `right_at_coordinate`, `top_at_coordinate`, and `bottom_at_coordinate`) at size 80×80 and position `(7,8)`. Added a `Coord3` tuple-backed path regression for the source `SimpleBezierPath3` shape, including tuple round-trip, generic path conversion, offset, and bounds. The focused tests pass 5/5; full Windows and offline Linux suites pass 1,350/1,350 with no skips. At this checkpoint, the private GraphPath `find_gaps` classifications were only covered indirectly; the next update adds direct tests without changing helper visibility. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached dependencies restored and tests completed. The rough overall estimate remains about 76–77%, past the requested three-quarter marker.

## Pinned API inventory checkpoint — 2026-12-08

Read-only public-surface inventories found no confirmed missing or wrongly exposed member in the audited 0.3.1 geometry/Bézier/line/path surface, the pinned 0.8.0 geometry/Bézier/roots surface, or the pinned 0.8.0 rasterization/vectorization surface. Exact-commit fixture audits in the reviewed core, path/arithmetic, fill/stroke, and raster/vector areas found no remaining high-confidence omissions beyond the private GraphPath cases now covered below. This does not close the crate-wide API or behavior audit.

## GraphPath gap classification fixtures — 2026-12-08

Translated the pinned private `find_gaps` unit fixture for both the 0.3.1 tag and 0.8.0 crate-source baseline. Each test recreates the marked rectangle graph and asserts the two forward classifications and the reversed classification. Reflection keeps `EdgeHasGap` private, so no public or internal API was widened. Focused tests pass 2/2; full Windows and offline Linux suites pass 1,352/1,352 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

## 0.3.1 SVG direction and float total-order checks — 2026-12-08

Corrected `BezierDebugUtilities.GraphPathSvgString` to negate crossing side for `PathLabel.Direction == Anticlockwise`, matching the pinned `graph_path_svg_string` behavior; the cumulative count now follows that signed side. A regression checks both clockwise and anticlockwise labels against a two-crossing ray. Also added direct `RustFloatMath.TotalCompare` ordering coverage across negative NaN payloads, negative infinity, negative values, signed zero, positive values/infinity, and positive NaN payloads. The focused checks pass 3/3; full Windows and offline Linux suites pass 1,355/1,355 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

## Forward repeated-intersection radial assertions — 2026-12-08

Strengthened `PathFullIntersectRepeatedlyCutsSixteenCircleSlices`, the forward-direction counterpart of the pinned 0.8.0 `repeatedly_full_intersect_circle` source case. It now retains each intersecting slice and checks every slice vertex against the source radii (16±0.1 or 116±1), then checks every vertex of the final remainder against 0±0.1 or 16±1. This supplements the existing per-step path-count checks and the separately tested reverse/single-precision sequence. Focused repeated-intersection tests pass 2/2; full Windows and offline Linux suites pass 1,355/1,355 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

## 0.8.0 direct fitting and ray-cast tracing cases — 2026-12-08

Translated `path_distance_field_tests.rs::trace_circle_without_distance_field`: sample the four-cubic radius-300 circle with `walk_curve_evenly_map(1.0, 0.1)`, fit those samples directly at error 0.1, then pin the fewer-than-20-curve result and Rust's one-sided radial error assertion below 1.0. Also translated `ray_cast_contour_tests.rs::circle_path_from_contours`: trace the radius-30 `RayCastContour` at accuracy 1.5, require one path, and bound sampled radial error to 1.5 around the source's `(floor(size/2)+1, floor(size/2)+1)` center. Focused tests pass 1/1 each; full Windows and offline Linux suites pass 1,327/1,327 without skips.

## 0.8.0 path-distance-field circle trace — 2026-12-08

Added the remaining `path_distance_field_tests.rs::trace_circle` end-to-end case. It constructs the radius-300 Bézier circle at `(500,500)`, rasterizes it through a 1000×1000 `PathDistanceField`, traces at accuracy 0.1, and asserts one path with fewer than 32 curves. Every traced curve is sampled at the source's 100 parameter values; each sample is checked against the one-sided radial tolerance around `(501,501)` and, after shifting by `(1,1)`, against the nearest original source curve with error below 0.1. The focused test passes 1/1; the full Windows and offline Linux suites pass 1,328/1,328 with no skips. The offline Linux restore emitted NU1900 because the NuGet vulnerability feed was unavailable; cached dependencies restored and tests ran successfully.

## 0.8.0 path-distance-field chisel trace — 2026-12-08

Translated `path_distance_field_tests.rs::trace_chisel_paths` using the exact pinned chisel polygon and `PathDistanceField.CenterPath(..., 4)` input. The regression requires one output path, fewer than 24 curves, and checks all 100 samples per curve against the original chisel curves after restoring the source offset; every sample and the aggregate maximum must be below the pinned 0.4 error bound. The focused case passes 1/1 and the full Windows and offline Linux suites pass 1,329/1,329 with no skips. Linux emitted the same offline NU1900 vulnerability-feed warning while using cached packages.

## 0.3.1 generic cubic bounds and scalar derivative — 2026-12-08

Added `BezierAlgorithms.BoundingBox4<TBounds,TPoint>` so callers can select an `IBoundingBox` result type as allowed by Rust `bounding_box4<Point,Bounds>`; the existing tuple overload remains available. A custom-box regression compares its extrema with the tuple result. Also added the direct pinned scalar `derivative4(1,2,3,4) == (3,3,3)` case, supplementing the existing derivative-through-tangent checks. Both focused tests pass; full Windows and offline Linux suites pass 1,331/1,331 with no skips. Offline Linux restore emitted NU1900 because the vulnerability feed was inaccessible; cached packages restored and tests completed.

## 0.8.0 moved-line offset geometry — 2026-12-08

Strengthened the existing `offset.rs::move_offset_1` translation. Besides its single-curve and maximum offset-error checks, it now verifies that both output endpoints lie within the source's 0.01 signed-distance tolerance of the line through the two control points. The focused test passes 1/1 and the complete Windows and offline Linux suites pass 1,331/1,331 with no skips; the offline restore again reported NU1900 for unavailable vulnerability-feed metadata while using cached packages.

## 0.8.0 generic path factory and straight-geometry cases — 2026-12-08

Added `PathFactoryOperations.FromConnectedCurves<TPath,TCurve,TPoint>` to make Rust's `BezierPathFactory::from_connected_curves` capability available to custom C# path factories. It uses one-pass curve enumeration, uses the first curve's start point, and returns an origin-start empty path for empty input. A generic static-interface default caused CLR `VerificationException` on Linux, so the caller-selected operation is provided as a generic helper while existing concrete factory methods remain conveniences. Also translated `bounds.rs::get_straight_line_bounds` and `deform.rs::deform_line_upwards` in the 0.8.0 namespace. All three focused regressions pass; full Windows and offline Linux suites pass 1,334/1,334 with no skips. Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached dependencies restored and tests ran.

## 0.8.0 line and path regressions — 2026-12-08

Added the signed-distance checks for horizontal and vertical lines on both sides of the line, the pinned closed-polygon permutation test across all eight start offsets and both directions, and the circle path's tight and fast bounds assertions. These close three gaps from the source audit. The focused tests pass 3/3; full Windows and offline Linux suites pass 1,337/1,337 with no skips. Offline Linux restore emitted NU1900 because the vulnerability feed was unavailable; cached dependencies restored and tests completed.

## Version-specific line and path bounds cases — 2026-12-08

Added the pinned 0.3.1 circle path tight/fast bounds checks and the 0.8.0 diagonal-line signed-distance checks. These source-specific cases extend the earlier 0.8.0 circle bounds and horizontal/vertical line checks. Both focused tests pass; complete Windows and offline Linux suites pass 1,339/1,339 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached dependencies restored and tests completed.
## 0.8.0 asymmetric cross-set sweep and audit checkpoint — 2026-12-08

Added an isolated translation of `tests/sweep.rs::sweep_against_double_overlap_2`: one source bound overlaps two target bounds, and the C# regression asserts the ordered `(source,target)` pairs. The pinned Rust source checks the same two collisions by count. The focused regression passes, and complete Windows and offline Linux suites pass 1,356/1,356 with no skips. Offline Linux restore emitted NU1900 because NuGet vulnerability metadata was unavailable; cached packages restored and the suite completed.

Read-only parity audits found no concrete missing scenario in the pinned 0.8.0 arithmetic overlap cases, no high-confidence missing public API in the reviewed 0.8.0 surface, and no concrete 0.3.1 offset, fitting, or roots test gap. The 0.3.1 baseline has no offset module, so those C# checks are supplemental. These audits narrow the current focus to broader cross-path stress distributions, remaining numerical/adversarial comparisons, and the still-partial item-by-item API audit. This checkpoint remains a rough 77% estimate; it does not establish complete parity.

## 0.8.0 full-span cross-set sweep case — 2026-12-08

Added the exact pinned `tests/sweep.rs::sweep_against_quad_overlap` bounds: two overlapping sources, one full-span target, and one partial target that touches the first source at the boundary. The regression checks the complete four-pair source/target set; upstream checks the collision count. The focused test passes, and the full Windows and offline Linux suites pass 1,357/1,357 with no skips. Offline Linux restore emitted NU1900 because the NuGet vulnerability feed was unavailable; cached packages restored and the suite completed.

Additional read-only audits found no high-confidence missing 0.3.1 public API in the reviewed signatures or missing pinned 0.8.0 nearest-point, solver, characteristic, and curve-clipping cases. The 0.3.1 API review was broad but not a mechanically exhaustive generic-constraint diff. The remaining estimate stays around 77%; work continues on broader stress distributions and the complete API/behavior comparison.
## 0.8.0 seeded cross-set sweep differential — 2026-12-08

Added a pinned Rust oracle for `sweep_against` over 512 source and 512 target bounds generated from the fixed `StdRng` seed. The fixture records all input bounds and 37,113 returned source/target pairs; the C# test checks the complete ordered pair stream. Windows and Linux Rust 1.100.1 outputs are byte-identical (SHA-256 `678131A14ADCB3EADB5C122390D3677161CC5B65C51C768E7944E227D256BCD3`). Full Windows and offline Linux .NET 8 suites pass 1,358/1,358 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

The estimate remains around 77%; this closes a generic sweep distribution gap, while broader GraphPath collision distributions, macOS validation, and complete API/behavior audits remain open.

## 0.8.0 seeded GraphPath rectangle collision matrix — 2026-12-08

Added a 48-case deterministic Rust oracle matrix covering disjoint, contained, partial, corner, shared-edge, and identical axis-aligned rectangle pairs, with varied quarter-unit coordinates and both path windings. The C# test reconstructs every input and compares ordered graph point slots, outgoing edge order, labels, control points, and edge kinds. Windows and Linux Rust outputs have the same topology; only two control-point rows differ at roughly 1e-14, so separate host fixtures are selected while the C# geometry tolerance remains 1e-6. Full Windows and offline Linux suites pass 1,359/1,359 with no skips. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

The estimate remains roughly 77%. The matrix improves rectangle-path collision distribution coverage; curved GraphPath collision distributions, macOS validation, and complete API/behavior review remain open.

## 0.8.0 seeded circle GraphPath collision matrix — 2026-12-08

Added a 48-case Rust oracle matrix for curved circle-pair collisions across disjoint, contained, partial-overlap, near-tangent, identical, and concentric cases. It varies scale, translation, and winding. The C# comparison checks ordered graph points and edges, labels, controls, and edge kinds. Windows and Linux Rust fixtures have identical case inputs and point/edge counts; floating-point results diverge by up to about 6.28 units in a near-tangent case, so each host selects its own Rust output. The matching C# full suites pass 1,360/1,360 with no skips on Windows and offline Linux; fixture coordinates compare within 1e-6. Offline Linux restore emitted NU1900 because vulnerability metadata was unavailable; cached packages restored and tests completed.

This adds broad curved-circle collision evidence; irregular cubic collision distributions, macOS validation, and the complete API/behavior audit remain open. The rough overall estimate remains around 77%.

## 0.8.0 seeded cubic-loop GraphPath collision matrix — 2026-12-08

Added a pinned Rust oracle for 48 deterministic cubic-loop pair collisions, including containment, partial overlap, disjoint, corner, identical, nested, and reversed-winding inputs. Windows/MSVC and offline Linux Rust 1.100.1 fixtures are byte-identical. The C# regression compares ordered graph positions and edges, labels, cubic controls, and edge kinds. The focused test passes, and the full Windows suite passes 1,361/1,361 with no skips.

An exact-tag follow-up audit corrected the earlier 0.3.1 factory report: with_offset, map_points, and from_connected_curves do not exist in the required 0.3.1 Rust tag, so they are not omissions and no such C# additions were retained. The iterator/list contract concern identified at this checkpoint is resolved in the later lazy GetSegments compatibility entry. The overall rough estimate remains around 77%; this matrix improves GraphPath distribution coverage without crossing a quarter milestone.

## Exact line API widths and tuple-field access — 2026-12-08

Exact-tag audits confirmed that both Rust baselines declare Line2D::which_side as i8. Changed the concrete C# line methods and their generic/tuple extensions from int to sbyte. The 0.8.0 LineCoefficients now retains its A/B/C names and helper operations while exposing mutable Item1/Item2/Item3 aliases, ToTuple, and implicit conversion to the corresponding three-value tuple.

The focused line suite passes 211/211 on Windows and Linux, including compile-time sbyte assignments through concrete and extension APIs and tuple-field mutation/conversion. The complete suites passed 1,361/1,361 on both hosts after the return-width and tuple conversion changes; only the alias mutability refinement followed those full runs. The 0.3.1 and 0.8.0 audits found no other high-confidence missing named APIs in their reviewed surfaces. The API inventory remains partial; the earlier iterator-contract narrowing is resolved in the later lazy GetSegments checkpoint. Overall rough progress remains about 77%; no requested quarter milestone was crossed.

## GraphPath and GraphEdge diagnostic formatting — 2026-12-08

Added ToRustDebugString formatter extensions for GraphPath and GraphEdge in both versioned namespaces. The point formatter callback represents Rust's generic fmt::Debug bound, while the helper preserves the pinned point/edge ordering and text layout. A probe against the exact 0.8.0 crate archive confirmed the output, including GraphPath::from_path's generated closing edge. A focused regression checks the exact structure for both C# baselines.

The overall estimate remains about 77%; this closes a diagnostic API behavior gap but does not cross a requested quarter milestone. The broader API and behavioral inventory remains in progress.

## Lazy path segment iteration — 2026-12-08

Added GetSegments() default enumeration to both versioned IBezierPath interfaces. Existing path implementations and C# callers keep the IReadOnlyList Segments property; paths backed by streams can implement GetSegments() alone, and the compatibility property materializes only when requested. Generic path factories, curve conversion, reversal, bounds, orientation, path debug output, stroking, rasterization, vectorization adapters, and graph construction now consume the iterator API; algorithms needing indexed access materialize once locally.

New list-free custom path tests cover each baseline's default list view, path copying, curve conversion, bounds, reversal, tuple adaptation, and GraphPath creation. Full suites pass 1,364/1,364 on Windows and Linux with no skips. This closes the known path-contract narrowing; the API/behavior inventory remains partial and the rough overall estimate stays near 77%.

## 0.8.0 adaptive curve-length Rust differential — 2026-12-08

Replaced the self-referential C#-only sampled-length check with direct oracle assertions for both `curve_length(curve, 0.5)` and the 1,000-subdivision chord reference on all five pinned length-test inputs. The fixture is generated from the published 0.8.0 crate archive and its dependency `roots` 0.0.8; the input vectors come from the full upstream checkout's length test family because the crate archive omits tests. Windows/MSVC and offline Linux Rust 1.100.1 outputs are byte-identical. The C# comparison uses a `1e-8` absolute tolerance. This closes one direct-numeric-oracle gap; overall rough progress remains near 77%, and the complete API/behavior audit remains open.

## 0.3.1 `search_bounds4` ordered-output differential — 2026-12-08

Added a direct Rust fixture for eleven scalar targets on the pinned curve `(1, -2, 3, 4)` with `min_size = 0.01`. The exact tag commit is `fccd933942532562557be2a61a706ebc0a1f1888`; the oracle uses `roots` 0.0.6 and cached semver-compatible non-roots dependencies in a disposable export. The `0.5` target returns two subdivision matches in the source's LIFO stack order (`0.4052734375`, then `0.06689453125`), which the earlier count-only assertion did not pin. Windows and offline Linux Rust 1.100.1 outputs are byte-identical (fixture SHA-256 `492B5344698998A754E0B1D3BB198134C4902725312DDB7A918EA70D70751431`). The new C# test compares every ordered result to the oracle within `1e-15`. Focused Windows validation passes; complete suites pass 1,365/1,365 on Windows and offline Linux .NET 8 with no skips. The rough overall estimate remains near 77%; no requested quarter milestone was crossed and the wider API/behavior inventory remains in progress.
## 0.3.1 full GraphPath collision graph — 2026-12-08

Strengthened the exact-tag `graph_path.rs::collide_two_rectangles` case. Its existing C# test previously checked collision status, 10 points, 12 edges, labels at the two crossing points, and following-edge links. A Rust 0.3.1 oracle now pins every ordered point slot and all 12 edges, including labels, controls, and uncategorised edge kinds. The fixture uses commit `fccd933942532562557be2a61a706ebc0a1f1888` and roots 0.0.6; Windows/MSVC and offline Linux Rust outputs are byte-identical (SHA-256 `73B05472E10E40FD16FAD21EB524C90CAF3B7947D30A87B14328734749246C15`). Focused validation passes, and full Windows and offline Linux suites both pass 1,365/1,365 with no skips. This tightens one named GraphPath behavior assertion; the overall estimate remains near 77% and the wider API/behavior audit remains open.

## 0.8.0 seeded irregular-cubic GraphPath collision differential — 2026-12-08

Added a 24-case Rust oracle matrix for pairs of independently perturbed, closed six-cubic loops. Six angular anchors alternate between outer and inner radii; each segment also varies its tangent handle lengths and modest normal offsets, producing non-symmetric concave curves. The pair cases cover four disjoint, four contained, and sixteen partial-overlap inputs, with reversed windings mixed in; partial-overlap outputs contain two crossings per pair. The generator serializes every path coordinate into the case header, so C# consumes the exact host-specific Rust inputs rather than reproducing `StdRng`.

The oracle uses published `flo_curves` 0.8.0 crate source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`), `roots` 0.0.8, and cached `rand` 0.9.5. Windows/MSVC and offline Linux Rust 1.100.1 cases have matching graph counts and topology but distinct floating-point fixtures. The C# test compares all ordered point slots, edges, labels, controls, and edge kinds; both complete Windows and offline Linux .NET 8 suites pass 1,366/1,366 with no skips. Fixture hashes and generator provenance are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The rough progress estimate remains near 77%; broader GraphPath scales/topologies, macOS validation, and the complete API/behavior audit remain open.
## 0.8.0 affine GraphPath collision scale and translation — 2026-12-08

Added four pinned Rust `GraphPath::collide` cases using the same curved circle pair at its baseline scale, 10x scale, 0.001x scale, and a translation to coordinates around (1e8, -1e8). The oracle uses the published `flo_curves` 0.8.0 archive and `roots` 0.0.8. The test compares the complete ordered graph with scale-aware geometric tolerances and an allowance based on the translation's double-precision ULP. It checks topology, endpoints, labels, controls, and edge kinds exactly.

The tiny case produces 11 points and 14 edges instead of the 10 points and 12 edges in the other cases. This is pinned upstream behavior caused by the fixed absolute collision snapping threshold, so the port must not assume uniform-scale invariance. Windows/MSVC and Linux Rust outputs have matching graph counts/topology and distinct floating-point fixtures (SHA-256 `F33DC5B690AB9F73280D6E4886F2E3EBE16C8ACF524233630AA8CD781078227F` and `7E047E42DE362BC4429030CB691A6AACF7340E58D9BE530D298F17AA16D6B289`, respectively). The focused C# test and full .NET 8 suite pass on Windows and Linux (1,367/1,367, no skips); overall rough parity remains near 77% with no new milestone crossed by this increment; the broader API/behavior inventory remains open.

## 0.8.0 offset three-notch concave-fill differential — 2026-12-08

Extended the irregular concave-fill corpus with a three-notch perimeter at origin offset (250,175) and seed (262,225). The Rust oracle and C# test compare the complete ordered fitted curves, including every start point, control pair, and endpoint. A separate 500×350 path-contour probe compares inside/outside samples away from polygon edges against the input polygon. Windows and Linux Rust outputs are byte-identical (SHA-256 5E0832472EB53231EE17AEAE9A61EE4063F3B9BD28DF025E5861E7FD55951BEE). Focused tests and full suites pass 1,367/1,367 on Windows and Linux with no skips. This adds one asymmetric-origin case while broader irregular boundary coverage and the API/behavior audit remain open.

## 0.8.0 sampled-contour live reference regression — 2026-12-08

Added a focused test proving that ContourFromDistanceField observes sample-array mutations made through its reference-type distance-field object after the adapter is constructed, matching repeated reads through Rust's borrowed wrapper for the common reference-type representation. The focused test passes, and complete Windows and Linux suites pass 1,368/1,368 with no skips. Passing an arbitrary custom struct field by value remains the documented C# limitation.

## Correction: 0.3.1 path API boundary — 2026-12-08

An earlier API entry incorrectly attributed `map_points`, `with_offset`, and `from_connected_curves` to the 0.3.1 path traits. Inspection of the exact tag `fccd933942532562557be2a61a706ebc0a1f1888` shows these methods are absent from `BezierPath` and `BezierPathFactory`; they belong to the later 0.8.0 baseline. The erroneous 0.3.1 methods were removed from built-in and tuple-backed paths, the self-typed interface, and `PathFactoryOperations`. The 0.8.0 API remains unchanged.

## Generic curve section borrow limitation — 2026-12-08

A source audit found that Rust `CurveSection` stores a borrow of any `BezierCurve`, while C# `CurveSection<TCurve,TPoint>` stores `TCurve` by value. Reference-type curves retain object identity, but mutable custom struct curves are snapshots inside a section and do not reproduce Rust live-borrow behavior. The existing C# generic interface and return types cannot safely retain an ordinary long-lived ref to a caller-owned struct; the limitation is now recorded in `docs/API_DIFFERENCES.md`. Curve fitting and ordinary curve/section APIs were otherwise covered by the audited surface and existing tests.

## CurveSection caller-selected output factories — 2026-12-08

The exact 0.3.1 and 0.8.0 Rust `BezierCurve` trait provides generic reverse and subdivide output factories, inherited by curve sections. C# retained those defaults on `IBezierCurve`, but the concrete and generic section classes exposed only built-in `Curve<TPoint>` conveniences. Added generic factory overloads to all four section classes and regressions that call them directly using an alternate factory, checking reversed endpoints and subdivision continuity in both baselines. The focused tests pass 2/2.

## 0.8.0 line-ray behind-origin behavior — 2026-12-08

The pinned `line_intersects_ray` implementation restricts only the finite-line parameter and does not require the intersection parameter to be nonnegative along the ray. Added a regression where an upward ray crosses its finite line behind the ray origin; the expected intersection is still returned, matching exact source arithmetic. The focused Windows test passes; full suites pass 1,372/1,372 on Windows and offline Linux with no skips. Offline Linux restore emits NU1900 because the vulnerability feed is unreachable; cached packages restore successfully.

## Equal-angle circular arc behavior — 2026-12-08

A source-test inventory initially suggested an omitted 0.3.1 circularity case, but exact tag inspection corrected that attribution: neither pinned Rust version includes that named equal-angle sweep test. Their `CircularArc::to_bezier_curve` implementations do divide by `sin(theta / 2)`, so a zero sweep produces coincident finite endpoints and non-finite control coordinates. Added explicit C# regressions for both baselines to guard this observed source arithmetic; focused tests pass 2/2, and full Windows and offline Linux suites pass 1,374/1,374 with no skips.

## 0.8.0 caller-selected cubic bounds output — 2026-12-08

The exact 0.8.0 Rust `bounding_box4` free function accepts any caller-selected `BoundingBox` implementation. C# exposed only tuple output in `V0_8_0.Bezier.BezierAlgorithms`, while the equivalent 0.3.1 overload already supported custom bounds. Added the generic 0.8.0 overload and a custom `IBoundingBox` regression that compares its extrema with tuple output. The focused test passes, and complete Windows and offline Linux suites pass 1,375/1,375 with no skips.

## 0.8.0 sweep signature adaptations — 2026-12-08

The pinned Rust `sweep_self` and `sweep_against` infer bounds through `HasBoundingBox` and yield references to items. The C# helpers require a bounds selector and return `TItem` values; reference-type objects preserve identity, but struct items are copied during `IEnumerable<T>` enumeration. This is recorded as a language/API adaptation. No direct reference-yielding equivalent can be safely generalized through the existing C# enumerable contract.

## 0.8.0 concave GraphPath seam ray assertions — 2026-12-08

Strengthened `RayAlongAConcaveBoundarySeamStillEntersTheShape`. The pinned Rust `concave_collision_breakdown` test checks that one collinear and one normal hit survive each processing stage; the C# test previously checked only two final hits for the seam and nearby rays. The C# regression now pins ordered positions, line parameters, and non-intersection flags for both rays, within tight floating-point tolerance. Focused testing passes; complete Windows and offline Linux suites pass 1,375/1,375 with no skips.

## 0.3.1 rectangle-union ordered output — 2026-12-08

Tightened all six shared-point rectangle union variants in `PathBooleanV031Tests`: the helper now asserts the Rust-pinned start point `(1,1)` and every endpoint in exact order instead of accepting cyclic shifts or reversed winding. Both `PathAdd` and `PathAddChain` are checked for each segmentation and winding combination. The focused test passes; complete Windows and offline Linux suites pass 1,375/1,375 with no skips.

## Supplemental 0.3.1 facade — contour fixtures from 0.8.0 — 2026-12-08

The exact 0.3.1 tag has no vectorization module; these are supplemental 0.3.1-style facade checks based on the 0.8.0 Rust tests, not evidence of 0.3.1 baseline parity.

Added focused tests in `ContourTracingV031Tests.cs` mirroring the Rust `tests/bezier/vectorize/marching_squares_tests.rs::circle_path_from_contours` and `::circle_path_from_distance_field` at source commit `59e235e20cf1d2de919d257a9eead53f49671128` (flo_curves 0.8.0). Both use a 100×100 radius-30 input and measure fitted curves against the Rust test center `(51,51)`. The sampled-contour case requires one path and maximum radial error at most 1.5 pixels. The signed-distance case uses `sqrt(x²+y²)-30`, fits at accuracy 0.1, and requires one path, fewer than 10 curves, and maximum radial error at most 0.2 pixels. These match the upstream's property bounds, so no exact-output fixture is needed.

The complete Windows and offline Linux suites pass 1,381/1,381 with no skips. The offline Linux restore reports nonfatal NU1900 because the NuGet vulnerability feed is unreachable; cached packages restore and tests pass.
## Supplemental 0.3.1 facade — topology fixtures from 0.8.0 — 2026-12-08

The exact 0.3.1 tag has no vectorization module; these supplemental facade checks use 0.8.0 fixtures and are not evidence of 0.3.1 baseline parity.

Added `TripleDiagonalSamplesTraceThreeClosedLoopsFrom080Fixture` and `PerimeterWithoutGridEdgeSamplesTraceTwoClosedLoopsFrom080Fixture` to `ContourTracingV031Tests.cs`, matching the exact 3×3 and 5×5 U8 grids in the Rust `tests/bezier/vectorize/marching_squares_tests.rs::triple_loops` and `::perimeter_without_edges` tests at source commit `59e235e20cf1d2de919d257a9eead53f49671128` (flo_curves 0.8.0). The regressions assert the 0.8.0 source loop counts (three and two) and that every resulting loop is nonempty and closed. Full Windows and offline Linux suites pass 1,383/1,383 with no skips.
## 0.8.0 direct concave-outline trace — 2026-12-08

Added `PathConcaveTraceV080Tests.cs` and `concave_trace_oracle_080.rs` against the published `flo_curves` archive (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, roots 0.0.8). The test compares every ordered `(x,y,What)` output from `TraceOutlineConcave` on the asymmetric C polygon with center `(12,50)`, both with complete rays (194 source hits) and with a deterministic blind wedge for normalized ray angles `[0,0.3)` (206 hits, including the two synthetic `None` points). Windows/MSVC and Linux fixtures differ in output coordinates, so the test selects the host-specific file. Rust output rows are otherwise compared at `1e-9` coordinate tolerance.

## Interior-stationary-tangent offset oracle — 2026-12-08

Added `CurveOffsetCuspRustOracleTests.cs` for the cubic `P0=(0,0), P1=P2=(1,0), P3=(0,0)`, whose derivative vanishes at `t=0.5`. The 0.3.1 tag (`fccd933942532562557be2a61a706ebc0a1f1888`, roots 0.0.6) `offset` returns one finite segment (fixture SHA-256 `C04DC53B7417FDBF049262F83FA4DA3ADE78340A48A0E0AD39C7C6955D54FBA7`). The published 0.8.0 archive returns 8 segments for `offset`, 1 for `offset_scaling`, and 7 for LMS sampling with 16 samples/error 0.01; all ordered controls and endpoints are pinned (fixture SHA-256 `15D9173AD73EE18483D9622042A8300B979C7D0E495F8AF35176C345792729BA`). Both finite fixture outputs match byte-for-byte on Windows and Linux.

An isolated Rust 0.8.0 call to adaptive `offset_lms_subdivisions` on this cusp did not return within a 10-second process cap. It is excluded from routine C# tests; `cusp_offset_subdiv_timeout_080.rs` preserves the probe and must be run under an external timeout. Full Windows and offline Linux suites pass 1,388/1,388 with no skips. Linux restore emits nonfatal NU1900 because NuGet vulnerability metadata is unavailable offline; cached packages restore and tests pass.

## 0.8.0 irregular concave-fill expansion — 2026-12-08

Expanded the pinned `PathConcaveFillAlgorithms` geometry oracle from seven to ten polygons with an alternating multi-notch comb, an eight-point concave star, and a deep zig-zag channel. The C# test compares all ordered curves for all outputs, including the six output paths from the zig-zag case, and checks star-shape interior samples away from the boundary. The extra multi-notch fixture matches across Windows and Linux; the star and zig-zag outputs use host-specific fixtures generated from the SHA-verified official 0.8.0 archive and `roots` 0.0.8. Full ordered geometry tests pass; broader irregular concave-fill inputs and the overall API/behavior inventory remain open.


## 0.3.1 GraphPath line-endpoint rays — 2026-12-08

Added four cases matching `tests/bezier/path/rays.rs::ray_hitting_start_and_end_of_line_1` through `_4` at the exact 0.3.1 release commit `fccd933942532562557be2a61a706ebc0a1f1888` (roots 0.0.6). They cover a ray through both adjacent line endpoints, two slight perturbations of the lower endpoint, and a shifted upper endpoint. Each source case requires an even hit count of exactly two. The focused four-case theory passes, and the full Windows and offline Linux .NET 8 suites pass 1,392/1,392 with no skips. Together with the existing branch, apex, tangent, near-coincident curve-ray, curve-endpoint, and glancing regressions, this maps all 22 named tests in the exact 0.3.1 `tests/bezier/path/rays.rs` file to C# tests. The rough parity estimate remains near 77%; this adds source-backed boundary coverage without crossing a quarter milestone.

## 0.8.0 ordinary-scale raw line normal — 2026-12-08

Added `OrdinaryScaleStraightLineHasRawUpwardNormal` to `CurveNormalV080Tests.cs`, translating the exact published 0.8.0 `tests/bezier/normal.rs::normal_for_line_is_straight_up` input `(0,0),(3,0),(7,0),(10,0)` at `t=0.5`. The assertion checks `NormalAtPos` directly without unit normalization, as the Rust test does. The focused test passes 1/1; full Windows and offline Linux .NET 8 suites both pass 1,393/1,393 with no skips. The overall rough parity estimate remains near 77%; this closes one named assertion and does not cross a requested quarter milestone.

## 0.3.1 dimension-generic tuple-line APIs — 2026-12-08

Added `TupleLineAndCurveConversionSupportThreeDimensionalCoordinates` to `TupleLineV031Tests.cs`. A custom `ICoordinate` with three components verifies the pinned `Line::pos_for_point` behavior on `(1,2,3)`–`(1,2,9)` for `(1,2,6)`, then exercises generic tuple-line-to-Bézier conversion and checks all endpoints and controls. This extends the line API regression coverage beyond `Coord2` without changing production code. Focused validation passes; full Windows and offline Linux .NET 8 suites both pass 1,394/1,394 with no skips. The rough parity estimate remains near 77%, with no requested quarter milestone crossed.

## 0.8.0 affine irregular-cubic GraphPath matrix — 2026-12-08

Added a four-case differential matrix for one fixed irregular six-cubic partial-overlap pair: baseline, 10× uniform scale, 0.001× uniform scale, and translation near `(1e8,-1e8)`. The C# test reconstructs each pair from the serialized original coordinates, applies the transform, and compares ordered points, edge topology/order, labels, controls, and edge kinds against the exact published 0.8.0 archive source (`59e235e20cf1d2de919d257a9eead53f49671128`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`) with roots 0.0.8. Windows/MSVC and offline Linux Rust 1.100.1 outputs have matching topology and labels; two numeric rows differ by at most `1.4901161193847656e-8`, so host-specific fixtures are retained. The 0.001× case returns 16 points/22 edges versus 14/16 in the other three cases. Focused comparisons pass on Windows and Linux; full Windows and offline Linux .NET 8 suites both pass 1,395/1,395 with no skips. Fixture provenance and hashes are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The rough parity estimate remains near 77%; no requested quarter milestone was crossed.

## 0.8.0 private vector storage and generic sections — 2026-12-08

Removed the unpinned public getters for marching-parabola squared-distance storage and the source objects held by scaled contour/distance-field wrappers. Internal adapters retain their required access; the reflection test verifies the 0.8.0 and supplemental 0.3.1 wrapper surfaces. Added custom `IBezierCurve` source cases for both pinned `CurveSection` implementations, checking mapped points, original parameter ranges, subsection composition, and clone behavior. Focused tests pass 8/8; full Windows and offline Linux .NET 8 suites both pass 1,398/1,398 with no skips. The API audit also recorded an open `usize`→`int` narrowing for contour sizes and positions, which the following milestone addresses.

## `usize` contour dimensions and positions — 2026-12-08

Changed the 0.8.0 `ContourSize` and `ContourPosition` public components to `nuint`, matching the pinned Rust `usize` range on the current platform. `MarchingParabolaDistanceField.FromIntercepts` and `FromPathRegion` now expose `nuint` dimensions, with signed `int` convenience overloads that reject negative dimensions. The supplemental 0.3.1 vectorization facade now follows the same unsigned representation; those raster types do not exist in the exact 0.3.1 Rust tag. Checked conversions guard .NET array, indexing, and iterator limits, while public contour value structs preserve values above `int.MaxValue`. Raster queries preserve Rust's saturating float-to-`usize` conversion and flat-index behavior. Added range, negative-constructor, and oversized-allocation regressions for both facades, and updated affected fixtures to use checked conversions where they cross into arrays. Focused v0.3.1 regressions pass 21/21; the full Windows .NET 8 suite passes 1,404/1,404 without skips. Linux rerun was unavailable because Docker denied access to its Linux engine pipe.

## Remaining 0.8.0 `usize` API parameters — 2026-12-08

Aligned the public Bézier component selector, uneven subdivision counts, Newton-Raphson iteration counts, and both `CenterPath` border families with Rust `usize` using `nuint`. Signed `int` compatibility overloads reject negative values. Lazy walking and Newton loops preserve counts above `int.MaxValue`; the component selector is checked when crossing to the existing `ICoordinate.Get(int)` contract. Added tests for large native-width values, negative compatibility values, and centered path dimensions. Focused tests pass 7/7; the full Windows and offline Linux .NET 8 suites both pass 1,411/1,411 without skips. The published 0.8.0 crate archive remains the release API baseline; its Git tag exposes a predicted-t fitting method absent from the archive, so the tag-only method is not added. Exact 0.3.1 API review confirms that normalization, curve features, tangent evaluation, generic MovePoint, and generic Offset behavior are represented, though some public type shapes differ idiomatically. It also records two compatibility gaps for follow-up: the shared C# coordinate contract uses int rather than Rust usize for component count/indexing, and there is no generic tuple bounding-box adapter equivalent to Rust's (Point, Point) implementation. The Circle arc snapshot has equivalent behavior for safe Rust usages because the source borrow prevents mutation while the arc is live. The rough parity estimate remains near 77%, with no requested quarter milestone crossed.

## 0.3.1 tuple-backed bounding boxes — 2026-12-08

Added `TupleBounds<TPoint>` as a versioned adapter for the exact 0.3.1 `BoundingBox for (Point, Point)` implementation at tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. It preserves stored tuple order and exposes normalized `Min`/`Max`, empty and point-sequence factories, union, overlap, and implicit tuple conversions. Curve bounds and axis-aligned transforms accept it through the existing generic bounding-box contract. Three focused regressions cover reversed coordinates, overlap/union/empty behavior, tuple conversion, and generic curve/transform integration. The focused tests pass 3/3; full Windows and offline Linux .NET 8 suites both pass 1,414/1,414 without skips. The tuple-bounds compatibility gap is closed; the shared coordinate component count/index `usize` surface remains under review. The rough parity estimate remains near 77%; no requested quarter milestone was crossed.

## 0.3.1 concrete line component parity — 2026-12-08

Updated `Line<TPoint>.PosForPoint` to scan all coordinate components instead of only X and Y, matching `src/line/line.rs` at exact tag `0.3.1` (`fccd933942532562557be2a61a706ebc0a1f1888`). A custom coordinate implementing the 2D interface with a third component now returns the same parameter as the Rust generic line implementation. The focused line tests pass 5/5; full Windows and offline Linux .NET 8 suites both pass 1,415/1,415 without skips. No quarter milestone crossed; the rough estimate remains near 77%.

## 0.8.0 provider-based sweeps — 2026-12-08

Added overloads for `SweepSelf` and `SweepAgainst` that read bounds from items implementing `IHasBoundingBox<TPoint>`, matching Rust's provider-based usage while keeping callback overloads available. C# callers specify both `<TItem, TPoint>` because the compiler cannot infer the associated point type from a generic constraint. Pair ordering and candidate results continue to use the shared implementation. The focused provider-sweep test passes 1/1; full Windows and offline Linux .NET 8 suites both pass 1,416/1,416 without skips. The rough parity estimate remains near 77%; no quarter milestone crossed.

## 0.8.0 generic bounding-box providers — 2026-12-08

Refactored `IHasBoundingBox<TPoint>` to require the Rust-shaped `GetBoundingBox<TBounds>()` method, so custom providers can construct caller-selected bounds without first implementing the built-in `Bounds<TPoint>`. A default non-generic `GetBoundingBox()` remains as a convenience. The built-in curve, graph-edge, and bounds types implement the generic contract, and provider-based sweeps request `Bounds<TPoint>` explicitly. A custom provider test selects a custom bounds type and exercises both sweep overloads. Full Windows and offline Linux suites both pass 1,416/1,416 without skips. The rough parity estimate remains near 77%; no quarter milestone crossed.

## Native-sized coordinate dimensions and indices — 2026-12-08

Migrated the shared `ICoordinate<T>` contract and both versioned coordinate surfaces from `int` to `nuint` for component counts and component access. Updated generic loops, bounds, line helpers, curve solvers, and the internal cubic coefficient selector; both public `BezierCoefficients` APIs now accept `nuint`, with signed `int` compatibility overloads that reject negative values. Coordinate buffers and GraphPath component arrays use checked conversions only where .NET span/array lengths require `int`. Added 0.3.1 selector coverage and updated coordinate dimension assertions and custom coordinate implementations. Focused selector tests pass 4/4; full Windows and offline Linux .NET 8 suites both pass 1,417/1,417 without skips. The known shared coordinate-width gap is closed; the rough parity estimate remains near 77%, with no quarter milestone crossed.

## Custom normal strategy — 2026-12-08

Added a static virtual `IVectorCoordinate2D<T>.ToNormal(point, tangent)` customization point and routed `ToNormal` in both version namespaces through it. The default maps the tangent to `(-tangent.Y, tangent.X)`, while custom coordinate structs can provide the Rust `Normalize`-style behavior specific to their representation. A custom-coordinate regression proves dispatch for both 0.3.1 and 0.8.0. The focused test passes 1/1; full Windows and offline Linux .NET 8 suites both pass 1,418/1,418 without skips. No quarter milestone crossed; the rough non-binding parity estimate remains near 77%.

## 0.8.0 LMS offset custom-normal parity — 2026-12-08

Fixed the direct and generic `OffsetLmsSampling` and `OffsetLmsSubdivisions` APIs to call `TPoint.ToNormal(point, unitTangent)` for each source sample. The published 0.8.0 Rust archive passes both the sampled point and tangent into `Normalize::to_normal`; the C# paths had bypassed the customization and hardcoded a 90-degree rotation. A custom-coordinate test exercises all four APIs and confirms their fitted output starts at the custom normal offset. Focused normal tests pass 2/2; the full Windows and offline Linux .NET 8 suites both pass 1,419/1,419 without skips. The rough non-binding estimate remains near 77%; no milestone crossed.

## 0.8.0 graph-ray overlap threshold parity — 2026-12-08

Replaced the C# `CloseDistance` fallback in edge-overlap classification with the pinned Rust signed `SMALL_DISTANCE` comparisons, including the source's duplicated second-curve control-2 term. Added focused positive-offset and negative-offset cases to pin the source asymmetry. The focused regression passes 1/1; complete Windows and offline Linux suites both pass 1,420/1,420 with no skips. The rough non-binding parity estimate remains near 77%; no milestone crossed.

## Native-width lazy contour scanline iteration — 2026-12-08

Updated the 0.3.1 and 0.8.0 `ContourInterceptsIterator` implementations to use a `double` height/scan position like the Rust iterator, removing the eager checked cast to `int`. Added custom-contour regressions that request only the first row from a height of `int.MaxValue + 1`, proving enumeration remains lazy and native-width. Focused iterator tests pass 4/4; complete Windows and offline Linux suites both pass 1,422/1,422 with no skips. The rough non-binding parity estimate remains near 77%; no milestone crossed.

## Supplemental row/column span native-width parity — 2026-12-08

Removed the supplemental rounded-intercept clamp at `int.MaxValue`; row and column bounds now retain ceiling-rounded values up to the native unsigned coordinate limit, consistent with Rust's `f64 as usize` behavior. Added custom row/column span coverage at 2,147,483,648..2,147,483,649. Focused range tests pass 6/6; full Windows and offline Linux suites both pass 1,423/1,423 without skips. This corrects a retained supplemental facade; the exact 0.3.1 Rust tag has no rasterization/vectorization modules. The rough non-binding parity estimate remains near 77%; no milestone crossed.

## 0.3.1 GraphPath ray ordering parity — 2026-12-08

Replaced the C# 0.3.1 overlap-aware, direction-dependent tie handling and total float ordering with the exact tag comparator: partial `LineT`, then start-point index, then edge index. The identical-rectangle regression now checks the pinned sort keys for forward and reverse rays instead of imposing label ordering absent from the source comparator. All 58 `GraphPathV031Tests` pass; the complete Windows and offline Linux .NET 8 suites both pass 1,423/1,423 without skips. The rough non-binding parity estimate remains near 77%; no milestone crossed.

## 0.3.1 path API surface correction — 2026-12-08

Removed `MapPoints`, `WithOffset`, and connected-curve construction from the built-in and tuple-backed 0.3.1 paths and the self-typed interface; removed the 0.3.1-only `PathFactoryOperations` helper. The exact 0.3.1 Rust `BezierPath`/`BezierPathFactory` traits contain none of these members; they remain in the 0.8.0 namespace. A reflection regression verifies their absence from both concrete path types, the interface, and the assembly. Focused path tests pass 16/16; full Windows and offline Linux suites both pass 1,423/1,423 without skips. The rough non-binding parity estimate remains near 77%; no milestone crossed.

## 0.8.0 GraphPath candidate sort parity — 2026-12-08

Aligned GraphPath edge-candidate ordering with Rust 0.8.0's stable `partial_cmp` comparator, which treats `-0.0` and `+0.0` as equal and falls back to source order. Two published-crate oracle probes with signed-zero bounds produced identical Rust and C# graph output before the change; this correction closes a source-level ordering discrepancy without claiming a newly observed public behavior difference. A fresh Windows .NET 8 build and full test run pass 1,423/1,423 with no skips. The 0.8.0 nearest-point/search and 0.3.1 curve-intersection/search audits found no actionable mismatches. The rough non-binding estimate remains near 77%; no quarter milestone crossed.
## 0.8.0 multi-branch nearest-point and search oracle coverage — 2026-12-08

Added two nearest-point regressions from the published 0.8.0 crate archive for cubics with competing interior minima, pinning both an earlier winning basin and a later winning basin to Rust parameters and point coordinates. Added a `SearchBounds4` regression for a scalar cubic crossing the target in three disjoint branches; it pins all three exact dyadic parameters and Rust's descending traversal order. Rust archive and C# probes returned matching results. Focused tests pass 21/21 for nearest-point and 4/4 for curve search; the full freshly built Windows .NET 8 suite passes 1,426/1,426 with no skips. The rough non-binding estimate remains near 77%; no quarter milestone crossed.
## 0.8.0 path-factory default for built-in curves — 2026-12-08

Added the Rust-shaped `IBezierPathFactory.FromConnectedCurves` static default for `IEnumerable<Curve<TPoint>>`, enabling generic factory callers to construct custom path types directly through the factory contract. The default preserves the source empty-input origin behavior and enumerates connected segments once. An attempted fully generic `TCurve` static-interface default passed the focused Linux case but failed two full-suite cases with CLR `VerificationException` when `TPoint` was a generic parameter; that variant was replaced with this built-in-curve overload. `PathFactoryOperations.FromConnectedCurves<TPath,TCurve,TPoint>` remains the generic route for arbitrary curve types. Focused Windows and Linux tests pass 1/1; full Windows and offline Linux suites both pass 1,426/1,426 with no skips. The rough estimate remains near 77%; no quarter milestone crossed. The arbitrary-curve operation is still a helper rather than a generic factory-interface member.

## Path reversal and generic bounds parity — 2026-12-08

Pinned-source review found a baseline-specific open-path reversal behavior: 0.3.1 retains the original start point and reverses curve/control-point order, while 0.8.0 starts at the original final endpoint. Updated the concrete and generic 0.3.1 reverse operations and the tuple-backed/streaming expectations to preserve that exact behavior. Also corrected exact and fast generic path bounds in both baselines to calculate caller-selected bounds per curve and fold through the selected `UnionBounds`; empty paths use `FromMinMax(origin, origin)`. Added tracking-bound regressions across concrete, tuple-backed, and interface paths, including empty paths. Full Windows and offline Linux .NET 8 suites both pass 1,428/1,428 with no skips. The rough estimate remains near 77%; no 25%, 50%, 75%, or final-stretch milestone crossed.

## 0.8.0 generic GraphPath ray parameterization — 2026-12-08

The exact source passes the caller's `Line` through GraphPath ray collision processing and uses `ray.pos_for_point` for collision points found at exits from collinear edge runs. C# previously reduced a custom `ILine<TSelf,TPoint>` to its endpoint pair, silently substituting the default parameterization. The generic overload now forwards `PosForPoint` to the collinear-exit calculation while retaining endpoint-derived parameters for ordinary curve-ray intersections, matching Rust's separate helpers. A regression using the existing intersecting-triangle collinear-ray fixture failed before the fix and passes after it; the existing 0.8.0 ray-branch tests pass 7/7. Full Windows and offline Linux .NET 8 suites both pass 1,429/1,429 with no skips. The rough overall estimate remains near 77%; no requested milestone threshold crossed.

## 0.8.0 circular distance-field native-width dimensions — 2026-12-08

Changed the analytic circle diameter stored by `CircularDistanceField` from `int` to `nuint` and routed `WithRadius` and `WithCenterOffset` through the existing Rust-compatible unsigned float conversions before native-width arithmetic. New regressions cover a radius and an offset that both produce a diameter of 2,147,483,649, beyond `int.MaxValue`. The focused circular-field suite passes 21/21; full Windows and offline Linux .NET 8 suites both pass 1,431/1,431 without skips. This permits native-width dimension reporting; platform array/span limits remain at checked allocation boundaries. The rough parity estimate remains near 77%; no requested milestone threshold crossed. A separate audit found marching-squares contour edge IDs still narrow native-width coordinates to `int` and remains open for a follow-up.

## 0.8.0 direct contour tracing native-width edge IDs — 2026-12-08

Changed the encoded `ContourEdge.Value`, coordinate encoder/decoder, and direct `TraceContoursFromEdges` graph keys from `int` to `nuint`, matching Rust's `usize` edge IDs. A regression traces the four cells around a tiny loop against a declared contour width of 2,147,483,648 and validates the decoded coordinates without allocating a grid of that size. The shared edge type also feeds legacy 0.3.1 adapters, so those adapters now perform checked casts back to their existing `int` representation. Focused 0.8.0 and 0.3.1 contour-tracing tests pass 23/23. Full Windows and offline Linux .NET 8 suites both pass 1,432/1,432 with no skips. The scan-generated route's remaining height/x narrowing was addressed in the following checkpoint; array-backed APIs still retain checked .NET indexing limits. The rough estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 scan-edge iteration native-width parity — 2026-12-08

Updated `InterceptScanEdgeIterator` to preserve native-width x positions and lazily enumerate contour rows without narrowing the reported `nuint` height to `int`. The row cursor remains `double`, matching the published Rust iterator's `f64` y position. Added regressions for a first edge on a contour taller than `int.MaxValue` and for a first edge whose x position exceeds `int.MaxValue`. Focused iterator and contour-tracing tests pass 20/20. Full Windows and offline Linux .NET 8 suites both pass 1,434/1,434 without skips. Interval endpoints remain `double`, so exact x positions beyond `2^53` are a representational limit; array-backed contour APIs retain checked .NET allocation limits. The rough estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 flattened distance-field containment lookup — 2026-12-08

Changed `PointIsInside` to flatten `x + y * width` and check the backing storage index as the Rust method does, rather than rejecting x/y coordinates independently. A regression pins the resulting row alias for `(width, 0)` on a fully filled 2×2 field and verifies a coordinate whose flattened index is outside the field returns false. The focused distance-field class passes 12/12. This deliberately retains the release's observable flattened lookup behavior; full Windows and offline Linux suites both pass 1,436/1,436 with no skips. The rough overall estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 `SweepAgainst` target-first lazy enumeration — 2026-12-08

Moved source enumerator acquisition and its first `MoveNext` until after `SweepAgainst` retrieves a target item. This matches Rust's target-first iterator advancement and makes an empty target sequence leave the source untouched. A side-effecting source regression failed before the change and now passes; the complete sweep test class passes 10/10. Full Windows and offline Linux .NET 8 suites both pass 1,436/1,436 with no skips. Existing pair ordering and collision outputs remain covered by their Rust fixtures. The rough estimate remains near 77%; no requested milestone threshold crossed.

## 0.3.1 GraphPath reciprocal accuracy-grid rounding — 2026-12-08

Changed `CombineOverlappingPoints` to calculate `multiplier = 1 / accuracy`, round `position * multiplier`, and snap with `gridCoordinate / multiplier`, matching the pinned Rust arithmetic order. A half-cell regression using exact values for which division and reciprocal multiplication round to opposite sides failed before the change and passes now; the existing ordinary-neighbor case also passes. Full Windows and offline Linux .NET 8 suites both pass 1,438/1,438 with no skips. The rough overall estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 concave-fill NaN minimum-gap comparison — 2026-12-08

Changed the gap-removal guard to the source predicate `gapSquared <= minimumGapSquared`. For `minimumGap = NaN`, Rust's comparison is false and removes no gaps; the prior C# inverse `>` test incorrectly proceeded to remove candidate gaps. Added a sparse-doughnut outline comparison against the `MinGap = null` result. The new test failed before the change and passes afterward; all 14 `PathConcaveFillV080Tests` pass. Full Windows and offline Linux .NET 8 suites both pass 1,438/1,438 without skips. The rough estimate remains near 77%; no requested milestone crossed.

## Generic overlap `TForPoint` dispatch — 2026-12-08

Updated both baseline `OverlappingRegion` APIs and the shared helper to invoke each input curve's `TForPoint` for endpoint queries instead of always solving from raw controls. A custom 0.8.0 `IBezierCurve` whose `TForPoint` returns a deliberately distinct result produced a non-null overlap before the fix and now returns the Rust-matching null result. Focused overlap tests pass 9/9; full Windows and offline Linux .NET 8 suites both pass 1,439/1,439 with no skips. The rough estimate remains near 77%.

## Generic curve clipping `Section` dispatch — 2026-12-08

Both pinned Rust versions call `section(0, 1)` on each curve before entering the clipping algorithm. The generic C# overloads had instead initialized clipping from the original control points, bypassing custom `IBezierCurve.Section` implementations. Updated both baselines to initialize from their returned sections and added custom-curve regressions where sectioning collapses the curve, so an intersection from the raw controls must disappear. The focused tests passed 2/2 and the full Windows and offline Linux .NET 8 suites passed 1,441/1,441 with no skips. The rough non-binding parity estimate remains near 77%; no milestone threshold crossed.

## Generic curve section dispatch follow-up — 2026-12-08

Continued the custom-curve audit after the clipping fix. The 0.8.0 generic curve-length method now begins from the curve's `Section(0,1)`; the generic even/uneven walkers return sections through `curve.Section(...)`; and generic scaling offsets create feature spans through the override. Generic overlap validation in both baselines now accepts per-curve section-control callbacks and preserves the source's reversed-range handle swap. The generic 0.3.1 offset now also creates its initial feature spans through `curve.Section(...)`. Added custom section-override tests covering length, both 0.8.0 walkers, scaling-offset dispatch in both versions, and overlap validation in 0.3.1 and 0.8.0. Focused dispatch and offset tests pass 58/58; full Windows and offline Linux .NET 8 suites both pass 1,445/1,445 with no skips. The rough estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 custom distance-field rows beyond height — 2026-12-08

The pinned adapter floors the requested row and scans the field width without an early `row >= height` return. C# had returned an empty list before consulting a custom `ISampledSignedDistanceField`. Removed that guard and added a 2×1 custom field that reports negative values for all positions; querying `y == height` now returns the Rust-matching interval `[0,2)`. This is a source-level custom-field parity case; the existing built-in field still yields an empty result outside its stored values. The focused field tests pass 4/4, and full Windows and offline Linux .NET 8 suites both pass 1,446/1,446 with no skips. The rough overall estimate remains near 77%; no milestone threshold crossed.

## roots 0.0.6 and 0.0.8 signed-zero cubic root — 2026-12-08

Both exact roots release tags use `-a0.cbrt()` for the depressed-cubic `a1 == 0` branch. With `a0 = -0.0`, Rust preserves the cube-root sign and returns positive zero after negation; C#'s `Math.Pow` path had returned negative zero. `RustCbrt` now returns either signed zero unchanged before the power fallback. The bit-level regression failed before the change and now passes for both roots-version modes; the focused polynomial random/stress oracle tests pass 3/3. Full Windows and offline Linux .NET 8 suites both pass 1,447/1,447 with no skips. The rough overall estimate remains near 77%; no milestone threshold crossed.

## 0.8.0 empty-path brush-stroke offset — 2026-12-08

`DaubsFromPath` now computes the offset for an empty path instead of returning the origin early. The pinned `Bounds::empty()` uses the origin, and the source still applies the radius and one-pixel margins when no curves exist, yielding `(-2,-2)` with no daubs. The existing test's origin expectation failed against the source; it now checks the pinned offset. The focused test passes.

## 0.8.0 path-centering zero-area bounds union — 2026-12-08

`PathContour.CenterPath` now computes each input path's bounding box and folds those boxes with `UnionBounds`, matching Rust's path-level bounds reduction. A zero-area distant path bound is treated as empty when unioned with a nondegenerate rectangle and no longer inflates the centered contour to 100×100. A regression checks the resulting 12×12 contour, offset, and the delegated `PathDistanceField` result. Both focused regressions pass 2/2; full Windows and offline Linux .NET 8 suites both pass 1,448/1,448 with no skips. The rough parity estimate remains near 77%, with no new milestone crossed.

## 0.8.0 sampled-contour trait defaults — 2026-12-08

Restored the Rust `SampledContour` default methods for rounded row intercepts and edge-cell iteration, plus `ColumnSampledContour` rounded column intercepts. C# custom contour implementations can now provide only their dimensions and raw intercept functions; the defaults ceil range endpoints, discard empty spans, merge adjacent/overlapping spans, and scan edge cells. Custom-implementation regressions and the sampled-contour test class pass 10/10. The full Windows .NET 8 suite passes 1,451/1,451 with no skips.

## 0.8.0 zero-width contours with native-width heights — 2026-12-08

Removed constructor-time 32-bit dimension narrowing where the source stores native-width `usize` dimensions without validating storage length. Zero-width bitmap and distance-field row queries now return empty without narrowing or indexing an unused row, including heights and queried rows above `int.MaxValue`. The regression covers boolean, byte-mask, f32/f64 distance fields, and the byte distance adapter. Full Windows and offline Linux .NET 8 suites both pass 1,451/1,451 with no skips at `4b56ea4`.

## Required Bézier path segment iterator — 2026-12-08

Made `GetSegments()` the required streaming member on both baseline `IBezierPath` interfaces; the materialized `Segments` view derives from it. Previously, both members defaulted to calling each other, so a custom path could implement only `StartPoint`, compile, then recurse indefinitely. Updated built-in, tuple-backed, and custom test paths. Existing lazy-stream path regressions exercise both baseline versions, and the full Windows and offline Linux suites pass 1,452/1,452 with no skips at `2c9b7df`.

## 0.8.0 ray and curve-intersection NaN filtering — 2026-12-08

Changed GraphPath side classification and shared Bézier ray root filtering to positive inclusive-range predicates, matching Rust's `RangeInclusive::contains` behavior when values are NaN. A malformed cubic with a NaN control previously yielded three NaN ray hits plus the finite collision from its auto-generated closing edge; the regression now checks that the direct curve solver rejects NaN roots while GraphPath retains only that finite closing-edge hit. The regression failed before the fix. Full Windows and offline Linux suites pass 1,452/1,452 with no skips at `2c9b7df`.

## 0.3.1 uneven-walk native-size overloads — 2026-12-08

Added `nuint` overloads for built-in and generic uneven curve walking in the supplemental 0.3.1 surface, matching Rust's `usize` subdivision count while retaining checked signed convenience overloads. The regression covers zero, normal, negative signed, and counts beyond `Int32.MaxValue`. Full Windows .NET 8 tests pass 1,460/1,460 with no skips after this change.

## 0.8.0 rounded sampled spans retain native-width indices — 2026-12-08

Replaced rounded row/column intercept endpoints represented as `double` with `IndexRange1D(nuint Start, nuint End)`, matching the pinned Rust `Range<usize>` results and preserving values beyond 2^53 exactly. Continuous, unrounded intercepts remain `Interval1D(double, double)`. Updated raster/vector implementations, default rounding and edge scanning, version adapters, and test helpers. Added an exact endpoint regression for 9007199254740993..9007199254740995. Full Windows .NET 8 suite passes 1,461/1,461 with no skips.

## 0.8.0 connected-curve `AllPoints` dispatch — 2026-12-08

Updated connected-curve path factories to read controls and endpoints through each curve's `AllPoints()` override, matching Rust `Path::from_connected_curves`; the path start still comes from the first curve's `StartPoint`. Added a custom curve whose override differs from its properties and checked both built-in and custom path factories. Focused regression passes 1/1. Full Windows and offline Linux .NET 8 suites pass 1,462/1,462 with no skips.

## 0.8.0 generic `AllPoints` dispatch follow-up — 2026-12-08

Aligned generic flatness, tiny-curve detection, and subdivision-offset extremity search with Rust calls to `all_points()`. Added custom-curve regressions where the override intentionally differs from the ordinary properties, including a recorded sample at the override's interior extremity. Focused regressions pass 3/3. Full Windows and offline Linux .NET 8 suites pass 1,465/1,465 with no skips.

## 0.8.0 named tuple-path and dynamic ray-cast aliases — 2026-12-08

Added source-compatible `SimpleBezierPath` and `SimpleBezierPath3` types backed by the tuple-path implementation, and the `DynRayCastContour` name as a dynamically dispatched wrapper over the existing ray-cast contour. Added regressions for both path dimensions, fluent path operations, and ray-cast clone/scale behavior. Full Windows and offline Linux .NET 8 suites pass 1,467/1,467 with no skips at `b983f7f590053e91a1940a648892a84dc1ae2de2`. The rough overall parity estimate remains near 81%; no requested milestone threshold crossed.

## Known GraphPath high-valence behavior difference — 2026-12-08

The pinned 0.8.0 Rust `GraphPath::find_loop` uses fixed-width visited-edge bit masks and explicitly warns that exterior loop search malfunctions when a point has more than 32 edges. C# uses `HashSet<GraphEdgeRef>` and therefore avoids that source limitation. This is a deliberate robustness deviation in a narrow high-valence case; preserve it unless a concrete compatibility requirement justifies reproducing the Rust bug. A >32-edge Rust differential fixture has not been run.

## 0.8.0 line components and tuple bounds parity — 2026-12-08

Corrected concrete `Line<TPoint>.PosForPoint` to check every coordinate component, as the Rust `Line` default and existing tuple-line adapter do. Added the 0.8.0 `TupleBounds<TPoint>` wrapper so callers can select pair-backed bounds through generic curve/path bounds APIs despite .NET tuples being unable to implement the self-typed static interface; implicit tuple conversions retain pair ergonomics. Focused regressions pass. Full Windows and offline Linux .NET 8 suites both pass 1,469/1,469 with no skips at `5c352f5353e442e655b30174026e5688fe69a130`. The rough estimate remains near 81%; no quarter milestone crossed.

## 0.8.0 degenerate-chord overlap parity — 2026-12-08

Removed the zero-length chord special case in overlap collinearity normalization. A degenerate line now produces NaN coefficients through the same zero normalization as the pinned Rust line API, so the collinearity shortcut fails and section controls are compared. The new nontrivial-loop/unrelated-curve regression failed before the fix and passes afterward. Full Windows and offline Linux .NET 8 suites both pass 1,470/1,470 with no skips at `b4497f0fe44483856d544a4d56f59a286b58fa7f`. The rough estimate remains near 81%; no milestone threshold crossed.

## 0.8.0 near-endpoint root tolerance — 2026-12-08

Added a regression for a distinct root at `t = 5e-7` beside an exact root at `t = 0`. The checksum-pinned published 0.8.0 crate's `solve_basis_for_t` explicitly removes roots at or below `TINY_T = 1e-6` when it restores the exact endpoint; its release result is therefore `[0]`, matching C#. This differs from the behavior of querying the `roots` crate directly and should not be confused with the flo_curves Git tag source. No implementation change was needed. Full Windows and offline Linux .NET 8 suites pass 1,471/1,471 with no skips at `f21222ee8efc93856b78c85f7015842b2b09e586`; the rough estimate remains near 81% with no milestone threshold crossed.

## 0.8.0 degenerate finite-line intersection coverage — 2026-12-08

Translated the upstream `intersection.rs::dot_intersects_nothing` zero-length finite-line assertion in addition to the already-covered degenerate ray case. The focused finite-line/ray test passes 2/2 on Windows and offline Linux; no implementation change was needed. The full-suite total at that earlier checkpoint was 1,471; the newer total is recorded below.

## 0.8.0 three-path GraphPath insertion-order checkpoint — 2026-12-08

Added a six-permutation differential matrix for three closed triangle paths with a shared interior crossing cluster. Each pinned graph has 19 points and 32 edges; ordered point slots and edge endpoints, labels, and controls match the published 0.8.0 Rust archive. Windows/MSVC and offline Linux Rust oracle outputs are byte-identical. The complete C# suites pass 1,477/1,477 with no skips on Windows and offline Linux (.NET 8); the prior 1,471 count was the earlier checkpoint at code commit `f21222e`. The 0.8.0 fixture source is archive commit `59e235e20cf1d2de919d257a9eead53f49671128`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`.
## 0.8.0 reversed-winding diagonal-notch fill differential — 2026-12-08

Expanded the irregular concave-fill oracle to include the diagonal-notch polygon traversed in reverse while preserving its starting vertex. The pinned Rust output is one path with 23 curves; every ordered curve matches the C# result within the existing `1e-6` comparison tolerance. The original ten oracle cases remain unchanged, and the reversed case's Windows/MSVC and offline Linux Rust outputs are byte-identical. The focused C# differential passes on both hosts. The complete .NET 8 test suites pass 1,477/1,477 with no skips on Windows and offline Linux after this test-only expansion.
## flo_curves 0.3.1 GraphPath collision split-order parity — 2026-12-08

Integrated four complete pinned Rust graph oracles for cubic/line crossings in both operand orders, tangent circles, and coincident circles. The first two exposed different ordered edge labels/endpoints in the C# graph. The pinned Rust 0.3.1 implementation uses stable collision-parameter sorting and skips only nonpositive split parameters; C# used an unstable `List.Sort` and discarded nearby positive splits. Replaced that sequence with stable `OrderBy` and retained each positive split, matching the exact baseline behavior. All four focused cases pass, and the complete .NET 8 suites pass 1,481/1,481 with no skips on Windows and offline Linux. Fixture provenance and hashes are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; the oracle source is exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`.

## flo_curves 0.3.1 multiple accuracy-grid merge groups — 2026-12-08

Added a complete graph oracle for four interleaved one-segment paths whose starts collapse into two separate accuracy-grid roots during one `CombineOverlappingPoints(0.1)` call. The pinned Rust graph has eight point slots and eight edges; Windows/MSVC and offline Linux Rust 1.100.1 produce identical normalized rows. The C# test compares all ordered point coordinates and edges, then verifies that each merged loop keeps its own label and closes through the correct following edge. Focused tests pass on both hosts; complete .NET 8 suites pass 1,482/1,482 with no skips on Windows and offline Linux. The oracle comes from exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888`; source and fixture provenance are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

## 0.8.0 GraphPath equal-Max.X insertion order — 2026-12-09

Aligned 0.8.0 sweep active-edge insertion with the observed `slice::binary_search_by` match-index behavior in Rust 1.100.1: when maximum-X keys compare equal, insert at the last matching index, before that active entry. The earlier C# midpoint match changed emitted collision-pair order for four concurrent triangle paths and swapped graph point slots. A four-source/one-target sweep regression records the Rust order; the 24-permutation GraphPath oracle matrix now passes 24/24. Rust documents the duplicate match as unspecified when multiple values compare equal, so this parity detail is toolchain-specific and may change with the Rust standard library. The 0.3.1 sweep remains unchanged.

## 0.8.0 narrow-channel concave-fill GraphPath oracle — 2026-12-09

Added a distinct U-shaped polygon with a 10-unit re-entrant channel to the published 0.8.0 fill differential. The Rust oracle records one fill contour and a complete merged graph of 14 ordered points and 14 ordered edges, including endpoints, kinds, labels, and controls. The C# comparison passes with the existing 1e-6 geometry tolerance. Focused concave-fill tests pass 5/5; the complete Windows .NET 8 suite passes 1,508/1,508 with no skips. Rust source: published 0.8.0 archive commit `59e235e20cf1d2de919d257a9eead53f49671128`, archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Fixture SHA-256 `2953A75FDF81DEF3EAF4DE956BAAFC31CFA7CC51B575B61A53BBD92AF60E0CCA`. This Rust fixture is Windows/MSVC-only because WSL was unavailable; Linux Rust parity remains unverified for this case.

## flo_curves 0.8.0 irregular multi-hole classifier parity — 2026-12-09

Added a pinned Rust differential for a deeply notched outer contour with two irregular polygon holes. It exposed a mismatch after the outline hits, fitted cubics, graph topology, target rays, and grouped collision records matched: the Rust consumer build unconditionally sets eligible hits to `Interior` when the inside predicate remains unchanged. Its `test_assert!` guard is compiled out outside test/extra-check builds. C# had preserved already-exterior hits, which produced seven paths instead of the Rust oracle's four. Removing that guard aligned the ordered output; the first divergent group was point 2, target edge 0, collision group 1, edge 50:0, with ten overwrite events in the trace.

The focused oracle passes 1/1; all concave-fill regressions pass 7/7; the full Windows .NET 8 suite passes 1,542/1,542 with no skips. Changes are pushed to `flo-curves-dotnet` in commits `4030ed7` (oracle), `96b369a` (fix), and `f8c8f52` (source/audit note). The oracle uses the published 0.8.0 crate archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`. A six-path crossing-order case and the broader item-by-item API/behavior audit remain open. Overall rough progress is approximately 82%; the project remains in the final stretch, with no new quarter threshold crossed.

## flo_curves 0.8.0 six-path concurrent crossing matrix — 2026-12-09

Added three pinned Rust graph oracles for six closed triangle paths whose bases cross concurrently: forward (`012345`), reverse (`543210`), and mixed (`024531`) insertion orders. The C# theory compares complete ordered graph output, including points, edge endpoints, labels, control points, and edge kinds. Rust emits 36 points/78 edges for forward and reverse orders and 38 points/78 edges for the mixed order. Focused cases pass 3/3; the complete Windows .NET 8 suite passes 1,545/1,545 with no skips.

The generator uses the published 0.8.0 archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with Rust 1.100.1. Fixture checksums and generation details are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. Commit `b40e0be` is pushed. Overall rough progress is approximately 83%; remaining work includes more fill boundaries and the incomplete item-by-item API/behavior audit. This stays in the final stretch without crossing a new quarter threshold.

## Public floating-point equality and ordering inventory — 2026-12-09

Compared every public `PartialEq`/`PartialOrd` derive with floating-point fields in the exact 0.3.1 tag and published 0.8.0 archive. No additional public float-backed comparison types remain outside the C# equality and partial-order adapters and their focused regressions; the only other float-bearing equality derive found in 0.8.0 is private `RayCanIntersect`. The audit inventory and bounded result are recorded in `docs/API_DIFFERENCES.md`. The complete API and behavior review remains open; overall rough progress remains approximately 83%.

## Point-solver endpoint and plateau differential — 2026-12-09

Added 128 exact-release oracle queries per baseline across eight monotone-x control profiles and 16 parameters. The cases include exactly and nearly flat endpoint derivatives, narrow transitions, midpoint plateaus, and samples from both endpoints through `1e-9`. The 0.3.1 oracle uses tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6; the 0.8.0 oracle uses the published archive at commit `59e235e20cf1d2de919d257a9eead53f49671128` with roots 0.0.8. Windows/MSVC and offline Linux Rust 1.100.1 outputs agree on all returned parameters. Both focused tests pass on Windows and Linux; full .NET 8 suites pass 1,547/1,547 on each host with no skips. No C# production code changed. Broader randomized solver distributions and the complete API/behavior audit remain open; overall rough progress remains approximately 83%.

## 0.8.0 irregular three-hole C-shape fill differential — 2026-12-09

Added an exact-release fill oracle for a C-shaped outer contour with three irregular holes spanning its upper lobe, lower lobe, and narrow stem. The complete output contains five ordered paths (46, 10, 10, 3, and 10 curves), the full 79-point/79-edge merged GraphPath with directed edge data, and eleven contour point queries. No parity mismatch was found. Focused test passes 1/1; complete .NET 8 suites pass 1,548/1,548 on Windows and offline Linux with no skips. Rust output was generated on Windows from the published 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`) with roots 0.0.8. Windows/MSVC and offline Linux Rust 1.100.1 produce the same path/graph topology and eleven query results; seven coordinate records differ by at most `5.684341886080802e-14`, so tests select host-specific fixtures. No production code changed. Overall rough progress remains approximately 83%; the broader item-by-item API/behavior audit remains open.

## Point solver with a repeated self-intersection root — 2026-12-09

Added a deterministic oracle for a cubic constructed so `B(0.2) = B(0.8)`. Each baseline is checked for both query positions after four variants: original, translated by `(1e6,-2e6)`, rotated by 90 degrees, and reversed. Rust returns the lower root near `0.2` for both points in every profile, pinning the release's multiple-solution selection behavior. Windows/MSVC and offline Linux Rust 1.100.1 outputs match across all rows and both flo_curves baselines. Focused tests pass 2/2 on Windows and Linux; the full suites now pass 1,550/1,550 on each host with no skips. No C# production code changed. The broader API/behavior audit and wider randomized solver distributions remain open; estimated progress stays approximately 83%.

## 0.3.1 curved GraphPath collision matrix audit — 2026-12-09

Reviewed the fifteen-case C# curved-collision matrix against the exact 0.3.1 tag (`fccd933942532562557be2a61a706ebc0a1f1888`, roots 0.0.6) and its `tests/bezier/path/graph_path.rs` cases. The Rust tag tests rectangle/line and overlapping-circle graph collisions but no cubic/line or cubic/cubic pair. The C# matrix already covers cubic/line crossings and tangencies, one- and two-crossing cubic pairs, cubic tangency, tangent/coincident circles in both operand orders, and reversed overlap cases, comparing full ordered graph data. `GraphPath::collide` returns only the graph, not raw collision parameters; those are a separate `curve_intersects_curve_clip` result and are checked by the direct curve-clip Rust oracles. The focused GraphPath matrix passes 15/15 on the side branch and was rerun on current main at 15/15; no redundant fixture was added. The itemized map and parameter-scope note are in [API_AUDIT_V031_GRAPH_PATH.md](docs/API_AUDIT_V031_GRAPH_PATH.md). The complete API/behavior audit remains open and progress remains approximately 83%.

## 0.3.1 coordinate and Coord2 API inventory — 2026-12-09

Compared the exact tag's `Coordinate`, `Coordinate2D`, `Coordinate3D`, `Coord2`, and `f64` implementations with the shared C# geometry contracts and existing tests. No named coordinate operation was missing. The inventory records the language-level scalar mapping (`f64` to supplemental `Coord1` because C# `double` cannot implement the self-typed interface), and separates 0.8.0 `Coord2.FromCoordinate` convenience members from the 0.3.1 API. Existing coordinate tests cover the core formulas and generic scalar/3D adaptations; exhaustive non-finite and rounding-edge differential cases remain open. See `docs/API_AUDIT_V031_COORDINATES.md`. The broader API/behavior review remains incomplete; estimated progress stays approximately 83%.


## 0.3.1 coordinate edge behavior regressions — 2026-12-09

Added targeted tests for negative midpoint ties and negative round accuracy, a negative IsNearTo threshold (the source squares its threshold), NaN versus infinity detection, smoothing with endpoint extension, and empty smoothing weights. The focused test passes; full .NET 8 suites pass 1,551/1,551 on Windows and offline Linux with no skips. The targeted checks follow the pinned source formulas and are not a complete Rust-output differential. Broader non-finite, invalid-index, and smoothing-window coverage remains open. Overall rough progress stays approximately 83%.


## 0.8.0 irregular acute-notch Linux oracle — 2026-12-09

Regenerated cases 11 and 12 from the published 0.8.0 archive on Rust 1.100.1 in a network-disabled Linux container using the offline local Cargo cache. Their 88-row Linux oracle is byte-identical to the Windows fixture (same one-path topology, fitted curves, and four contour queries); both platforms now select host-specific fixture files. The Linux fixture SHA-256 is 3DCCDE194A8631FB79798BB1E02EE96C9BD5BCCDA3C377F0A6A57EA2B0356A87. The opposed-near-contact notch oracle remains Windows-only. Overall rough parity remains approximately 83%; no quarter milestone crossed.


## 0.8.0 opposing-notch Linux oracle — 2026-12-09

Regenerated the opposing near-contact notch case from the published archive on offline Linux Rust 1.100.1. Windows and Linux match on one-path topology and all six PathContour queries; three fitted coordinate values differ by at most 4.263256414560601e-14, so C# now selects host-specific fixtures. The Linux fixture SHA-256 is 257D6B438BEB369EA8C5F12A362FEADAE6B4CC698170EA8F3B6515B2283AAC73. The focused Windows and offline Linux C# tests each pass 1/1. Overall rough parity remains approximately 83%.


## 0.8.0 two-hole concave-fill regression recheck — 2026-12-09

Re-ran the pinned two-hole concave-fill differential on Windows and offline Linux after adding platform-specific fill fixtures. Both focused runs pass 1/1 and confirm the previously reported seven-path discrepancy remains fixed: C# matches the Rust four-path result and ordered curve geometry. No new implementation changes were needed. Overall rough progress remains approximately 83%.


## 0.8.0 two-hole classifier Linux oracle — 2026-12-09

Generated the two-hole classifier case from the published 0.8.0 archive on offline Linux Rust 1.100.1. Windows and Linux have identical four-path topology and all eight contour queries; 22 coordinate records differ by at most 2.842170943040401e-13, so the C# regression now selects host-specific fixtures. Linux fixture SHA-256: A32B8F60AF0B361B4BC425791AF55A4BDED1C7290F0D35265378807950F38D2E. The focused comparison passes 1/1 on Windows and offline Linux; complete Windows and offline Linux .NET 8 suites both pass 1,553/1,553 with no skips. Overall rough progress remains approximately 83%.


## Rust Display formatting for diagnostic floats — 2026-12-09

Closed the audited debug-format mismatch in both versioned APIs. The shared formatter expands shortest round-trip exponents to Rust Display decimal notation, preserves negative zero, and maps positive/negative infinity to inf/-inf while retaining NaN. Rust probe-derived regressions cover 1e-7, 1e20, negative zero, both infinities, and NaN through each public path formatter. The focused tests pass 2/2 on Windows and 2/2 on offline Linux; full suites pass 1,553/1,553 on Windows and offline Linux with no skips. Overall rough progress remains approximately 83%.

## Expanded randomized classifier corpus — 2026-12-09

Expanded the deterministic curve-characteristics oracle from 1,024 to 4,096 inputs per baseline, with Windows and Linux Rust outputs generated from the exact 0.3.1 tag and published 0.8.0 crate archive. All category and feature-kind outputs match C# exactly; non-loop feature parameters match within `1e-6`. Loop parameters expose endpoint and translation sensitivity, so the check compares unordered intersection point pairs within the API's `0.01` accuracy. Row 1867 records a source/port parameter difference even though the hit points are within that accuracy; row 2155 has equal loop parameters in the pinned Rust output. No production code changed. The focused classifier tests pass 2/2 on Windows and offline Linux, and full .NET 8 suites pass 1,553/1,553 on both hosts with no skips. The full API/behavior audit remains incomplete and rough parity remains approximately 83%; no quarter milestone crossed.

## 0.8.0 concave-fill `min_gap` boundary — 2026-12-09

Added a five-case Rust differential around the 5-unit `FillSettings::min_gap` boundary, comparing complete fitted curves and 15 interior/exterior topology samples. The opposing-notch bridge widths are 4.9, 5.0, and 5.1, with no-gap controls at 4.9 and 5.1; Rust path counts are 2, 1, 1, 1, and 2. Windows/MSVC and offline Linux Rust 1.100.1 match on case counts and topology, with fitted-coordinate differences no greater than `2.1316282072803e-13`. The complete .NET 8 suites pass 1,554/1,554 on Windows and offline Linux with no skips. No production code changed; overall rough parity remains approximately 83%.

## 0.3.1 coordinate edge oracle — 2026-12-09

Added a source-output differential for NaN/infinity classification, signed-zero and tie rounding with exceptional accuracies, near-distance boundary/non-finite cases, smoothing weight windows of lengths 0/1/2/4/7, and invalid component indexes. The exact 0.3.1 Rust output is byte-identical between Windows/MSVC and offline Linux Rust 1.100.1; C# maps invalid-index panics to `ArgumentOutOfRangeException`. The focused comparison passes on both hosts, and the complete .NET 8 suites pass 1,555/1,555 on Windows and offline Linux with no skips. No production code changed. Overall rough parity remains approximately 83%.

## 0.8.0 reversed-winding concave-fill topology — 2026-12-09

Extended existing diagonal-notch cases 2 and 10, which already test the same polygon under opposite winding and compare full fitted curves, with pinned `PathContour` queries for an interior and exterior point. Windows/MSVC and offline Linux Rust 1.100.1 agree on all four topology rows. The full .NET 8 suites pass 1,555/1,555 on Windows and offline Linux with no skips. No production code changed; overall rough parity remains approximately 83%.

## 0.3.1 generic coordinate defaults — 2026-12-09

Added a second exact-source oracle using a custom three-component coordinate that leaves Rust's default dot, magnitude, distance, normalization, NaN classification, rounding, proximity, and smoothing methods in control. The C# test uses a corresponding custom `ICoordinate<T>` without `Dot`/`DistanceTo` overrides, protecting the generic interface path separately from optimized `Coord2`. Windows/MSVC and offline Linux Rust 1.100.1 fixtures are byte-identical; the focused Windows differential passes. Full-suite verification is in progress. No production code changed; rough parity remains approximately 83%.

## 0.8.0 `FillSettings` edge oracle — 2026-12-09

Added pinned Rust cases for negative, adjacent-boundary, and infinite `Step` values, plus `FitError` zero, negative, adjacent values around the default, NaN, and infinities. Zero/NaN `Step` are only exercised with a no-hit ray caster because source subdivision with hits may not terminate. The fixture was generated from published `flo_curves` 0.8.0 (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8); fixture SHA-256 `50860BEE12D323A7A4D2F1383217C79ED23C060D36F1DB9971627E5AE588E9C8`. Rust and C# outputs match on Windows/MSVC, and network-disabled Linux Rust 1.100.1 reproduces all 16 fixture rows exactly after line-ending normalization (raw Linux SHA-256 `15310862E6F568459809C1EB2BEB6A2CCADA00E6D801E9DD7A4EBAECA650606D`). The focused test passes 1/1; full .NET 8 Release suites pass 1,560/1,560 on Windows and offline Linux with no skips. No production code changed; rough parity remains approximately 83%, with the full API/behavior audit still open.

## 0.8.0 concave-fill `min_gap` exceptional values — 2026-12-09

Added a Rust-oracle matrix for a 4.9-unit bridge with `min_gap` values `-5`, `0`, NaN, positive/negative infinity, and `None`. Each case compares path count and 15 `PathContour` topology queries; Rust returns path counts 2, 1, 1, 1, 1, and 1. Windows/MSVC and network-disabled Linux Rust 1.100.1 outputs are identical; fixture SHA-256 `2FE0F87F2354223C24BA11357C5974EBA468E897AD5C8481E30ECE053A46A118`. The generator uses the published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, `roots` 0.0.8). Focused C# tests pass 1/1 on Windows, and full .NET 8 Release suites pass 1,561/1,561 on Windows and offline Linux with no skips. No production code changed; estimated parity remains about 83%, and no 25/50/75/final-stretch milestone was crossed.

## 0.8.0 `Space1D<TData>` clone parity — 2026-12-09

The symbol-by-symbol 0.8.0 core export audit found that Rust `Space1D<TData>` derives `Clone` when `TData: Clone`, while the C# class had no clone operation. Added `Space1D<TData>.Clone(Func<TData,TData>)`, which clones each stored datum once and copies the region/handle structure, following existing generic clone-delegate patterns without constraining the type to `ICloneable`. Regression coverage verifies mutable payload independence, query/region preservation, value-type cloning, empty spaces, one callback per datum, and null-delegate rejection. Corrected the API documentation: `Coord1` is a supplemental C# adapter for Rust's primitive `f64`, not a named type exported by either upstream baseline. The focused clone test passes 1/1; full .NET 8 Release suites pass 1,562/1,562 on Windows and offline Linux with no skips. A confirmed public API omission is closed; the complete two-baseline audit remains open, and rough parity stays near 83% with no requested quarter milestone crossed.

## 0.8.0 curved figure-eight stroke cleanup — 2026-12-09

Added a distinct curved cleanup differential beside the existing line bow-tie and three-cubic hairpin cases. The closed four-cubic figure-eight has two lobes meeting at the origin; at width 2 with interior cleanup enabled, pinned Rust produces three closed output paths for each bevel/round/miter join. The complete ordered path and cubic geometry is compared, including closure. The focused Release differential passes 3/3. Its fixture is generated from the published 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8); fixture SHA-256 is `A15D957A64603B2C3DB80E4FDD1DEBB56E19B691EBB58387BE30FB0BCCE36B12`. No production code changed.

## 0.8.0 curved-path stroking coverage review — 2026-12-09

Reviewed the pinned archive's `src/bezier/path/stroke.rs`, its embedded join assertions, and the active source test `tests/bezier/path/stroke_tests.rs::stroke_closes_path_1` (the requested `path_stroke.rs` path is not present in the pinned tree). No additional fixture was warranted: existing archive-backed C# tests already compare complete ordered path/segment geometry for a line-to-cubic join across all join styles (fixture SHA-256 `FE7365CD8C9AF625C1ABF2C36B9856C089A2ED39008E9335759BD37FFC8E1D34`), a three-cubic S path at two widths and three joins (`3C8B4FF93B783F8C44356A0A466AF09050D28A5DA34FF4640843320368D8A548`), a three-cubic curved hairpin with cleanup on/off across three joins and four widths (`4B425D89E1364F38F810558BE983D5E033DBA09827F19D0AF6025101E587F94E`), and a closed curved figure-eight cleanup matrix (`A15D957A64603B2C3DB80E4FDD1DEBB56E19B691EBB58387BE30FB0BCCE36B12`). The cases use the published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, and roots 0.0.8. The focused stroke slice passes 36/36; this review found no remaining distinct curved-join or curved-overlap-cleanup case in the requested scope.

## 0.3.1 finite line near-parallel boundary — 2026-12-09

Added a four-row exact-tag differential for a parallel disjoint pair and finite segment crossings with determinant immediately below, equal to, and immediately above `2e-12`. All three shallow crossings return `(0.5,0)`, confirming the pinned 0.3.1 `line_intersects_line` has no ray-style near-parallel cutoff. The source exposes no ray intersection API in this version. Generated from tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6 using Rust 1.100.1; fixture SHA-256 `168593D6BF6878A75E8571459BCCA3F1F48C1CC6566F984CA35791DFCB28E97F`. No production code changed.

## 0.8.0 line intersection divisor boundary — 2026-12-09

Added nine Rust-oracle rows for line-line, line-ray, and ray-ray intersections with determinant values immediately below, exactly at, and immediately above `2e-12`. The published archive's strict cutoff applies to ray-ray only: at/below the boundary it returns no hit, and above it returns the crossing; line-line and line-ray return the crossing for all three values. The fixture is generated from flo_curves 0.8.0 archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8) using exact adjacent `f64` values. Fixture SHA-256: `6DA1F5C6338D41403CBAC0F1B191F513FAA81E9DA317D28179CDB86A7CE1A107`. Production code is unchanged.

## 0.8.0 inflection-tangent curve clipping — 2026-12-09

Added one exact cubic/line-like-cubic third-order contact at the interior inflection of `y=(2t-1)^3`, checked in both operand orders against the published archive. Rust returns one ordered parameter pair per direction; forward reports `t=0.501006882061596936` while reverse returns `t=0.5`. C# matches both pinned lists within `1e-6`, and evaluated points remain within the source `0.01` accuracy. The focused Release test passes 1/1. Oracle provenance is the 0.8.0 archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8); fixture SHA-256 `3E54F55860ABBA48E6D69609A5D8F94FA016719B12B1417C043FB24E40702EB7`. No production code changed.

## 0.3.1 endpoint-tangent curve clipping — 2026-12-09

Added a two-direction exact-tag oracle for a shared endpoint where a linear cubic and a cubic parabola have the same horizontal tangent. Rust returns `(1,0)` for first-end/second-start and `(0,1)` reversed. This is distinct from the existing endpoint crossings, which use non-tangent lines. The focused Release differential passes 1/1 and compares ordered parameters plus evaluated-point accuracy. Generated from tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6 and Rust 1.100.1; fixture SHA-256 `C6190758093605CD4AA5669802E8CD6CA8EBC505AF3A98FC940EF86020DA3044`. No production code changed.

## 0.3.1 path containment on repeated-y ledges — 2026-12-09

Added an exact-tag `path_contains_point` differential for six points on repeated-y ledges of an irregular C-shaped polygon. The generator encodes straight cubic segments with exact one-third/two-thirds controls to avoid builder approximation. Rust 0.3.1 returns `true,true,true,true,true,false`. The separate 0.8.0 `PathContour` query at the same coordinates returns `true,false,false,true,true,false`; it queries a fitted contour rather than the source polygon, so this records distinct version/API semantics rather than a parity failure. Oracle source is tag `0.3.1` at `fccd933942532562557be2a61a706ebc0a1f1888`, with roots 0.0.6; fixture SHA-256 `FC1FAC3B03B49CF801DEE4920FC244FA492B103749EAB1C0A23BDBB6EC8609B0`. Full .NET 8 Release suites pass 1,577/1,577 on Windows and network-disabled Linux with no skips. No production code changed; rough parity remains about 83% and the full API/behavior audit is incomplete.
## 0.8.0 path closest-point tie ordering — 2026-12-09

Added a pinned oracle for two exact-distance ties in `path_closest_point`: adjacent straight sections at a shared vertex and two coincident reversed sections. The Rust scan uses strict `<` and returns section 0 for both; the C# regression compares selected section, parameter, distance, and point. Generated from the published 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, roots 0.0.8); generator output reproduces the fixture byte-for-byte, fixture SHA-256 `700ECBBDD28B63062E1EA1788ADD3A9448F811D80842CFA0C30CF89D859FC686`. The focused Release test passes 1/1; full .NET 8 Release suites pass 1,578/1,578 on Windows and network-disabled Linux with no skips. Linux restore emitted the expected NU1900 warning because NuGet vulnerability metadata is unavailable offline. No production code changed; rough parity remains approximately 83%, and the complete API/behavior audit remains open.
## 0.3.1 square-edge endpoint intersection refinement — 2026-12-09

Resolved the exact-tag square containment mismatch at `(5,8)`. Rust 0.3.1 returns the top-edge hit with `curve_t=0.4549040912235224`, `line_t=0.9999999999999978`, point `(5.000000000000009,8)`, and classifies the point inside. The C# cubic root previously put the line parameter at `1.0000000000000007`, causing the finite-ray wrapper and containment scan to stop before the endpoint. The 0.3.1 `roots 0.0.6` depressed-cubic path now applies one Newton correction after its trigonometric estimate; the 0.8.0 root path is unchanged. Regression coverage asserts the 14-row square-boundary matrix and the direct path-ray hit. Focused differential passes 1/1, and full .NET 8 Release suites pass 1,579/1,579 on Windows and network-disabled Linux with no skips. Linux restore emitted the expected offline NU1900 vulnerability-feed warning. The behavior mismatch is resolved; rough parity remains approximately 83%, and the complete API/behavior audit remains open.
## 0.8.0 PathContour square boundary inclusion — 2026-12-09

Added an exact-source 42-point matrix for a square spanning `(2,2)` through `(8,8)` in a 12×12 `PathContour`. The pinned `contour_point_is_inside` uses half-open row spans: the left x edge is included, the right x edge excluded, and points on the top/bottom rows follow the same scanline spans. The C# contour query matches every outside, boundary, and adjacent sample. Generator output reproduces the fixture byte-for-byte from the published 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, roots 0.0.8); fixture SHA-256 `CF9483832A3EF2EEC051785CEBDD91308E9E92E9B9D6DB570F742D5E7D58DBA2`. Focused Release test passes 1/1; full .NET 8 Release suites pass 1,580/1,580 on Windows and network-disabled Linux with no skips. Linux restore emitted the expected offline NU1900 warning for unavailable NuGet vulnerability metadata. No production code changed; rough parity remains approximately 83%, and the full API/behavior audit remains open.


## 0.3.1 cubic-circle boundary and full-suite checkpoint — 2026-12-09

Added a 24-sample exact-tag `path_contains_point` differential for the cubic circle approximation: four cardinal endpoints, four curve midpoints, and `1e-9` inward/outward normal offsets. C# matches the Rust 0.3.1 oracle on all 24 samples. The earlier square-boundary matrix also matches all 14 samples after the one-step Newton refinement in the roots 0.0.6 endpoint calculation, including the formerly missed top-edge ray hit. The complete .NET 8 Release suite passes 1,581/1,581 on Windows and offline Linux with no skips; Linux restore reports only the expected NU1900 warning because the vulnerability feed is unavailable offline. The cubic-circle work changes tests and provenance documentation only. Overall parity remains approximately 83%; the full API/behavior audit is incomplete.

## 0.8.0 quadratic-valued cubic overlap matrix — 2026-12-09

Expanded GraphPath collision behavior coverage with eight exact-source overlaps for A(t) = (t, t^2), including forward and reversed parameter ranges. The fixture compares complete ordered graph structure and edge geometry against the published 0.8.0 archive (SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128, roots 0.0.8). The focused Windows Release differential passes 1/1. The full .NET 8 Release suites pass 1,583/1,583 on Windows and offline Linux with no skips. Linux restore emitted only the expected NU1900 warning because the vulnerability feed is unavailable offline. Fixture SHA-256: EAF310329FDE4A53F48E4EC2E06F95114AC62D96E776866658B4B5009562E030. No production code changed; the broad API/behavior audit remains incomplete and estimated parity remains approximately 83%.

## 0.3.1 line/ray endpoint matrix — 2026-12-09

Added exact-tag tests for path_intersects_line and path_intersects_ray at query parameters 0 and 1, reversed query directions, and adjacent miss segments. The Rust 0.3.1 oracle (tag commit fccd933942532562557be2a61a706ebc0a1f1888, roots 0.0.6) and C# agree across all 12 case/API combinations; the focused main-branch intersection class passes 4/4. The full .NET 8 Release suites pass 1,583/1,583 on Windows and offline Linux with no skips. Fixture SHA-256: C12972F59FCAA9A618D4256B8307A7C53911AA2220CAD30F332725ACE957CF7B. No production code changed; the API audit remains open, including the documented ray versus finite-segment behavior.
## 0.8.0 exact and fast path-bounds edge matrix — 2026-12-09

Added seven exact-source cases for cubic exact bounds and control-hull fast bounds: a large-control cubic, a horizontal degenerate curve, an empty path with a non-origin start, two connected curves, a translated/scaled cubic near coordinates (1,000,000, -2,000,000), its reversal, and a zero-length cubic. The empty path returns origin bounds, while the zero-length curve retains its point bounds. The C# outputs match the published flo_curves 0.8.0 archive (SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; source commit 59e235e20cf1d2de919d257a9eead53f49671128, roots 0.0.8) within 1e-7. The focused differential passes 1/1; full .NET 8 Release suites pass 1,584/1,584 on Windows and offline Linux with no skips. Fixture SHA-256: 3A8D8BCAD7329C04EFF5E52A85A055E46E7F0DC449FE57CE56077090EB6CD764. No production code changed; the full API/behavior audit remains open and estimated parity remains approximately 83%.
## 0.3.1 and 0.8.0 path-bounds matrices — 2026-12-09

The 0.3.1 baseline now has a four-case exact/fast bounds differential for a translated/scaled open path, its reverse, a closed rectangle, and a non-empty degenerate curve; the exact-tag output preserves the degenerate point bounds. Its fixture uses tag commit fccd933942532562557be2a61a706ebc0a1f1888 and roots 0.0.6 (SHA-256 748A56D67CBE751AB74047A6B3813981C0AA851E17E64C365E89EB9DCF2A09B9). The 0.8.0 baseline has a separate seven-case matrix including an empty path whose bounds are origin, a zero-length cubic whose bounds remain at its point, multiple curves, reversal, and a translated/scaled cubic; it follows archive source commit 59e235e20cf1d2de919d257a9eead53f49671128 and roots 0.0.8. The C# outputs match each version's own Rust oracle. Both focused tests pass 2/2 combined. The full .NET 8 Release suites pass 1,585/1,585 on Windows and offline Linux with no skips. Linux restore emitted only NU1900 for unreachable vulnerability metadata. Fixture provenance is in tests/FloCurves.Tests/Fixtures/Generators/README.md. No production changes were needed; version-specific bound results remain separate.
## 0.8.0 adversarial curve-offset matrix — 2026-12-09

Added five exact-source curve-offset cases for tiny geometry (1e-8 coordinates), large geometry (1e8 coordinates), a large translation near (1e9, -2e9), near-cusp controls, and repeated start controls with a signed offset crossing through zero. The fixture records every ordered cubic output from the published 0.8.0 archive (SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; source commit 59e235e20cf1d2de919d257a9eead53f49671128, roots 0.0.8). The Rust segment counts are 1, 124, 36, 3, and 1; C# matches every output control/end coordinate using scale-specific tolerances. The focused differential passes 1/1. Full .NET 8 Release suites pass 1,586/1,586 on Windows and offline Linux with no skips. Fixture SHA-256: 2809B5D19368FBBFCF3027E9988C1E346D7EB60B69D3242120322D20FA73C456. Linux restore emits only the offline NU1900 vulnerability-feed warning. No production change was needed; broader pathological-offset and macOS audits remain open.
## 0.3.1 offset stress and full-suite checkpoint — 2026-12-09

The 0.3.1 baseline adds four repeated-cusp offset cases at scale 1e-6, scale 1e6, and translations near 1e9 and 1e12. Rust returns 1, 2, 1, and 2 ordered segments; C# matches every coordinate within 1e-6. The oracle uses tag commit fccd933942532562557be2a61a706ebc0a1f1888 with roots 0.0.6; fixture SHA-256 09A50231B366C87697B1B50F0D3B70CADBC959B71A2E3509765E3FAFBA6F221A. The separate 0.8.0 matrix covers tiny/large scales, large translation, near-cusp and repeated-control curves, with all five Rust segment counts and complete outputs matching C#. The complete .NET 8 Release suites pass 1,587/1,587 on Windows and offline Linux with no skips. Linux restore emits only NU1900 because the vulnerability feed is unavailable offline. No production code changed; no quarter milestone crossed.

## 0.8.0 adaptive curve-length error matrix — 2026-12-09

Added ten exact-source cases for `curve_length(max_error)`: five thresholds on a standard S curve, its reversal, a point curve, a tiny curve under two tolerances, and a large translated/scaled curve. The published 0.8.0 archive is checksum-pinned (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8). The fixture SHA-256 is `BE2D700E3550A671D0FFF218859AC74146497F8BDDDE988E6275A3472828D9F8`. The focused 0.8.0 differential passes 10/10, and the integrated 0.3.1 fixed-sampling test passes 1/1. Full .NET 8 Release suites pass 1,598/1,598 on Windows and offline Linux with no skips; offline restore emits only NU1900 for unavailable vulnerability-feed metadata. No production code changed. 0.3.1 `estimate_length(max_t)` remains a separate fixed-sample behavior and is covered independently; the full API/behavior audit remains incomplete at approximately 83% estimated parity, with no quarter milestone crossed. See `docs/API_AUDIT_V080_CURVE_LENGTH.md` and the generator provenance in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

## 0.3.1 fixed-sampling curve-length matrix — 2026-12-09

Integrated side-chat commit `b3347d8` adds an exact-tag differential for `estimate_length(max_t)` at `max_t` 0, 0.5, 1, 1.5, and -0.5, plus a degenerate point curve. It confirms the 0.3.1 implementation samples a fixed 16-subdivision interval and omits the final chord to `max_t`; negative parameters trace backward and values above one extrapolate. All six fixture rows match C# within `1e-12`. The source is tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6; fixture SHA-256 `C89F61321751F64F5492419925D4706F092268213C100F0ECAB3A01924F22119`. This remains distinct from 0.8.0 adaptive whole-curve length. The complete Windows and offline Linux .NET 8 Release suites pass 1,598/1,598 with no skips; Linux restore emits only the offline NU1900 vulnerability metadata warning. No production changes were made; estimated parity remains about 83%, with no quarter milestone crossed.
## 0.8.0 concave-fill seed-position boundary — 2026-12-09

Added six exact-source seed positions for the same L-shaped concave polygon: the standard interior seed, two points 0.001 units to either side of the reflex corner, two points close to exterior boundaries, and a seed near the upper arm’s far end. The published 0.8.0 archive (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, roots 0.0.8) returns one path for every seed with 18, 10, 17, 18, 19, and 18 fitted curves. C# matches every ordered cubic coordinate within `1e-6` and seven contour topology queries per seed. Focused differential passes 1/1; complete Windows and offline Linux .NET 8 Release suites pass 1,599/1,599 with no skips. Linux restore emitted only the expected NU1900 warning for unavailable vulnerability metadata. Fixture SHA-256: `7AA81B09A27D332BD883D2C06CAAC14F059EBEEC4C09913737842BBCC3E10B94`. No production code changed; arbitrary seed positions and broader fill geometries remain open, and estimated parity stays near 83% with no quarter milestone crossed.
## 0.8.0 curve-length minimum-error boundary — 2026-12-09

Added seven exact-source cases for `curve_length(max_error)` around `MIN_ERROR = 1e-12`: one ULP below, exactly at, one ULP above, zero, a negative finite tolerance, and positive/negative infinity. At or below the guard (including negative and negative infinity), Rust accepts the whole section and returns `26.18033988749894903`; positive infinity also accepts it through the `error < max_error` comparison. One ULP above triggers a split whose child tolerances fall below the guard, returning `17.07106781186547551`. NaN is excluded from execution because both exit comparisons remain false as subdivision continues. The focused differential passes 7/7; complete Windows and offline Linux .NET 8 Release suites pass 1,606/1,606 with no skips. Linux restore emitted only NU1900 for unavailable vulnerability metadata. Fixture SHA-256: `1D15E7EE01AE24A48DBD6A785B3CADAB3033D9063A6085A16430649B9E42CF0E`. No production code changed; estimated parity remains about 83%, with no quarter milestone crossed.
## 0.3.1 remaining characteristics source cases — 2026-12-09

Translated the exact-tag `not_loop_1`, `not_loop_3`, and `arch_1` inline assertions into a direct C# regression. The `not_loop_1` and `not_loop_3` inputs both assert Arch, matching the Rust source exactly; `arch_1` also asserts Arch. Source is flo_curves 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888`. The focused test passes 1/1; complete Windows and offline Linux .NET 8 Release suites pass 1,620/1,620 with no skips. No production code changed. Estimated parity remains approximately 83%; the item-by-item API/behavior audit is still incomplete.
## 0.8.0 curve-characteristics source-test map — 2026-12-09

Mapped all 26 active characteristics.rs assertions from the checksum-pinned published 0.8.0 archive to the C# classifier/feature tests and 4,096-row-per-baseline differential corpus. The bounded review found no uncovered active public assertion; private canonical-transform coordinates remain indirectly covered through public results, without a direct intermediate-coordinate assertion. No implementation or test changes were needed, so the full-suite count remains 1,620/1,620 on Windows and offline Linux. Overall parity remains approximately 83%, with the item-by-item API/behavior audit incomplete.
## 0.8.0 diagonal concave-fill Step differential — 2026-12-09

Applied the exact integer transform (x,y) -> (3x-4y, 4x+3y) to the existing L-shaped polygon; its 40-unit edge becomes a diagonal 200-unit edge at the Step-times-four threshold. Adjacent binary64 Step values below, at, and above 50 each produce one path with 16 ordered curves. C# matches every pinned curve and four contour topology queries against the published 0.8.0 archive (SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; source commit 59e235e20cf1d2de919d257a9eead53f49671128, roots 0.0.8). The focused Windows differential passes 1/1; complete Windows and offline Linux suites pass 1,621/1,621 without skips. Fixture SHA-256: 6A3B0C3D463C23954A79075CFB5C08D8AF567EE2432477B900C029ECEB84F042. No production code changed; estimated parity remains approximately 83% and the complete API/behavior audit remains open.

## 0.8.0 curve-fitting source-to-test audit — 2026-12-09

Mapped five active fitting-related assertions from the archive's embedded release source revision to existing C# direct-fit and circle/chisel tracing tests. The published archive omits its `tests/` tree; the reviewed tests come from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with `roots` 0.0.8, and there is no separate 0.8.0 Git tag. No missing assertion or behavior gap was found. Focused fitting tests passed 16/16; the full Windows and offline Linux suites remain 1,621/1,621 without skips. Documentation-only; estimated parity remains approximately 83% and the complete API/behavior audit remains incomplete.
## 0.8.0 nearest-point active-test map — 2026-12-09

Completed the source-to-C# mapping for all 19 active functions in the pinned 0.8.0 `nearest_point_tests.rs` from embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128` (published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, roots 0.0.8). Added direct walked-reference checks for the end-endpoint Newton query and the second far-endpoint curve through both root-finder and Newton APIs, closing three previously unmapped active source cases. The other source tests map to existing line, interior/endpoint, point-grid, far-away-sweep, and pinned fixture tests; the known-failing Newton test 7 is commented out upstream and excluded. Focused tests pass 2/2, and the full .NET 8 Release suites pass 1,623/1,623 on Windows and offline Linux with no skips. No production code changed. Estimated parity remains approximately 83%; the crate-wide API and behavior audit remains incomplete.

## 0.3.1 curved GraphPath collision source map — 2026-12-09

Integrated side-chat commit `e3719e74df4a7217cddd07ac00b401d72644f4c0`, mapping 15 existing fixture-backed cases to the exact 0.3.1 curved-collision behavior. The cases cover cubic/line and cubic/cubic crossings and tangencies, tangent/coincident circles, and reversed operand order; graph point order and coordinates, edge metadata, and graph links are compared. The focused matrix passes 15/15. No additional case or behavior mismatch was found, so this checkpoint changes documentation only. The bounded audit still notes that Linux-native Rust outputs for this matrix have not been generated; overall parity remains approximately 83% and the full audit is open.

## 0.3.1 GraphPath ray tuples — 2026-12-09

Expanded the source-pinned ray tuple fixture from five to six cases, adding the exact `ray.rs::interior_point_produces_four_collisions` geometry, `self_collide(0.01)`, and ray. C# now compares all four ordered hit types, edge ordinals, curve/line parameters, and positions against Rust. The disposable exact-tag export uses commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6; Rust 1.100.1 generated byte-identical Windows and Linux fixtures with SHA-256 `C850200599EB31DD2D684C6880CB4FD9F230B1141A56E8C3A7CD8AFFEA015404`. Focused tuple test passes 1/1; full Windows and offline Linux suites pass 1,623/1,623 without skips. No production code changed; estimated parity remains about 83%, with the complete crate audit still open.

## 0.3.1 curved-collision Linux fixture parity — 2026-12-09

Integrated side-chat commit `cc820090e540987c86c87ec83c0d951d86a260d9`: Rust 1.100.1, offline in the cached Linux container, regenerated all 15 exact-tag curved GraphPath cases. Seven cases require Linux-specific coordinate fixtures; their graph point/edge structure and ordering match Windows, with maximum coordinate delta `2.04281036531029e-14`. The focused C# differential passes 15/15 on Windows and Linux after integration. A side-worktree Windows test-host timeout did not reproduce on main. No production code changed. The full-suite checkpoint remains 1,623/1,623 on both platforms; estimated parity remains approximately 83% and the broader audit is still incomplete.
## 0.3.1 GraphPath ray collinear source cases — 2026-12-09

Expanded the exact-tag `GraphPath::ray_collisions` tuple fixture from six to eight cases using flo_curves tag `0.3.1` commit `fccd933942532562557be2a61a706ebc0a1f1888` and roots 0.0.6. The added source geometries are the convex collinear boundary (zero public hits) and concave collinear run (two ordered hits); both compare classifications, edge ordinals, curve and line parameters, and coordinates. Offline Rust 1.100.1 outputs are byte-identical on Windows/MSVC and Linux (fixture SHA-256 `4914D6D687699315919FE946E993873E7E4434808EEED2B23948E2CA8CE66269`). The focused .NET 8 Release differential passes 1/1. No production code changed. Estimated parity remains about 83%, and the full API/behavior audit remains incomplete.
## 0.8.0 exact triple-crossing root termination safeguard — 2026-12-09

The `find_bezier_roots` source audit identified a non-returning exact cubic profile with control y values `[1,-1,1,-1]`, representing `(1-2t)^3`. Rust 0.8.0 repeatedly subdivides a section starting at the triple root until midpoint arithmetic stops changing it. C# now recognizes either resulting exact-zero endpoint when all remaining controls are nonpositive and returns that endpoint as the root. The guard is shared by the public arbitrary-degree and internal nearest-point root loops. Focused regressions verify both triple-crossing orientations and an interior triple stationary point at `t=0.5`. The published Rust implementation does not return for this input, so this is explicitly a finite-progress safety improvement rather than a claimed Rust differential. Other root outputs remain covered by the existing fixed and 512-case exact-archive corpus. The complete API/behavior audit remains open.
## 0.8.0 zero and signed offset variant boundaries — 2026-12-09

Added four exact-source input cases across `offset_scaling`, `offset_lms_sampling`, and `offset_lms_subdivisions`: zero offsets, constant negative offsets, an offset sign crossing on a straight cubic, and a point cubic with a sign crossing. The fixtures preserve the published point-case outputs, including 32 scaling curves and NaN sampling controls; Rust 1.100.1 Windows/Linux outputs match across all 58 rows. The focused C# differential passes 1/1 on offline Linux and 1/1 on Windows after integration. Fixture and archive hashes are in the generator README. No production code changed and no mismatch was found; the full behavior audit remains open.

## 0.8.0 path-ray tuple boundary matrix — 2026-12-09

Integrated the side-chat oracle as local commit `a82a87c`. It records ordered `(section_index, curve_t, line_t)` hits for a multi-section path with both query directions, exact query-endpoint hits, and a zero-length query. The published crate archive is SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with roots 0.0.8. Rust 1.100.1 Windows/MSVC and network-disabled Linux output are byte-identical; fixture SHA-256 `7353302B01F583387AE418BD924C0F0BC2B5D78AB17B413232ACABC4A1315E24`. The focused .NET differential passes 1/1 and the full offline Linux .NET 8 Release suite passes 1,629/1,629 with no skips. The side-worktree Windows test build succeeded, but VSTest aborted after its 90-second testhost connection timeout; the new C# test has not been confirmed on Windows. No production code changed. Estimated parity remains about 83%, no quarter milestone was crossed, and the full two-baseline audit remains open.

## Versioned curve-length contracts and 0.8.0 boundaries — 2026-12-09

Integrated the version-specific API audit and boundary test as local commit d8b7059. The 0.3.1 estimate_length(max_t) contract remains fixed 16-subdivision sampling over a parameter interval; 0.8.0 curve_length(max_error) is an adaptive whole-curve estimate. The new 0.8.0 fixture tests negative and zero tolerances, the representable values immediately below, at, and above 1e-12, and positive infinity. Rust 1.100.1 generated the fixture on Windows/MSVC and ran the same cases on network-disabled Linux. Archive SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841; embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128; roots 0.0.8; fixture SHA-256 BD9C9ADCB820DE29619A8096FB03192A37F7065601DDCEDBC7B1BDDADA3E6326. Focused Windows tests pass 1/1 for each baseline; combined offline Linux tests pass 2/2. Full .NET 8 Release suites pass 1,630/1,630 on Windows and offline Linux, with no skips. No production code changed. The overall API and behavior audit remains open and estimated parity is about 83%, with no quarter milestone crossed. See docs/API_AUDIT_CURVE_LENGTH_VERSIONED.md.

## roots dependency-version parity checkpoint — 2026-12-09

The audit of the pinned roots 0.0.6 and 0.0.8 dependencies is recorded in docs/API_AUDIT_ROOT_DEPENDENCY_VERSIONS.md. Both releases agree on the ordered quadratic and cubic root results in 2,048 deterministic random, scale, and near-degenerate rows, and the flo_curves wrapper tests cover repeated, endpoint, and near-repeated cases. One bounded wrapper mismatch was found and fixed: flo_curves 0.8.0 must discard a NaN root produced by SolveBasisForT(NaN, 0, 0, 0, 1), matching the published source's strict interior filter. The versioned regression oracle is tests/FloCurves.Tests/Fixtures/root-filter-exception-0.8.0.csv (SHA-256 4423BDAB6B1549DE9CB60DDC79283E755682847194095D7377EB84FB930094D6). Full .NET 8 Release suites pass 1,631/1,631 on Windows and offline Linux with no skips. This is a bounded dependency-wrapper result; it does not establish parity for arbitrary nonfinite polynomial coefficients or unsafe root-finder inputs. The broader API and behavior audit remains incomplete, with estimated parity about 83%.

## 0.8.0 direct subdivision API coverage — 2026-12-09

Integrated the source-test map and direct API tests as local commit 63f3d5b. The two active assertions in tests/bezier/subdivide.rs at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 now have direct scalar Subdivide4 coverage for both original parameter intervals; a generic Coord2 call also checks both returned control polygons against the scalar overload. The published flo_curves 0.8.0 archive SHA-256 is 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841. Focused .NET 8 Release tests pass 2/2 after integration, with no production discrepancy. The broad API/behavior audit remains incomplete and estimated parity is about 83%.

## 0.8.0 basis and scalar De Casteljau overload coverage — 2026-12-09

Integrated the pinned basis source-test map as local commit 987ec54. The three active assertions in tests/bezier/basis.rs at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 are mapped to existing generic coverage plus direct scalar endpoint and sampled basis tests. The audit found the public scalar DeCasteljau2 and DeCasteljau3 overloads were not directly exercised; focused tests now compare them with the generic coordinate forms. The focused .NET 8 Release slice passes 2/2 after integration, with no production mismatch. The flo_curves 0.8.0 crate archive SHA-256 is 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841. Broader API and behavior audit remains incomplete; estimated parity remains about 83%.

## 0.8.0 curve-search defaults and source-test map — 2026-12-09

Integrated the pinned search-test map and direct interface-default regression as local commit 35118ad. The two active tests in tests/bezier/search.rs at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 map to existing scalar search tests. The audit also records generic coordinate coverage, branch traversal order, and the direct FindExtremities output check already on main. A missing direct call through IBezierCurve.SearchWithBounds is now covered and verified against the free SearchBounds4 operation. Focused .NET 8 Release search tests pass 6/6 after conflict resolution and integration; no production mismatch was found. The broader flo_curves API/behavior audit remains incomplete, with estimated parity about 83%.

## 0.8.0 normal and tangent source-test coverage — 2026-12-09

Integrated the pinned `normal.rs` and `tangent.rs` source-test map as local commit 6ba09e2. It maps the active normal assertions to existing versioned tests and adds the missing tangent component checks at t = 0, 0.5, 0.7, and 1, plus a generic non-built-in curve regression for the public normal/tangent helpers and Tangent factory. Focused .NET 8 Release tests pass 18/18 after integration; no production discrepancy was found. The exact source commit is 59e235e20cf1d2de919d257a9eead53f49671128 (published archive SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841). The wider API/behavior audit remains incomplete; estimated parity is about 83%.

## Full-suite checkpoint after search and normal/tangent audits — 2026-12-09

After integrating the 0.8.0 search-default and normal/tangent source-test coverage, the full Windows .NET 8 Release suite passes 1,637/1,637 with no skips (28 seconds). This is the current Windows suite count; the last full offline Linux checkpoint remains 1,631/1,631 before these test-only additions. No production code changed in these three audit integrations. Overall flo_curves parity is still estimated at about 83%, and the API/behavior audit remains incomplete.

## 0.8.0 derivative helper overload coverage — 2026-12-09

Integrated the 0.8.0 derivative source-test map and direct overload test as local commit c66c695. The pinned source has one active derivative assertion for scalar derivative4; the existing tests already cover generic derivative4 and derivative3 through curve characteristics. New focused coverage checks scalar and generic derivative4, derivative3, and derivative2 outputs and difference ordering. The focused .NET 8 Release geometry tests pass 7/7 after integration; no production mismatch was found. Source identity is embedded commit 59e235e20cf1d2de919d257a9eead53f49671128 in the published archive with SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841. Overall parity remains estimated at about 83%; the full audit remains incomplete.

## 0.8.0 CurveSection source-test map — 2026-12-09

Integrated the six-test source map for tests/bezier/section.rs and direct section factory regression as local commit 05cbd57. Existing tests covered section parameter mapping, nested subsections, and conversion through ToCurve; the missing call shape was Curve<Coord2>.FromCurve(section), now checked across 11 points against the original curve interval. Focused .NET 8 Release CurveSection tests pass 4/4 after integration. The map uses embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128 and published archive SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841. No production mismatch was found; overall parity remains about 83% and the complete audit remains open.

## 0.8.0 bounds and curve-extremity source-test map — 2026-12-09

Integrated the pinned bounds test map and an ordered FindExtremities regression as local commit 4f68a89. The active bounds.rs source assertions map to existing straight and curved bound tests; the audit also records coverage for public bounding_box4, caller-selected bounds factories, and exact/fast curve bounds. The new symmetric-arch case verifies both BezierAlgorithms.FindExtremities and Curve.FindExtremities return [1.0, 0.5] in source order and produce the expected exact box. It supplements the existing three-candidate extremity check. The combined focused geometry, bounds-factory, and search tests pass 15/15 after integration. No mismatch was found; estimated parity is about 83% and the complete API/behavior audit remains open.

## 0.8.0 curve-characteristic extension coverage — 2026-12-09

Integrated the active characteristics.rs source-test map and direct extension calls as local commit 8c5c50a. The three pinned source assertions are mapped to direct Characteristics/Features extension and free-function checks; the existing 4,096-case Rust differential covers categories, feature kinds, parameters, and loop points. The new regression exercises the extension methods on the exact pinned loop curves. Focused .NET 8 Release characteristics tests pass 9/9 after integration; no behavior mismatch was found. Overall parity remains estimated at about 83%, and the API/behavior audit remains incomplete.

## 0.3.1 CurveSection source-test map — 2026-12-09

Added the active source-test map for the six tests in tests/bezier/section.rs at exact tag commit fccd933942532562557be2a61a706ebc0a1f1888. Existing C# coverage mapped section parameters, nested subsections, and conversion through ToCurve, but did not call the public Curve<TPoint>.FromCurve(section) factory used by the Rust test. Added that direct call and sampled its output against the original interval. Focused .NET 8 Release CurveSectionV031 tests pass 4/4. No implementation mismatch was found. This is version-specific to the 0.3.1 baseline and does not collapse it with 0.8.0. The complete audit remains open and estimated parity is about 83%.

## 0.8.0 generic deformation input coverage — 2026-12-09

Integrated the 0.8.0 deformation source-test map into the maintained offset audit and added a custom-input-curve regression as local commit b8ccacd. The three active move_point assertions remain covered; the added test exercises the generic input-curve bound independently from the selected output factory. Focused .NET 8 Release deformation tests pass 6/6 after integration. No arithmetic mismatch or production change was found. The published archive identity remains SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841 at embedded source commit 59e235e20cf1d2de919d257a9eead53f49671128. Overall parity remains approximately 83%; the full API/behavior audit is incomplete.

## 0.8.0 heterogeneous curve-overlap call shape — 2026-12-09

Added direct generic overlap coverage as local commit 1b1dfbf and documented it in API_DIFFERENCES.md (commit 852369d). CurveSection<Coord2> is passed directly to OverlappingRegion beside Curve<Coord2> in both operand orders; the returned parameter intervals are checked against the pinned section range. Existing source-derived tests converted the section to a built-in Curve and therefore did not exercise heterogeneous curve type arguments. Focused .NET 8 Release overlap tests pass 11/11 after integration. No mismatch was found; overall parity remains about 83% and the API/behavior audit remains incomplete.

## 0.8.0 point-to-parameter source-test map — 2026-12-09

Integrated the active solve.rs source-test map and the missing second scalar middle-root assertion as local commit c57ebf5. The map records coverage for the seven source tests, including scalar basis solving, curve point-to-parameter defaults, endpoint and out-of-range behavior, the custom curve evaluation interface, and the randomized/adversarial corpora. Focused .NET 8 Release PointSolverV080 tests pass 15/15 after integration. No production discrepancy was found; overall parity remains estimated at about 83%, and the full audit is still open.

## Full Windows suite checkpoint — 2026-12-09

After integrating recent test-only audits for 0.3.1 CurveSection conversion and 0.8.0 characteristics, deformation, overlap, and point solving, the full Windows .NET 8 Release suite passes 1,644/1,644 with no skips (25 seconds). No production code changed in these integrations. The most recent full offline Linux result remains 1,631/1,631 before these additions. The complete API/behavior audit remains open; estimated parity stays at approximately 83%.

## 0.8.0 generic self-intersection input coverage — 2026-12-09

Integrated the custom self-typed input regression and API map note as local commit db2a3a2. The three active source assertions for simple, full-curve, and narrow loops were already covered; the gap was the public generic overload with a non-built-in IBezierCurve implementation. The new test compares the resulting parameters by evaluating both points on that custom curve. Focused .NET 8 Release self-intersection tests pass 5/5 after integration; no mismatch was found. Overall parity remains estimated at about 83% and the complete audit remains open.

## 0.8.0 path-intersection generic line contract — 2026-12-09

Integrated the side-chat path-intersection audit as local commit `3f738c1`. The pinned 0.8.0 Rust path-intersection source cases were already represented; the audit found one untested public call shape, `IntersectsLine(path, custom ILine)`, and added a direct regression comparing its hit tuple with the endpoint-pair overload. No production mismatch or production-code change was found. The focused path-intersection filter passes 34/34, and the full Windows .NET 8 Release suite passes 1,647/1,647 with no skips after integration. The full API/behavior audit remains incomplete; estimated parity remains approximately 83%.

## 0.3.1 CurveSection source contract — 2026-12-09

Integrated side-chat commit `29a8169`. The exact-tag audit found two gaps in behavioral coverage: the nested-section test checked only its mapped interval, not the source test's 11 sampled points, and the tests did not obtain a section through the generic `IBezierCurve.Section` default. The source-factory test now uses public `Curve.FromCurve` rather than the internal `ToCurve` helper. No production mismatch was found. The section/factory filter passes 6/6, and full .NET 8 Release suites pass 1,647/1,647 on Windows and offline Linux with no skips. A separate scope check confirmed that flo_curves 0.3.1 has no path-stroking module or public API; the distinct `BrushStroke` API is being audited separately. Estimated parity remains about 83%; the full API/behavior audit remains open.

## 0.3.1 offset/deformation source-test map — 2026-12-09

Integrated the side-chat audit note as local commit `4c17c0e`. At the exact 0.3.1 tag, `tests/bezier/mod.rs` includes four active deformation tests but no direct offset test module. All four deformation assertions now have explicit C# mappings; the offset behavior checks are clearly labeled as project-added Rust-generated oracle coverage rather than upstream test ports. No missing stable case or production mismatch was found. Focused deformation, offset, and pinned-oracle runs passed 9 tests total. A broader grouped filter hit a VSTest test-host connection timeout at 90 seconds; the narrower oracle filter passed. The full API/behavior audit remains open; estimated parity remains about 83%.

## 0.3.1 curve-interface subdivision factory — 2026-12-09

Integrated the side-chat test and audit update as local commit `bfdf619`. The two active 0.3.1 `subdivide.rs` tests already map to C# parameter-range checks; the uncovered C# call shape was the `IBezierCurve.Subdivide<CurveOut>` default dispatching through a caller-selected factory. The new regression checks both output control sets and the split parameter ranges. The exact test passes 1/1. Full .NET 8 Release suites pass 1,648/1,648 on Windows and offline Linux, with no skips. The VSTest class-wide filter hit a 90-second test-host connection timeout in the side worktree, so only the exact regression is reported as focused evidence. No production code changed; overall parity remains approximately 83% and the full audit remains open.

## 0.8.0 stroke boundary differential and open termination gap — 2026-12-09

Integrated the side-chat boundary oracle as local commit `8184688`. It pins empty-path outputs at widths 2, 0, and -2, accuracy and minimum-sample boundaries, and small-arch output geometry; the fixture SHA-256 is `C44E0DD796D59F3B1E51D67BA6E281B96B1A229A630BB77F19F85FE39228F18C` from the published archive source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The three safe focused regressions pass individually. A real gap remains: for the small arch at width `0.02`, accuracy `1e-5`, and minimum sample distance `0`, Rust returns 17 ordered segments but the C# call did not finish within 15 seconds. The full Rust output is retained as a repro fixture; the hanging C# call is excluded from the normal test suite while the side branch investigates a fix. Zero and negative widths for nonempty paths remain untested. The full parity audit remains incomplete, estimated at approximately 83%.

## Correction: 0.8.0 stroke zero-minimum result — 2026-12-09

The earlier 0.8.0 stroke checkpoint described the zero-minimum case as a likely production termination gap based on a bounded VSTest timeout. Follow-up isolated execution corrected that conclusion: a standalone .NET Release harness called `StrokePath` with the exact small-arch input and returned one path with 17 ordered segments; every coordinate matched the pinned Rust fixture with zero delta. VSTest timed out before xUnit discovery for that filtered case, while a neighboring focused case passed 1/1. This is a test-runner limitation, not a confirmed production parity gap; no production code changed. The full audit remains open, and the earlier 83% estimate is unchanged.

## 0.8.0 non-finite offset and degenerate-curve differential — 2026-12-09

Integrated the side audit as local commit `f0b4a23`. The new matrix covers six bounded, terminating inputs across `offset_scaling`, `offset_lms_sampling`, and `offset_lms_subdivisions` (18 Rust outputs): NaN offsets, signed-infinity endpoints, and degenerate point curves. NaN values compare explicitly as NaN; infinities require the same sign. The oracle was generated from the published 0.8.0 archive (SHA-256 `09185B48758F5AE32E6927210F428DFA9BA5810E389562A8C7D653BC94337841`), whose embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128`; upstream source was not modified. No production mismatch was found. After rebuilding the integrated test project, the new test and two neighboring focused offset tests pass individually (1/1 each). The full .NET 8 Release suite also passes 1,652/1,652 on Windows with no skips. The overall API and behavior audit remains incomplete; estimated parity is approximately 83%.

## 0.8.0 concave fill duplicate-hole tie ordering — 2026-12-09

Integrated side audit commit `3bb82c7`. The fixture checks both insertion orders of two identical irregular holes in a concave outer path, comparing ordered fitted curves, graph points/edges and metadata, plus seven topology samples. Pinned Rust outputs agree across the two orders; C# matches both and no production discrepancy was found. The oracle uses the published 0.8.0 archive (SHA-256 `09185B48758F5AE32E6927210F428DFA9BA5810E389562A8C7D653BC94337841`), embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, and roots 0.0.8. The focused `ab` and `ba` tests pass individually; the full .NET 8 Release suite passes 1,654/1,654 on Windows with no skips. The overall API and behavior audit remains incomplete; estimated parity is approximately 83%.

## 0.8.0 near-equal concave-fill hole ordering — 2026-12-09

Integrated side audit commit `328976c`. Three gaps between non-identical irregular holes (`0.1`, `0.001`, `0.00001`) were tested in both insertion orders. All six Rust calls terminate, and C# matches the ordered fitted paths, graph points and edges, metadata, and six topology samples; output changes with insertion order, with no parity mismatch. The oracle used the published 0.8.0 archive (SHA-256 `09185B48758F5AE32E6927210F428DFA9BA5810E389562A8C7D653BC94337841`), embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, and roots 0.0.8. Fixture and generator hashes are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. The focused matrix passes 6/6 and the full .NET 8 Release suite passes 1,660/1,660 on Windows with no skips. The overall API and behavior audit remains incomplete; estimated parity is approximately 83%.

The item-by-item public signature, ray-crossing behavior, active source assertions, boundary classification, and generic C# interface mapping for 0.3.1 `path_contains_point` are recorded in [API_AUDIT_V031_PATH_CONTAINS_POINT.md](docs/API_AUDIT_V031_PATH_CONTAINS_POINT.md). A reversed-winding square oracle adds the missing orientation case: only the exact top-edge midpoint changes classification between windings, and C# matches the reversed result. The side branch initially exposed a forward-winding mismatch at `(5,8)` on its older base; after integrating here, the combined forward and reversed containment slice passes 21/21 on main. After integration, the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips.

## 0.3.1 Arc API audit

The item-by-item public surface and active upstream unit-test mapping for the exact 0.3.1 Arc module is recorded in [API_AUDIT_V031_ARC.md](docs/API_AUDIT_V031_ARC.md).

The 0.3.1 Arc API audit at `docs/API_AUDIT_V031_ARC.md` maps all public items and active upstream assertions; it found no missing symbol or numerical mismatch. A direct test now covers all three caller-selected factory routes (`Circle.ToCurves<TCurve>`, `CircularArc.ToBezierCurve<TCurve>`, and `Circle.ToPath<TPath>`). The focused regression passes 1/1 and the full .NET 8 Release suite passes 1,661/1,661 on Windows with no skips. No production code changed; the overall API and behavior audit remains incomplete, estimated parity approximately 83%.

## 0.3.1 Debug API audit

The item-by-item public surface, source-defined formatting behavior, and active upstream test status for the exact 0.3.1 Debug module are recorded in [API_AUDIT_V031_DEBUG.md](docs/API_AUDIT_V031_DEBUG.md).

The 0.3.1 Debug inventory in `docs/API_AUDIT_V031_DEBUG.md` maps its two public functions and finds no active upstream debug-module unit tests or missing C# symbol. A new regression pins SVG escaping of the edge-index arrow. It passes 1/1 on main; the full .NET 8 Release suite passes 1,662/1,662 on Windows with no skips. The side-worktree VSTest stall did not reproduce here. No production code changed; overall parity remains approximately 83% and the full audit remains open.

## 0.3.1 Bezier overlap API audit

The exact-tag overlap API signatures, source-to-test mapping, and distinction from curve intersection clipping are recorded in [API_AUDIT_V031_OVERLAPS.md](docs/API_AUDIT_V031_OVERLAPS.md).

The 0.3.1 overlap audit maps all ten active Rust overlap assertions to existing C# coverage, including the generic custom-curve dispatch. No duplicate fixture or production change was needed. The six `CurveOverlapV031Tests` pass on main (6/6). This inventory is distinct from curve-intersection clipping and reports no missing API symbol or confirmed mismatch.

## 0.8.0 Bezier overlap API audit

The exact archive overlap API signatures, source-to-test mapping, and differences from 0.3.1 are recorded in [API_AUDIT_V080_OVERLAPS.md](docs/API_AUDIT_V080_OVERLAPS.md).

The 0.8.0 overlap audit in `docs/API_AUDIT_V080_OVERLAPS.md` maps all 22 active Rust overlap tests and records the archive SHA, embedded source commit, and roots 0.0.8. It adds the endpoint-wrapped collinear case in both operand orders and strengthens parameter-range assertions for three line cases; no production mismatch was found. The focused overlap suite passes 12/12 on main, and the full .NET 8 Release suite passes 1,663/1,663 on Windows with no skips.

## 0.8.0 Arc API audit

The item-by-item public surface, generic conversion call shapes, and active upstream test mapping for the published 0.8.0 Arc module are recorded in [API_AUDIT_V080_ARC.md](docs/API_AUDIT_V080_ARC.md).

The 0.8.0 Arc API audit in `docs/API_AUDIT_V080_ARC.md` maps the published module exports and all three active Rust tests. A direct regression now covers caller-selected factories for circle curves, a circular-arc curve, and a path. It passes 1/1 on main; the full .NET 8 Release suite passes 1,664/1,664 on Windows with no skips. No production code changed; the overall API and behavior audit remains incomplete.

## 0.8.0 ring-crossbar boolean arithmetic — 2026-12-09

The pinned archive’s crossbar assertions had cleanup coverage, while direct boolean coverage used no inner ring. The side audit adds a four-variant ring-plus-crossbar oracle for add, intersect, subtract, and full-intersect, comparing ordered path geometry and all full-intersection groups. The generator and fixture provenance are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`; no production change was needed.

The integrated 0.8.0 ring-crossbar differential passes 1/1 on main. It covers four operand-order/winding variants for add, intersect, subtract, and all three full-intersection groups. The oracle is from published archive SHA-256 `09185B48758F5AE32E6927210F428DFA9BA5810E389562A8C7D653BC94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8; the 394-row fixture hash is recorded in the generator README. The full .NET 8 Release suite passes 1,665/1,665 on Windows with no skips. No production mismatch was found.

## 0.8.0 cubic/line GraphPath crossing — 2026-12-09

The pinned GraphPath collision matrix already covers tangencies and coincident curved paths, but not a transverse cubic/line crossing. The side audit adds both operand orders and compares the complete ordered graph (points, edges, labels, controls, kinds) plus curve-clip parameter pairs. The oracle provenance and fixture hashes are in the generator README. No production change was needed.

The 0.8.0 cubic/line GraphPath crossing matrix passes 2/2 on main, with both operand orders matching the full ordered graph and clip parameters from the published Rust source. The archive SHA-256, embedded source commit, roots 0.0.8, and fixture hashes are recorded in the generator README. The full .NET 8 Release suite passes 1,667/1,667 on Windows with no skips. No production change was needed; overall parity remains approximately 83% and the broader audit is open.

The 0.3.1 offset edge-input differential covers nine terminating cases: zero/negative offsets, NaN and signed-infinity offsets, and a constant point curve. All ordered curve outputs and eight coordinates match the exact tag; no production change was needed. The generator used tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with roots 0.0.6; fixture hash and provenance are in the generator README. The focused matrix passes 1/1, and the full .NET 8 Release suite passes 1,668/1,668 on Windows with no skips. The broader API/behavior audit remains incomplete; estimated parity is approximately 83%.

Main-branch verification of the curved-stroke coverage review: `PathStroking` tests pass 33/33 and `PathStrokeJoinCornersV080Tests` pass 3/3 (36 total, no skips). This confirms the documented curved joins, multi-cubic path, hairpin cleanup, and closed figure-eight cleanup coverage without adding duplicate fixtures.


## 0.8.0 cubic/cubic GraphPath collision coverage review — 2026-12-09

Reviewed the published archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; roots 0.0.8) and its corresponding active `tests/bezier/path/graph_path_tests.rs` cases. The published archive omits `tests/`, so the source-test map uses that embedded commit's test tree; its curved collision cases are `collide_circles` (overlapping cubic-circle paths, asserting 10 graph points), `collisions_with_edge_ends_2` (multi-cubic endpoint proximity, asserting added-edge count), `ray_collide_doughnuts_near_intersection` (even ray-hit count), and `ray_collide_doughnuts_many_angles` (even hit count over 3,600 ray directions). C# counterparts are `CollidingCirclesPreservesOriginalSlotsAndLinksBothIntersectionPoints`, `CollideSplitsNearCoincidentCurvedPathEndsIntoTwoAdditionalEdges`, `RayNearTheIntersectionOfTwoDoughnutsProducesEvenCollisionCount`, and `RayCollisionsAcrossTwoDoughnutsStayEvenAcrossTheFullCircle`.

The C# exact-archive differential adds broader cases than those active Rust assertions: `CubicCubicApexTangencyMatchesPinnedRustGraph` checks both collision operand orders; `CollideSplitsAndRetainsAReversedNonCollinearCubicSubcurve` and the same-direction/reversed subcurve tests pin coincident cubic overlap; `SeededCubicLoopCollisionMatrixMatchesPinnedRustGraphs` covers 48 disjoint, containment, partial-overlap, corner-overlap, identical, and nested loop pairs with independently reversed winding; `SeededIrregularSixCubicCollisionMatrixMatchesPinnedRustGraphs` covers 24 irregular six-cubic loop pairs; and the non-collinear cubic/inflection overlap parameter matrices cover eight subcurve intervals each. These fixtures compare ordered point slots and outgoing-edge order, directed endpoints, labels, controls, and—where the fixture records them—edge kinds. This already provides distinct tangent, multi-crossing/overlap, coincident, reversed-subcurve, winding, and operand-order evidence; no new geometry fixture is warranted.

The seeded graph snapshots do not serialize each edge's `following_edge_ref` result as a separate oracle row. The selected cubic/cubic apex-tangent fixture now closes that evidence gap for its four forward edges in both operand orders: the generator maps each returned `GraphEdgeRef` to its canonical `all_edge_refs()` index, and the C# regression checks those successor indices exactly. The two fixture hashes and regeneration method are in the generator README. This pins successor links for the selected existing geometry without adding another topology; the broad seeded matrices still compare ordered points/edges, labels, controls, and edge kinds.

## 0.8.0 cubic/cubic GraphPath following-edge mapping — 2026-12-09

Extended the existing exact cubic/cubic apex-tangent oracle for both collision operand orders. Against the published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8), Rust 1.100.1 emits canonical successor indices for every forward edge by pairing `all_edge_refs()` with `following_edge_ref()`. The API returns a `GraphEdgeRef`, so the generator derives its integer index by equality against the enumerated references rather than reading private fields. `CubicCubicApexTangencyMatchesPinnedRustGraph` now asserts all four mappings for each operand order. Fixture SHA-256: forward `E8137EB2227022C14A3C7D6ED9745A2D9541FDD8BA716C491F9DD4BD53C99A54`; reversed `2A33DDD8C7DB6CE350E867240E07B910970634DC9EEF52E982F7958723548E9C`. The focused test passed 2/2 on the side branch and was rerun at 2/2 on current main; the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips. The upstream checkout and archive remain untouched.

## 0.8.0 overlapping-circle GraphPath following-edge mapping — 2026-12-10

Extended the existing `graph_path_tests.rs::collide_circles` differential, which collides two cubic-circle paths and retains two intersection vertices. From the checksum-pinned 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`; roots 0.0.8), separate Rust 1.100.1 Windows/MSVC and offline Linux container runs serialize all 12 canonical forward-edge successor indices via public `all_edge_refs()` and `following_edge_ref()`. Both host outputs agree on topology, edge order, and successor mapping. `CollidingCirclesPreservesOriginalSlotsAndLinksBothIntersectionPoints` compares every index exactly along with the existing graph fixture. Windows fixture SHA-256: `963A0624500E678207C32E6868CFA472BAB5DCE3753E91DAE2CC6CD3A03DDB6F`; Linux fixture SHA-256: `4227D3CF4CAB45A6639F90081AF4F421357133E2012F50481785EB8DF6C61E68`. The focused Windows test passed 1/1 on the side branch and was rerun at 1/1 on current main; the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips. No topology or production code changed, and the upstream checkout/archive were untouched.

## 0.3.1 overlapping-circle GraphPath following-edge mapping — 2026-12-10

Extended `graph_path.rs::collide_circles` from exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (roots 0.0.6). The pinned API provides `all_edge_refs()` and `following_edge_ref(GraphEdgeRef)`. Separate Rust 1.100.1 Windows/MSVC and offline Linux runs confirmed the existing 10-point/12-edge graph geometry unchanged and emitted a successor slot for each forward edge. The C# circle regression now requires a ninth field on all 12 edge rows, and `AssertGraphMatchesPinnedOracle` compares the mapped reference exactly. Both host mappings match. Windows fixture SHA-256: `58DC02BFACA96FABDE74432B4822A94B8BC8E7DE08DD8A6ECA907FF0259FBCAD`; Linux fixture SHA-256: `276C3180E0654E3F6A08AEB56AB33EE187F1FEA950A3097939B8E8D493233105`. The focused test passed 1/1 on current main; the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips. Only successor-index fields were added, with no production or upstream changes.

## 0.8.0 cubic/line GraphPath following-edge mapping — 2026-12-10

Extended the existing transverse cubic/line collision oracle for forward and reversed operand order. The generator now emits a separate successor row for each of the 10 forward edges, indexed by canonical `all_edge_refs()` order and resolved through public `following_edge_ref()` equality. The C# theory compares all mappings while filtering these rows out of the existing graph and clip assertions. Regeneration preserved every prior geometry and hit row exactly. The published archive SHA-256 is `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8); Rust 1.100.1 built the disposable archive consumer offline. There are no separate Linux fixtures for this case. Windows fixture SHA-256: forward `61D41C5DD05E17886CB8716D5F4CD9DB790515BAEF637F4A41EEBFC67D046F21`; reversed `B954F07FDA0BBF023229B36D85094B15F44E0D5274BF78A91EB6E2E71496B8D2`. The focused Release theory passes 2/2 on current main; the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips. No production or upstream changes.

## 0.8.0 irregular six-cubic GraphPath following-edge matrix — 2026-12-10

Extended the existing 24-case irregular six-cubic collision matrix without changing any prior case inputs or geometry rows. Each graph now records one canonical successor index for every forward edge, using public `all_edge_refs()` order and equality lookup of `following_edge_ref()`. Independent Rust 1.100.1 Windows/MSVC and network-disabled Linux runs from the published archive produced 352 mappings apiece; the host successor maps are identical, and each host's pre-existing geometry rows match exactly after excluding the new records. The archive SHA-256 is `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841` (source commit `59e235e20cf1d2de919d257a9eead53f49671128`, roots 0.0.8). The focused Release matrix passed 1/1 on current main; the full .NET 8 Release suite passes 1,669/1,669 with no failures or skips. Windows fixture SHA-256: `86965A4C51125AB22D550DFD5EC5082FAA2B85D7402F223EB7B2AF5A762209B8`; Linux fixture SHA-256: `3391E3433A4BC88C655376F7F4B0A1080DE4CFD3C83F0DEF85FFDE780609A0AB`. No production or upstream changes.

## 0.8.0 stroke zero-minimum fixture-backed regression — 2026-12-10

Added `PathStrokingEdgeOracleV080Tests.SmallCurvedPathWithZeroMinimumSampleDistanceMatchesPinnedRust` for the existing small-scale arch at width `0.02`, accuracy `0.00001`, and minimum sample distance `0`. It compares every ordered segment against the published 0.8.0 Rust fixture; the focused Release test passes 1/1, and the complete .NET 8 Release suite passes 1,670/1,670 with no failures or skips. This case had previously been confirmed with a standalone Release harness but omitted from xUnit after a test-host discovery stall; the focused xUnit run now succeeds. Updated `docs/API_AUDIT_V080_PATH_STROKING.md` to record the result and remove the stale claim of a confirmed termination discrepancy. Zero and negative widths for nonempty paths remain unverified. No production code or upstream repository changed.
## 0.8.0 seeded cubic-loop GraphPath following-edge matrix — 2026-12-10

Extended the existing 48-case seeded cubic-loop matrix with canonical successor indices for all 484 forward edges. Each record uses `all_edge_refs()` ordering and locates `following_edge_ref()` results by public reference equality. Independent Windows/MSVC and network-disabled Linux Rust 1.100.1 runs use the published 0.8.0 archive (SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; source commit `59e235e20cf1d2de919d257a9eead53f49671128`; roots 0.0.8) and `rand` 0.8.8, matching the original seeded geometry. All 1,013 previous rows per host remain unchanged, and normalized outputs, including successor maps, match across hosts. `SeededCubicLoopCollisionMatrixMatchesPinnedRustGraphs` compares every mapping; its focused Release test passed 1/1 in the side worktree and was rerun 1/1 on main. After integration, the full Windows .NET 8 Release suite passed 1,670/1,670 with no failures or skips. Windows fixture SHA-256: `9D5D9614966B6C3819729053EA79E906985D80D1F92ABFA0785C4896736EDF2E`; Linux fixture SHA-256: `5B9BE60F70B89900A67BB1D869B727AEB44DCF16E088875A865FF25A63F56356`. No production or upstream changes.
## 0.3.1 GraphPath accuracy-grid merge boundaries — 2026-12-10

Added three exact-source cases around signed half-cell boundaries for `CombineOverlappingPoints(0.1)`: nearby coordinates on opposite sides of positive and negative boundaries do not merge (`false`), while `0.05/0.051` and `-0.05/-0.051` form two simultaneous merge groups (`true`) in interleaved and reversed insertion order. The fixtures compare the returned change flag, every ordered graph point/edge and label, control values, and canonical following-edge indices; each merged path continuation remains intact. Generated independently on Windows/MSVC and network-disabled Linux with Rust 1.100.1 from exact source commit `fccd933942532562557be2a61a706ebc0a1f1888`, whose manifest pins roots 0.0.6. Normalized host rows match. The focused merge theory passed 3/3 in the side worktree. On that checkout's full Windows suite, 1,631/1,632 passed; the sole failure was reproduced with an isolated filter as `BezierPathV031Tests.SquareVerticesAndAdjacentBoundaryPointsMatchPinned031RustOracle` at `BezierPathV031Tests.cs:227`: `Assert.Empty()` reports `(5,8): Rust=True, C#=False, C# hits=[]`. Current-main verification is recorded after integration below. No production or upstream changes.
### Current-main verification — 2026-12-10

After integrating the merge-boundary cases as `8a1aecb`, the focused theory passes 3/3 on current main. `BezierPathV031Tests.SquareVerticesAndAdjacentBoundaryPointsMatchPinned031RustOracle`, which failed in the side worktree, passes 1/1 here; the complete Windows .NET 8 Release suite passes 1,673/1,673 with no failures or skips. The side-worktree containment failure is therefore not reproducible on current main. The merge-boundary changes are test and documentation only; no upstream or production code changed.
## 0.8.0 seeded rectangle GraphPath following-edge mapping — 2026-12-10

Extended the existing 48-case rectangle collision matrix with one canonical successor row per forward edge. The pinned published archive is flo_curves 0.8.0, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, embedded source commit `59e235e20cf1d2de919d257a9eead53f49671128`, with roots 0.0.8 and cached rand 0.8.8. Both Windows/MSVC and offline Linux Rust 1.100.1 generators enumerate `all_edge_refs()` and resolve each `following_edge_ref()` through public equality. The C# test checks all 464 edge mappings per fixture; prior inputs and graph rows were byte-for-byte verified unchanged. The two host successor maps agree. Updated fixture SHA-256: Windows `0E4AC2C5030418074936AE73931BD8DC20433B10161E9BBFC2F8703CBCBF0056`; Linux `6B0832B1F34359C8F77F276ABF0AC338FCEA45732C9793820A336208BB875764`. The focused Release matrix passes 1/1 in the side worktree. Full Windows Release suite in that side checkout: 1,631/1,632; its sole failure is the previously identified `BezierPathV031Tests.SquareVerticesAndAdjacentBoundaryPointsMatchPinned031RustOracle` at `(5,8)`, which passes on current main. Current-main verification is recorded separately below.
### Current-main verification — 2026-12-10

After integrating the rectangle successor-map change as `c99766e`, the focused matrix passes 1/1 on current main and the full Windows .NET 8 Release suite passes 1,673/1,673 with no failures or skips. No production or upstream code changed.
## 0.8.0 GraphPath merge accuracy edge semantics — 2026-12-10

The published 0.8.0 source implementation of `GraphPath::combine_overlapping_points` applies its proximity comparisons without validating the supplied accuracy. Rust squares the accuracy during distance comparisons, so negative finite values have the same effect as their positive magnitude. Zero and NaN do not merge the separated endpoints in the pinned case; positive and negative infinity merge them. The C# method previously rejected negative, zero, and non-finite values before reaching the algorithm. Its guard is removed. A separate follow-up removed the Collide and SelfCollide guards as well; pinned coverage across positive/negative finite, zero, NaN, and both infinities is summarized below.

The archive-backed fixture covers all six values and compares the return value plus the complete ordered graph state, including point positions, edge endpoints, labels, controls, and following-edge relationships. Focused Windows Release coverage passes 6/6; the full .NET 8 Windows Release suite passes 1,679/1,679 with no skips. The generator and fixture provenance and hashes are in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. A separate Rust 1.100.1 Linux Docker run independently regenerated the output after fetching dependencies; all 197 lines match the Windows/MSVC fixture after line-ending normalization. No upstream source or published archive was modified. This is a confirmed behavior correction, not a claim that the broader API/behavior audit is complete; the rough overall parity estimate remains approximately 83%.

## 0.8.0 GraphPath collision accuracy edge cases — 2026-12-10

The pinned collide and self_collide implementations do not validate accuracy before calling curve clipping. Bounded Rust probes terminate on the selected crossing-line and bow-tie geometries for positive and negative finite values, zero, NaN, and both infinities. Negative finite values produce the same graph as their positive magnitudes because the clipping threshold is squared; zero and NaN leave these graphs unsplit, while infinities produce the larger collision outputs recorded in the oracle. The C# positive-only/finite guard was removed so these cases follow the pinned algorithm.

The 12-case differential covers two crossing lines through Collide and a bow-tie path through SelfCollide, each at positive and negative accuracy, zero, NaN, and both infinities. It compares every ordered graph point and edge, including controls, labels, and following-edge mappings. The published 0.8.0 archive is SHA-256 09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841, source commit 59e235e20cf1d2de919d257a9eead53f49671128, roots 0.0.8. Windows/MSVC and Linux Rust 1.100.1 outputs match after line-ending normalization; provenance and hashes are in tests/FloCurves.Tests/Fixtures/Generators/README.md. Focused coverage passes 12/12, and the full Windows .NET 8 Release suite passes 1,691/1,691 with no skips. No upstream source or crate archive was modified.

## Versioned public API inventories — 2026-12-10

Integrated side-chat commits a8cd4f1 and 3442f0d, adding whole-surface inventories for the published 0.8.0 archive and exact 0.3.1 tag. They map each public module/export area to the C# namespace and the existing focused audit records. No missing public symbol or confirmed behavior mismatch was found. The 0.8.0 inventory added one direct generic CurveOffset.Offset<TCurve,TPoint> caller-selected output-factory regression; its focused Release test passes 1/1. The 0.3.1 review found its generic offset, deformation output factory, and curve/path factory call shapes already tested, so it added no duplicate tests. The full Windows .NET 8 Release suite passes 1,692/1,692 with no skips after integration. Both inventories are linked from docs/API_DIFFERENCES.md. The broader behavior audit remains incomplete; estimated parity remains approximately 83%.

## Current Linux verification — 2026-12-10

A disposable clone of main commit ef1cd21 ran the complete .NET 8 Release suite in Docker with networking disabled and the existing local NuGet cache mounted read-only. Result: 1,692 passed, 0 failed, 0 skipped. Restore emitted NU1900 because the online vulnerability metadata endpoint was unavailable offline; the packages restored from cache and compilation and tests completed successfully. This verifies the current Windows-tested checkpoint on both operating systems; macOS remains unverified.

## Bounded 0.8.0 stroke-width probes — 2026-12-10

The previously unverified nonempty zero/negative stroke-width gap now has bounded execution evidence. Rust 1.100.1 Windows/MSVC exceeded five seconds with no output for width 0 and -2 on the 10-unit arch; both widths also exceeded five seconds on a straight line. The .NET 8 implementation exceeded five seconds on the same arch for both widths. This does not prove infinite loops or full Rust/C# parity. No production behavior or test suite was changed. The path-stroking audit and generator provenance now record this distinction; output parity remains unverified until a bounded, source-faithful result can be obtained.

## 0.3.1 GraphPath accuracy edge semantics — 2026-12-10

Integrated as `0cd93ed` from the independent audit worktree. Against the exact `flo_curves` 0.3.1 tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (whose manifest pins roots 0.0.6), a 30-case Rust oracle covers `CombineOverlappingPoints`, `Collide`, and `SelfCollide` across positive/negative finite accuracy, zero, NaN, and both infinities. Cases include separated, near-merge, and crossing inputs; every ordered point, edge endpoint, label, control, kind, following-edge mapping, and merge return value is compared. The zero-accuracy case exposed a floating-point operation-order mismatch: Rust's coordinate/reciprocal reconstruction can yield NaN where the previous C# integer bucket path yielded signed zero. C# now preserves the source arithmetic and the focused Release test passes 1/1. The full Windows .NET 8 Release suite passes 1,693/1,693 with no skips. Fixture and generator hashes and Windows-only provenance are recorded in `tests/FloCurves.Tests/Fixtures/Generators/README.md`. Linux has not been rerun at this checkpoint; its latest recorded full-suite result is 1,692/1,692 on `ef1cd21`. The broader API and behavior audit remains incomplete, and the rough parity estimate remains approximately 83%.

## Current Linux verification — 2026-12-10

A disposable clone at commit `16ccd85` ran the complete `FloCurves.Tests.csproj` under the .NET 8 SDK in a Linux container with networking disabled and the local NuGet package cache mounted read-only. Result: 1,693 passed, 0 failed, 0 skipped. The .NET 8 SDK cannot parse the repository's `.slnx` solution format, so verification invoked the test project directly; restore, production build, test build, and the full test run all succeeded. The Windows suite at the same code checkpoint also passes 1,693/1,693. The working project checkout and upstream Rust repositories were not modified by this Linux run; macOS remains unverified.

## 0.8.0 three-way closed-path GraphPath collisions — 2026-12-10

Added in test-only commit `4bf9b9b`. A six-permutation oracle collides three closed triangles with distinct labels at a shared three-way junction, checking 19 point slots, 32 ordered edges, all labels and cubic controls, edge kinds, and every following-edge relationship. The published 0.8.0 Rust archive is checksum-pinned in the generator provenance and its manifest uses roots 0.0.8. Rust 1.100.1 Windows/MSVC and network-disabled Linux outputs match byte-for-byte across every permutation. Focused coverage passes 6/6 on both hosts, and the complete .NET 8 Release suite passes 1,699/1,699 on Windows and Linux with no failures or skips. No production or upstream source changed. The broader API/behavior audit remains incomplete; the rough parity estimate remains approximately 83%.

## 0.8.0 near-multiple root and nearest-point behavior — 2026-12-10

Added in test-only commit `41df2d1`. Eight bounded Rust probes cover the 0.8.0 public `find_bezier_roots` and `nearest_point_on_curve_bezier_root_finder`. The near-tangent quadratic profiles return two candidates at `ε=1e-4` and `1e-8`; at `ε=1e-12`, Rust returns `0.499999014697095845` and `0.500000000001999956`, with the second candidate near the center instead of the upper analytic crossing. The positive near-tangent profile returns no roots. Four nearest-point probes at `7/12 ± 1e-4` and `7/12 ± 1e-6` match the pinned parameter and point, switching from off-center minima below the critical height to the center above it. All probes terminate within 2.5 seconds; no C# mismatch was found and production code is unchanged. The near-multiple root focused coverage passes 2/2; the Newton intercept focused coverage passes 1/1 on Windows and Linux. The full Windows and Linux .NET 8 Release suites both pass 1,702/1,702 with no failures or skips. The earlier side-worktree full-suite report had one unrelated 0.3.1 containment failure; it does not reproduce on current main. The broader behavior audit remains incomplete and the rough parity estimate remains approximately 83%.

## 0.8.0 Space1D empty/inverted query parity — 2026-12-10

A Rust 1.100.1 oracle built offline against the pinned 0.8.0 archive confirms the release's traversal for empty and inverted query intervals. With `[0,4) -> a` and `[4,6) -> b`, `[2,2)` and `[3,1)` return `a` and region `[0,4)`, while `[5,3)` and `[4,4)` return no data or regions. The C# regression compares both query APIs' complete results; no production-code change was required. Focused coverage passes 1/1, and full Windows and offline Linux .NET 8 Release suites both pass 1,703/1,703 with no skips. This closes a bounded Space1D query edge slice; the full 0.8.0 API/behavior audit remains incomplete and the rough overall parity estimate stays near 83%.

## 0.8.0 multi-segment path distortion parity — 2026-12-10

A Rust 1.100.1 oracle against the published 0.8.0 archive exercises `distort_path` on two joined cubics with opposite control-point Y sums. Its callback maps the path start and each sampled point using the current original curve and local parameter. The 19-call trace confirms the first segment gets the initial start mapping plus its samples, the second segment gets its own curve at the shared endpoint, and t resets from 1 to 0. Rust returns two fitted cubics; the regression pins both complete control/end geometry. The focused test passes 1/1 and the full Windows and offline Linux .NET 8 Release suites pass 1,704/1,704 each. No production implementation change was needed. The full API/behavior audit remains incomplete and the rough parity estimate remains near 83%.

## 0.8.0 path debug definition output parity — 2026-12-10

A Rust 1.100.1 oracle against the published 0.8.0 archive confirms the exact multiline `bezier_path_to_rust_definition` output for a path containing two explicit cubics. The C# assertion compares the full string, including curve/control order, indentation, coordinates, and final builder call. Focused coverage passes 1/1; full Windows and offline Linux .NET 8 Release suites pass 1,705/1,705 with no skips. This closes a small public debug-format behavior slice without production changes; the broader API/behavior audit remains incomplete and rough parity stays near 83%.

## 0.3.1 GraphPath five-point collision buckets — 2026-12-10

Added a deterministic 0.3.1 Rust oracle for two simultaneous `CombineOverlappingPoints(0.1)` buckets containing five nearby start points apiece. The exact source is tag commit `fccd933942532562557be2a61a706ebc0a1f1888`, whose manifest pins roots 0.0.6. Windows/MSVC and network-disabled Linux Rust 1.100.1 produced identical 43-row output after line-ending normalization. The oracle records the change result, 20 ordered points, all 20 directed edges and their cubic controls, labels, and following-edge ordinals. Both groups select their first inserted point as the snap leader. Fixture SHA-256 is `A50592D79B2FA569E9726673109E94E32D9748EE4A16D4CFE14ADA58EAE777EF`; LF-normalized generator SHA-256 is `168DBB3CB230D2830AB2CDCAFC48100CA575F1A78077712FDB8997E10F5A7EBC`.

The focused C# regression passes 1/1. Full .NET 8 Release suites pass 1,706/1,706 on Windows and offline Linux with no failures or skips. No production or upstream code changed. This adds evidence for larger collision groups and two simultaneous buckets; wider input distributions and larger buckets still need audit. The overall parity estimate remains approximately 83%; no progress milestone threshold was crossed.

## 0.8.0 concave-fill exact seed boundaries — 2026-12-10

Expanded the pinned L-shaped `flood_fill_concave` seed matrix from six to thirteen positions. Seven exact-boundary probes cover the outer and reflex vertices plus points on the bottom, right, reflex-vertical, and reflex-horizontal edges. At the three exact vertices `(0,0)`, `(40,40)`, and `(40,100)`, Rust returns an empty path set; boundary-edge seeds produce two, two, four, and two paths respectively. The regression compares all emitted cubic coordinates and seven contour-topology queries for each seed.

Windows/MSVC and network-disabled Linux Rust 1.100.1 generated 277 rows with identical path/curve order and topology. Fifty-six floating-point coordinates differ by at most `2.41584530158434e-13`, so the fixtures remain host-specific. The focused regression passes 1/1; full Windows and offline Linux .NET 8 Release suites pass 1,706/1,706 with no failures or skips. Archive, fixture, and generator hashes are recorded in `docs/API_AUDIT_V080_CONCAVE_SEEDS.md` and the generator README. No production or upstream code changed. This closes the exact-seed boundary slice but not arbitrary seed-position or broader concave-boundary coverage; estimated overall parity remains approximately 83%, with no threshold milestone crossed.

## 0.8.0 concave-fill exterior seed behavior — 2026-12-10

Extended the exact L-shaped `flood_fill_concave` differential from 13 to 17 seeds with four positions outside the polygon. Pinned Rust returns one fitted path for `(-1,50)` and `(60,60)` (inside the notch), but empty path sets for `(101,20)` and `(20,101)`. Combined with the exact vertex and edge probes, the matrix shows that the source uses the seed to drive tracing and does not first enforce a simple inside/outside test.

Windows/MSVC and offline Linux Rust 1.100.1 produced 320 rows with identical path/curve order and topology; 56 coordinate values differ by at most `2.41584530158434e-13`. Focused C# regression passes 1/1 and full Windows/offline Linux .NET 8 Release suites pass 1,706/1,706 with no failures or skips. Updated fixture and generator hashes are in the seed audit and fixture README. No production or upstream code changed. Arbitrary seed positions and other concave outlines remain open; estimated overall parity stays near 83%, with no milestone threshold crossed.

## 0.8.0 concave-fill seed coverage on an asymmetric C-shape — 2026-12-10

Added eight Rust-oracle seeds across the existing asymmetric C outline: its left stem, upper and lower arms, open notch, top reflex vertex, positions on both sides of that corner, and an exterior-left point. Pinned Rust returns one path for the four filled regions (27, 23, 24, and 20 fitted curves), an empty path set at the exact reflex vertex, 14-curve paths on either side of the corner, and a two-curve path for the exterior-left seed. The regression compares all ordered cubic controls/endpoints and nine topology queries per seed.

Windows/MSVC and offline Linux Rust 1.100.1 outputs have identical row structure and topology over 211 rows; one coordinate differs by `7.105427357601e-15`. The focused test passes 1/1 on both .NET hosts; full Windows and offline Linux .NET 8 Release suites pass 1,707/1,707 with no failures or skips. The Linux offline run emits the expected NU1900 warning because NuGet vulnerability metadata is unavailable. No production or upstream code changed. This adds a distinct concave outline to the seed-position audit; other outline and seed combinations remain open.

## 0.8.0 asymmetric S-shape concave-fill seed matrix — 2026-12-10

Added a second asymmetric multi-notch outline to the 0.8.0 `flood_fill_concave` seed audit. Twelve probes cover five filled bands/stems, three notches, and positions on both sides of two reflex corners. A Rust 1.100.1 oracle against the checksum-pinned published 0.8.0 crate archive records all fitted cubics and twelve contour-topology samples per seed. Windows/MSVC and offline Linux oracle outputs have identical row topology and ordering across 494 rows; ten numeric fields differ by at most `1.27897692436818e-13`. The C# differential passes, and full .NET 8 Release suites pass 1,708/1,708 on Windows and Linux with no failures or skips. The Linux run used an offline NuGet cache and reported NU1900 because vulnerability metadata could not be fetched. No production or upstream source changed. Arbitrary concave outlines, seeds, and the broad API/behavior inventory remain under audit; rough overall parity remains approximately 83%.
## 0.8.0 arbitrary-degree Bézier roots corpus expansion — 2026-12-10

Expanded the deterministic `find_bezier_roots` control-polygon differential from 512 to 2,048 cases. The original 512-case prefix is byte-for-byte preserved; the additional 1,536 cases span control counts 2–17 (degrees 1–16) and y scales `1e-8`, `1e-6`, `1`, `1e6`, and `1e8`. The Rust generator completed within its 120-second bound. Windows/MSVC and offline Linux Rust 1.100.1 emitted byte-identical 2,048-row outputs. The full C# Release suites pass 1,708/1,708 on Windows and offline Linux; the Linux run reports the expected NU1900 warning because NuGet vulnerability metadata is unavailable. No production or upstream code changed. This broadens a bounded numerical sample, not complete behavior parity; the overall API/behavior audit remains open and rough parity remains approximately 83%.
## 0.8.0 arbitrary-x Bézier root parity and stagnation guard — 2026-12-10

Added six Rust-oracle cases for `find_bezier_roots` inputs with affine, nonuniform, descending, offset, and multi-crossing x controls. They confirm the public API returns x-coordinate values at zero crossings, not normalized t values for arbitrary control abscissas; the pinned alternating six-control input returns `NaN`. This exposed that the existing exact-zero endpoint safety guard ran before subdivision had stalled and returned `[0,203125]` instead. C# now applies that termination safeguard only when a subdivided child exactly repeats its parent's x/y control coordinates. The six-case differential and the existing exact-triple nontermination regression pass. Full .NET 8 Release suites pass 1,709/1,709 on Windows and offline Linux with no failures or skips; Linux reports NU1900 because offline NuGet vulnerability metadata is unavailable. No upstream source changed. Rough parity remains approximately 83%, and the two-baseline API/behavior audit remains open.

## 0.3.1 dense seeded GraphPath merge distribution — 2026-12-10

Added a second 230-path `combine_overlapping_points(0.2)` Rust oracle around 32 compact start centers. The distribution uses xorshift seed `0x031d_3e5e_0202_2026`, centers spaced by 0.3, and offsets in `[-0.15, 0.15]`. Rust 0.3.1 at exact tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (roots 0.0.6) returns `changed=true`, retains 460 point slots and edges, and combines 55 start slots into fan-in groups, with a maximum fan-in of 8 and 154 empty outgoing slots. The existing 215-path distribution combines 59 start slots and has maximum fan-in 6. Both complete graphs, ordered edges, controls, labels, and successor references are pinned; the C# test asserts these distinct fan-in values. Windows output repeated three times identically and matches Linux Rust 1.100.1 after line-ending normalization. Fixture SHA-256: `2D362BF6FD60BC0B3E3B998B5E813D0C251DEF99F4375A3DF86B8F1A7A840861`; LF-normalized generator SHA-256: `16FB3AB04682BC66676D8CA5AEE86336208A23C6BD296B054063FDCD77EAB587`. Details are in `docs/API_AUDIT_V031_GRAPH_PATH_MERGE_DISTRIBUTION.md` and the fixture generator README.

The dense and existing separated seeded distributions now run through the same fixture-backed C# differential. The focused test passes 2/2 on Windows; the full .NET 8 Release suites pass 1,713/1,713 on Windows and Linux with no failures or skips. No production implementation or upstream files changed; the API/behavior audit remains incomplete and rough parity remains near 83%.

## 0.8.0 affine irregular GraphPath collision scales — 2026-12-10

Expanded the fixed-seed irregular six-cubic GraphPath collision oracle from four to eight affine cases. Added scale `1e-6`, scale `1e6`, translation `(1e12,-1e12)`, and scale `1e3` with translation `(-1e9,1e9)`, scaling collision accuracy with geometry. Pinned Rust 0.8.0 from archive source commit `59e235e20cf1d2de919d257a9eead53f49671128` returns an empty graph at scale `1e-6`; scale `0.001` returns 16 points/22 edges, and the other six cases return 14 points/16 edges. Windows and Linux Rust output has identical row structure, topology, and labels; 18 numeric fields differ by at most `4.2840838432312e-8`. C# affine differential passes 1/1 on both hosts, and full .NET 8 Release suites pass 1,713/1,713 on both. Windows fixture SHA-256 `EF3CBB1A427BA565CB0C56F8CD20EF15A9D46E47C0C205FEFA3007628FA6C02D`; Linux fixture SHA-256 `608686538790901D85CBC6AAD78C6D1770939827D417D054846F1904D67221F1`; LF-normalized generator SHA-256 `21CCAEA4CDADCB1CD130CF2327329719433EBB153F9C10E6894E6C446AA3B8B9`. Details are in `docs/API_AUDIT_V080_GRAPH_PATH_AFFINE_SCALE.md` and the fixture README. No production or upstream source changed. Broader randomized path-pair distributions and macOS output comparison remain open; rough overall parity remains near 83%.
