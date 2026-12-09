# flo_curves 0.8.0 path fill algorithms audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` records source commit `59e235e20cf1d2de919d257a9eead53f49671128`. The archive declares `roots` 0.0.8.

`bezier/path/mod.rs` publicly exposes the `algorithms` module. `algorithms/mod.rs` re-exports all public items from `fill_convex`, `fill_concave`, and `fill_settings`. The `algorithms` module is specific to the 0.8.0 baseline; it is not part of the 0.3.1 path exports.

## Rust public API

- `RayCollision<Coord, Item>` requires `Coord: Coordinate + Coordinate2D`, exposes mutable public fields `position` and `what`, and has `new(position, what)`. It derives `Clone` only.
- `FillSettings` has private-to-crate fields and derives `Clone`, `Copy`, `PartialEq`, and `Debug`. Its public value-style setters are `with_step`, `with_fit_error`, and `with_min_gap(Option<f64>)`; `Default` is step `2.0`, fit error `0.5`, and minimum gap `Some(5.0)`.
- `trace_outline_convex<Coord, Item, RayList, RayFn>(center, &FillSettings, cast_ray) -> Vec<RayCollision<Coord, Item>>` requires `Coord: Coordinate + Coordinate2D`, `RayList: IntoIterator<Item=RayCollision<Coord, Item>>`, and `RayFn: Fn(Coord, Coord) -> RayList`.
- `flood_fill_convex<Path, Coord, Item, RayList, RayFn>(...) -> Option<Path>` has the same ray-caster bounds and requires `Path: BezierPathFactory<Point=Coord>`.
- `trace_outline_concave<Coord, Item, RayList, RayFn>(...) -> Vec<RayCollision<Coord, Option<Item>>>` uses the same coordinate and ray-caster bounds. `None` marks a self-intersection inserted while tracing; `Some(item)` retains a caller-provided ray hit.
- `flood_fill_concave<Path, Coord, Item, RayList, RayFn>(...) -> Option<Vec<Path>>` requires the same path-factory, coordinate, and ray-caster bounds as the convex fill.

The outline functions adaptively ray-cast around the center using `FillSettings.Step`. Fill functions fit the traced outline using `FitError`; the concave path also removes interior overlaps. `MinGap` controls gap joining during concave tracing. `trace_outline_convex_partial` and the concave implementation helper types/functions are private and are not missing public APIs.

## C# mapping

The public C# counterparts are `PathFillAlgorithms`, `PathConcaveFillAlgorithms`, `FillSettings`, and `RayCollision<TPoint,TItem>` in `FloCurves.V0_8_0.Bezier.Path`. C# maps `Option<double>` to `double?`; `FillSettings` is an immutable readonly record struct with `WithStep`, `WithFitError`, and `WithMinGap`. Its explicit parameterless constructor and default-value handling preserve Rust `Default` values, including `default(FillSettings)`.

`RayCollision` is a mutable value struct with `Position` and `What` properties and a matching constructor. Value copying supplies the practical `Clone + Copy` behavior for this generic data, while it does not add record-generated equality.

Both `TraceOutlineConvex` and `TraceOutlineConcave` map the Rust `Vec` to `IReadOnlyList`. The concave trace maps `Option<Item>` to `OptionalValue<TItem>`, preserving the distinction between source ray hits and inserted self-intersections. For fill results, C# offers nullable concrete-path overloads and `OptionalValue<TPath>` or `OptionalValue<IReadOnlyList<TPath>>` generic factory overloads, adapting Rust `Option<Path>` and `Option<Vec<Path>>` for value-type-capable APIs.

## Behavioral QA and audit result

The published archive contains no dedicated integration-test directory for these algorithms, so Rust source-level behavior is exercised through oracle generators compiled from the pinned source commit. C# coverage is in `PathFillConvexV080Tests`, `PathConcaveFillV080Tests`, and `PathConcaveFillIrregularV080Tests`, with source-oracle fixtures documented in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

The convex tests cover default settings and immutable updates, circle trace spacing and radius, fitted circle paths, doughnut boundaries, custom path factories, and empty optional results. A source-derived equal-distance tie regression verifies that the nearest-hit scan keeps the first callback candidate on exact distance ties, matching the pinned strict-less-than replacement; reversing the candidate order changes the selected label. Concave tests cover circle and offset-circle fills, two-loop doughnuts, sparse or unreachable ray hits, gap settings, L/U shapes, and irregular concave inputs; fixture suites compare ordered path and cubic geometry, while topology checks and `PathContour` queries verify resulting filled regions away from boundaries. The new min-gap edge oracle also pins negative, zero, NaN, positive/negative infinity, and `None` settings against Rust path counts and topology samples. These tests can be run as behavioral QA after any change to the C# fill port, with the pinned Rust generators as the reference oracle.

The concave-fit-error differential adds a distinct settings boundary for the post-trace fitter and overlap-removal pipeline. On the L-shaped input, zero error produces 95 ordered curves; one ULP below, at, and above the default 0.5 each produce 18 curves; positive infinity yields an empty path list after cleanup. The fixture compares every curve's endpoints and controls. Negative finite, NaN, and negative infinity are excluded: on this probe, Rust's `fit_curve_cubic` reaches `points[split_pos-1]` after `max_error_for_curve` leaves its split at zero because no squared error compares greater than those thresholds. C# uses the same zero-default split pattern and `FillSettings.WithFitError` does not validate; no particular panic/exception mapping is documented or claimed. These invalid concave-fill inputs remain outside this parity fixture. The generator provenance and fixture hash are recorded in the generator README.

The concave `Step` boundary differential uses an L polygon with a 40-unit edge and seed-to-boundary distance 20. Three adjacent `f64` values around `Step = 10` exercise the pinned `edge_min_len = Step * 4` comparison (`edge_length_squared >= edge_min_len_squared`) as well as the convex trace's strict adaptive-subdivision threshold. In the published archive, `fill_concave.rs` computes the four-times threshold at lines 197–198 and includes equality in `find_long_edges` at line 63; `fill_convex.rs` applies its strict `<` subdivision comparison at line 157. The Rust outputs contain one path with 13 curves below and at 10, and 12 curves immediately above; four interior/exterior `PathContour` queries agree across all settings. The C# regression compares each ordered cubic's endpoints and controls and all four classifications. This adds concave-specific coverage beyond the separate convex `FillSettings` edge oracle. Exact archive and fixture provenance are in the generator README.

No public item in the archive's `algorithms` exports is missing. The generic ray-caster contract, result multiplicity, self-intersection marker, settings defaults, custom path factories, and empty-result behavior have corresponding C# surfaces and tests. No production change was indicated by this API inventory.

Recheck this inventory against the published archive if the versioned path API changes.
