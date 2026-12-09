# flo_curves 0.3.1 Bézier path foundation audit

This audit compares the exact `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888` with `FloCurves.V0_3_1.Bezier.Path`. Scope is limited to `src/bezier/path/{path.rs,path_builder.rs,to_curves.rs,is_clockwise.rs}`, their `path` module re-exports, and the corresponding upstream tests.

## Public source surface

- `BezierPath: Geo + Clone + Sized` has associated `PointIter: Iterator<Item=(Point,Point,Point)>`; methods `start_point`, `points`, `bounding_box<Bounds: BoundingBox<Point=Self::Point>>`, `fast_bounding_box`, `to_curves<Curve: BezierCurveFactory<Point=Self::Point>> -> Vec<Curve>`, and `reversed<POut: BezierPathFactory<Point=Self::Point>>() -> POut`.
- `BezierPathFactory: BezierPath` provides `from_points<FromIter: IntoIterator<Item=(Point,Point,Point)>>` and default `from_path<FromPath: BezierPath<Point=Self::Point>>`. `(Point, Vec<(Point,Point,Point)>)` implements the path and factory traits when `Point: Clone + Coordinate`; `SimpleBezierPath` aliases that tuple with `Coord2`.
- `BezierPathBuilder<P: BezierPath>` exposes `start`; for `P: BezierPathFactory`, it provides `build`, chainable `line_to` and `curve_to`. `line_to` makes cubic controls using the source factors `0.6666` and `0.3333` along the destination-minus-previous vector.
- `path_to_curves<Path: BezierPath, Curve: BezierCurveFactory<Point=Path::Point>>(&Path)` returns a lazy iterator and constructs each curve through `Curve::from_points`.
- `points_are_clockwise<Point: Coordinate + Coordinate2D, PointIter: Iterator<Item=Point>>` and blanket trait `PathWithIsClockwise` expose orientation. The sum is `(end.x-start.x)*(end.y+start.y)`; a nonnegative sum, including zero for an empty sequence, is clockwise. Coordinates use the source's positive-Y-up convention.

`path/mod.rs` publicly re-exports these items along with other path modules. The source tests in `tests/bezier/path/{path.rs,to_curves.rs,is_clockwise.rs}` cover reversal, connected/empty conversion, and rectangle orientation.

## C# mapping and language shape

`IBezierPath<TPoint>` represents the source path operations and permits lazy `GetSegments()`; `IBezierPath<TSelf,TPoint>` adds the self-typed clone and factory-result operations. `IBezierPathFactory<TSelf,TPoint>` maps `BezierPathFactory`, with static `FromPoints` and default `FromPath`. The concrete immutable `BezierPath<TPoint>` and `PathSegment<TPoint>` map the source tuple path/segment representation; the segment is a readonly record struct, so C# additionally supplies value equality, hashing and deconstruction. `TupleBezierPath<TPoint>` adapts the mutable Rust tuple path, with `TupleBezierPath<Coord2>` corresponding to the `SimpleBezierPath` alias; C# has no separate alias type.

`BezierPathBuilder<TPoint>` separates the Rust builder's path type parameter into the `Build<TPath>()` factory method; `Build()` is a convenience for the built-in path. `BezierPathConversions.ToCurves<TPoint,TCurve>` is the direct lazy counterpart of `path_to_curves`; concrete and self-typed path methods materialize arrays, matching Rust `BezierPath::to_curves -> Vec`. C# adds the path and `TCurve` type parameters explicitly and constrains the latter to `IBezierCurveFactory<TCurve,TPoint>`.

Rust's `Clone` bounds map to the C# self-typed `Clone()` contract where later operations need a cloned path. Rust `Copy` is represented by value-type point constraints and normal struct copying; C# record/value equality and default struct construction are language-level behaviors beyond Rust's stated derives. Rust `Geo`/associated-type bounds are encoded with generic point constraints and interfaces.

The exact 0.3.1 reversal behavior is retained: the original start point is preserved even for an open path, while segments reverse order and swap controls. The later 0.8.0 endpoint behavior is outside this baseline. The builder's numeric control factors and orientation sum/sign convention also match the tag.

## Coverage and findings

Existing `BezierPathV031Tests`, `TupleBezierPathV031Tests`, and `StreamingBezierPathTests` cover concrete and tuple paths, caller-selected path factories, reversal, bounds, builder output, orientation, empty paths, and lazy custom segment sources. The focused regression in `BezierPathV031Tests` additionally checks that the direct conversion selects a custom curve factory and does not enumerate a custom path until the returned iterator is consumed; it verifies connected curve endpoints.

The active exact-tag source assertions map to the C# tests as follows:

| Rust source test | Assertion scope | C# coverage |
| --- | --- | --- |
| `tests/bezier/path/path.rs::reverse_rectangle` | Reverse a closed rectangle, preserve its start point, and check the four reversed segment endpoints in order. | `BezierPathV031Tests.ReversesClosedAndOpenPathsAndSwapsControlPointOrder` covers the closed rectangle and adds open-path and control-swap cases. |
| `tests/bezier/path/to_curves.rs::convert_path_to_bezier_curves` | Convert two cubic segments and assert both complete curves, including continuity between the first end and second start. | `BezierPathV031Tests.ConvertsPathSegmentsToConnectedCurvesAndEmptyPathToNoCurves` checks the same connected endpoints and all controls; `GenericPathToCurvesUsesRequestedFactoryAndIsLazy` adds selected-factory and lazy-enumeration coverage. |
| `tests/bezier/path/to_curves.rs::no_points_means_no_curve` | An empty tuple path converts to zero curves. | `BezierPathV031Tests.ConvertsPathSegmentsToConnectedCurvesAndEmptyPathToNoCurves`. |
| `tests/bezier/path/is_clockwise.rs::rectangle_is_clockwise` | A rectangle built with a repeated starting vertex is clockwise under the positive-Y-up convention. | `BezierPathV031Tests.MatchesPinnedClockwiseAndAnticlockwiseRectangleFixtures` uses the same duplicate starting vertex. |
| `tests/bezier/path/is_clockwise.rs::rectangle_is_anticlockwise` | Reversing rectangle traversal changes the classification to anticlockwise. | `BezierPathV031Tests.MatchesPinnedClockwiseAndAnticlockwiseRectangleFixtures`. |

The pinned test tree has no standalone `path_builder.rs` test file. The builder is used by the reversal and orientation source tests; C# additionally checks its line-control factors and explicit cubic controls in `BuilderCreatesRustCompatibleLineAndCubicSegments`. `StreamingBezierPathTests.Version031OperationsAcceptLazySegmentsWithoutAListImplementation` covers generic `FromPath` conversion to both concrete and tuple-backed paths, along with iteration, conversion, bounds, and reversal on a lazy source. This mapping found no uncovered active source assertion that requires a new regression.

No missing named API or confirmed behavior mismatch was found. No production code change was needed. Rust derives do not define extra path equality/debug behavior for the trait or builder; the C# concrete path likewise remains a class without record-generated equality, while `PathSegment<TPoint>` intentionally has record value semantics for its tuple-like source representation.
