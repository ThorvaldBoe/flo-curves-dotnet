# flo_curves 0.8.0 Bézier Path Foundation API Audit

## Baseline and exports

This audit uses the published `flo_curves-0.8.0.crate` source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`). `src/bezier/path/mod.rs` publicly re-exports `path`, `to_curves`, `path_builder`, and `is_clockwise`. The scope here is the path foundation, construction/conversion, and winding helpers; bounds and higher path algorithms have separate coverage.

## Rust public surface

`BezierPath: Geo + Clone + Sized` associates `PointIter: Iterator<Item=(Point,Point,Point)>` and requires `start_point()` and `points()`. Its defaults provide generic exact/fast bounds, `to_curves<Curve: BezierCurveFactory<Point=Point>>() -> Vec<Curve>`, factory-selected `reversed`, `map_points`, and `with_offset`. `BezierPathFactory: BezierPath` requires generic-iterator `from_points` and defaults `from_path` and `from_connected_curves`. The latter uses the first curve's start point and control/end points from each curve; an empty sequence starts at `Point::origin()`.

The tuple `(Point, Vec<(Point,Point,Point)>)` implements `Geo`, `BezierPath`, and `BezierPathFactory` for `Point: Clone + Coordinate`; `SimpleBezierPath` and `SimpleBezierPath3` are aliases of the 2D and 3D tuple forms.

`BezierPathBuilder<P: BezierPath>` has `start`, `build`, `line_to`, and `curve_to` methods in the `P: BezierPathFactory` implementation. `line_to` places its controls using the source factors `0.6666` and `0.3333`; builder operations consume and return the Rust builder value. `path_to_curves<Path,Curve>` accepts any `BezierPath` and caller-selected curve factory and returns a lazy iterator. `points_are_clockwise<Point,PointIter>` requires a 2D coordinate and iterator and applies the polygon-edge sum with positive Y treated as upward; an empty iterator returns `true`. `PathWithIsClockwise` is blanket-implemented for 2D paths using each segment endpoint.

## C# mapping and adaptations

The versioned C# surface is in `FloCurves.V0_8_0.Bezier.Path`. `IBezierPath<TPoint>` exposes the path data and generic mapping, offset, and bounds operations; `IBezierPath<TSelf,TPoint>` adds `Clone`, generic curve conversion, and reversal; `IBezierPathFactory<TSelf,TPoint>` maps `from_points`, `from_path`, and built-in-curve connected construction. `BezierPath<TPoint>` and tuple-backed `TupleBezierPath<TPoint>` implement the interfaces. C# represents the Rust associated point iterator with `IEnumerable<PathSegment<TPoint>>` and makes the self type explicit to express Rust's factory-selected return types. Its simple-path names are C# wrapper types rather than Rust tuple type aliases.

`BezierPathBuilder<TPoint>` maps the fluent construction operations, including both built-in and generic `Build<TPath>`, and preserves the source `0.6666`/`0.3333` line controls. The C# builder is a mutable reference type that returns itself from `LineTo`/`CurveTo`, whereas Rust uses ownership-consuming builder methods; both produce the same path data. `BezierPathConversions.ToCurves<TPoint,TCurve>` is lazy for arbitrary `IBezierPath<TPoint>` implementations; built-in path `ToCurves` convenience methods materialize arrays, corresponding to the trait's `Vec` method. `PathFactoryOperations.FromConnectedCurves` supplies the generic curve-factory form that Rust expresses as a trait default. `PathAlgorithms.PointsAreClockwise` and `IsClockwise` map the free function and blanket trait operation. The 0.8.0 `PathDirection` enum and `ToPathDirection` are C# conveniences beyond these source items.

## Existing behavioral QA and audit result

`tests/bezier/path/path.rs`, `to_curves.rs`, and `is_clockwise.rs` at the pinned source are useful behavioral references. C# coverage includes `Path/BezierPathV080Tests` for factory defaults, empty and connected paths, curve conversion, reversal, builder control placement, mapping/offset, bounds, winding, and `Path/SimpleBezierPathV080Tests` for 2D/3D tuple-backed forms. Generic factory selection is covered with custom `RecordingPath` and custom curve implementations; `StreamingBezierPathTests` checks the lazy generic conversion path.

## Test-tree helper modules

The exact-source `tests/bezier/path/mod.rs` also declares `checks` and `permute`. The 11 active tests in `checks.rs` (0 ignored) validate the Rust test harness's private-to-the-library helpers `path_has_end_points_in_order` and `path_has_points_in_order`: closed-path endpoint/control-point comparisons with forward, reverse, rotated, offset, and differing-path cases. These helpers live under `tests/`, not the published library surface, so their self-tests are harness QA rather than C# library behavior to port. The C# suite uses its own test assertions and pinned path-order comparisons; it does not expose the Rust test helpers as production APIs.

The one active `permute.rs::permutation_matches_original` test verifies a test-only helper that rotates or reverses an eight-vertex closed polygon and compares ordered cubic controls/endpoints within `0.1`. It maps to `PathBooleanV080Tests.PathPermutationsPreserveClosedPolygonPointsInOrder`, which exercises all eight start offsets in both directions and checks closure plus controls and endpoints in cyclic forward or reversed order. This is test-harness coverage, not a library export or a new parity gap.
No missing named public path-foundation, builder, conversion, or winding operation was found in this bounded audit. The main API inventory still identifies the overall item-by-item API and behavior audit as incomplete; broader adversarial path construction and cross-platform numeric coverage remain separate work.

Recheck this inventory against the published archive source when the versioned C# path surface changes.

## Path reversal source-test crosswalk

The pinned reverse_rectangle and reverse_unclosed_rectangle fixtures use the same four-corner builder paths as Path/BezierPathV080Tests.ReversesClosedAndOpenPathsAndSwapsControlPointOrder. For the closed rectangle, both retain start (1,1) and produce ordered segment endpoints (5,1), (5,5), (1,5), (1,1). For the open rectangle, both start the reversed path at (5,1) and produce ordered endpoints (5,5), (1,5), (1,1). The C# test also covers reversed cubic control ordering; these two Rust fixtures add no uncovered behavior.