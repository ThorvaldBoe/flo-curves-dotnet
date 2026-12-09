# flo_curves 0.3.1 `geo` and Bézier core export audit

## Baseline and scope

This inventory uses the exact upstream `0.3.1` tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (`Cargo.toml` version `0.3.1`; `roots = "0.0.6"`). It cross-checks `src/lib.rs`, `src/geo/{mod.rs,geo.rs,coordinate.rs,bounding_box.rs}`, `src/line/{mod.rs,line.rs}`, `src/bezier/{mod.rs,curve.rs}`, and `src/bezier/path/{mod.rs,path.rs,path_builder.rs,to_curves.rs,is_clockwise.rs}` against the public C# V0_3_1 surface. Algorithm internals, path arithmetic, fill, and graph-specific APIs are excluded; their focused audits remain the detailed references.

## Export path

| Rust export declaration | Public names in this audit | C# location and disposition |
| --- | --- | --- |
| `lib.rs: pub mod geo; pub use geo::*;` | `Geo`, `Coordinate`, `Coordinate2D`, `Coordinate3D`, `Coord2`, `BoundingBox`, `Bounds` | `FloCurves.Geometry` contains the corresponding interfaces/types; the version-specific `Bounds<TPoint>` is in `FloCurves.V0_3_1.Geometry`. Rust root re-exports are crate paths, while C# uses namespaces. |
| `lib.rs: pub mod line; pub use line::Line;` | `Line` at crate root; `line` module also re-exports all public items from `line`, `to_curve`, `coefficients`, `intersection`, and `geo` | `FloCurves.V0_3_1.Line` holds the versioned contract and operations; general geometry contracts live in `FloCurves.Geometry`. C# does not create a crate-root alias. |
| `lib.rs: pub mod bezier; pub use bezier::{BezierCurve, BezierCurveFactory};` | `bezier` module re-exports curve, section, basis, subdivision, derivative, tangent, normal, bounds, deform, fitting, offset, search, solve, overlap, intersection, and characteristics items, plus `geo`; `path` is a public nested module | C# groups versioned members in `FloCurves.V0_3_1.Bezier` and `.Bezier.Path`. This audit inventories only the core curve and path contracts named below; other re-exports have separate audits. |
| `bezier::path` | Re-exports path, conversion, point, bounds, intersection, builder, graph path, clockwise and arithmetic items. `algorithms` is a public nested module, not glob-re-exported into `path` | C# uses `.Bezier.Path` and static operation classes. Placement under a nested namespace is an intentional language mapping. |

## Symbol-by-symbol contract mapping

### Geometry and coordinates

| Rust symbol/signature and constraints | C# counterpart | Result; coverage or rationale |
| --- | --- | --- |
| `Geo { type Point: Coordinate; }` | `IGeo<TPoint> where TPoint : struct, ICoordinate<TPoint>` | Matching associated-point relationship. C# expresses the associated type as an explicit generic parameter and requires value-type points to model Rust `Copy`. Covered through generic coordinate, line, curve, path, and bounds tests. |
| `Coordinate: Sized + Copy + Add<Self,Output=Self> + Sub<Self,Output=Self> + Mul<f64,Output=Self> + PartialEq` | `ICoordinate<TSelf>` with `struct`, self-typed arithmetic operator, and equality constraints | Matching constraints through static .NET operator interfaces and value type. Rust `Debug` is not a `Coordinate` bound. `nuint` is used for the Rust `usize` component count/index; an `int` overload is a C# convenience. |
| `Coordinate::from_components(&[f64]) -> Self` | `ICoordinate<TSelf>.FromComponents(ReadOnlySpan<double>)` | Intentional input-container mapping; generic coordinate coverage includes custom dimensions. |
| `Coordinate::origin() -> Self` | `ICoordinate<TSelf>.Origin` | Matching static member, property-shaped in C#. |
| `Coordinate::len() -> usize`; `get(&self, usize) -> f64` | `ComponentCount: nuint`; `GetComponent(nuint)` | Matching count and component access; C# adds checked `int` indexing. |
| `Coordinate::from_biggest_components(Self,Self) -> Self`; `from_smallest_components(Self,Self) -> Self` | Matching static methods on `ICoordinate<TSelf>` | Matching componentwise construction. Pinned NaN/tie behavior is recorded by `API_AUDIT_V031_COORDINATES.md` and `CoordinateEdgeOracleV031Tests`. |
| `Coordinate::distance_to(&Self) -> f64` default; `dot(&Self) -> f64` default; `magnitude(&Self) -> f64` default | `DistanceTo`, `Dot`, `Magnitude` default interface methods and `CoordinateOperations` extensions | Matching generic formulas. `Coord2` overrides dot and distance in both implementations. Covered by `CoordinateTests`, `CoordinateDimensionsV031Tests`, and `GenericCoordinateOracleV031Tests`. |
| `Coordinate::to_unit_vector(&self) -> Self` default | `CoordinateOperations.ToUnitVector<TCoordinate>` | Matching extension-method adaptation; returns origin for zero magnitude. Covered by coordinate tests. |
| `Coordinate::is_nan(&self) -> bool` default | `CoordinateOperations.IsNaN<TCoordinate>` | Matching extension; scans every declared component. Covered by coordinate edge oracle tests. |
| `Coordinate::round(self, accuracy: f64) -> Self` default | `CoordinateOperations.Round<TCoordinate>` | Matching extension; floating-point midpoint behavior is pinned in coordinate edge oracle coverage. |
| `Coordinate::is_near_to(&self, &Self, max_distance: f64) -> bool` default | `CoordinateOperations.IsNearTo<TCoordinate>` | Matching extension and squared-distance rule; boundary/non-finite cases are covered by coordinate edge oracle tests. |
| `Coordinate::smooth(points: &[Self], weights: &[f64]) -> Vec<Self>` static default | `CoordinateOperations.Smooth<TCoordinate>(IReadOnlyList<TCoordinate>, IReadOnlyList<double>)` | Intentional collection/extension mapping. The source endpoint-repeat behavior and edge cases are covered by `CoordinateEdgeOracleV031Tests`. Empty inputs are a source edge limitation, not a separately named missing API. |
| `Coordinate2D { x(&self), y(&self), coords(&self) -> (f64,f64) }`, with `coords` default | `ICoordinate2D<TSelf>` plus `Coords()` default/extension | Matching accessor-only contract, deliberately independent of coordinate algebra. Covered by `CoordinateDimensionTraitTests`. |
| `Coordinate3D { x(&self), y(&self), z(&self) }` | `ICoordinate3D<TSelf>` | Matching accessor-only contract. The exact Rust tag exports the trait but defines no concrete 3D coordinate. C# `Supplemental.V0_3_1.Geometry.Coord3` is an additional convenience, not a claimed Rust export. |
| `Coord2(f64,f64)` public tuple fields; derives `Copy, Clone, PartialEq, Debug`; implements `Coordinate + Coordinate2D` | Shared `FloCurves.Coord2` record struct implementing `IVectorCoordinate2D<Coord2>` | Intentional representation mapping: mutable `X`/`Y` properties and record equality/deconstruction/hash/formatting are .NET conveniences. Component equality matches Rust `PartialEq`; `Item1`/`Item2` and `FromCoordinate` are conveniences. Covered by coordinate tests and coordinate API audit. |
| `Coordinate for f64` | No C# implementation on primitive `double`; `ScalarCoordinate1` internally and supplemental `Coord1` publicly | Intentional language limitation: C# cannot retrofit the interface onto `double`; generic C# geometry uses a coordinate wrapper. `Coord1` is not part of the 0.3.1 Rust named API. |

### Bounding-box support used by curve and path defaults

| Rust symbol/signature and constraints | C# counterpart | Result; coverage or rationale |
| --- | --- | --- |
| `BoundingBox: Geo + Sized`; required `from_min_max(Point,Point)`, `min(&self)`, `max(&self)` | `IBoundingBox<TSelf,TPoint> : IGeo<TPoint>` with `FromMinMax`, `Min`, `Max` | Matching contract via explicit self and point type parameters. |
| Default `bounds_for_points<IntoIterator<Item=Point>>(points) -> Self`; `empty() -> Self` | `FromPoints(IEnumerable<TPoint>)`, static `Empty` | Matching iterator/static-property mapping. Empty points become origin/origin. |
| Defaults `is_empty(&self)`, `union_bounds(self,Self) -> Self`, `overlaps(&self,&Self) -> bool` | `IsEmpty`, `UnionBounds`, `Overlaps` default interface methods | Matching public behavior, including inclusive touching bounds. Covered by generic/path bounds tests; details are in the focused path-bounds audits. |
| `Bounds<Point: Coordinate>(Point,Point)` derives `Clone, Copy, PartialEq`; `Geo` and `BoundingBox` implementations | `V0_3_1.Geometry.Bounds<TPoint>` readonly struct implementing `IBoundingBox` and value equality | Matching value representation; C# adds standard .NET equality/hash/operators. |
| `(Point,Point): BoundingBox` when `Point: Coordinate` | `V0_3_1.Geometry.TupleBounds<TPoint>` | Intentional adapter because a .NET tuple cannot implement a self-typed static interface. It preserves stored tuple order and computes componentwise `Min`/`Max`. |

### Lines

| Rust symbol/signature and constraints | C# counterpart | Result; coverage or rationale |
| --- | --- | --- |
| `Line: Geo`; required `from_points(Point,Point) -> Self`, `points(&self) -> (Point,Point)` | `ILine<TSelf,TPoint> : IGeo<TPoint>` with static `FromPoints` and `Points` | Matching self-typed interface mapping. Rust point type is associated through `Geo`; C# passes it explicitly. |
| Default `Line::point_at_pos(f64) -> Point`; `pos_for_point(&Point) -> f64` | `ILine.PointAtPos(double)`; `PosForPoint(TPoint)` | Matching default methods, including first component with `abs(delta)>1e-6` and zero fallback. Covered by `GenericLineApiParityTests` and `LineV031Tests`. |
| `Line2D { type Point: Coordinate + Coordinate2D; coefficients(&self), distance_to(&Point), which_side(&Point)->i8 }` | `Line2DExtensions` on `ILine<TSelf,TPoint>` with `TPoint : IVectorCoordinate2D<TPoint>` | Intentional trait-to-extension mapping. The source trait is blanket-implemented for qualifying lines; there is no missing C# named `ILine2D`. C# uses `sbyte` for `i8`. Covered by generic and tuple-line tests. |
| `(Point,Point): Geo + Line` when `Point: Coordinate + Clone` | `TupleLine<TPoint>` plus tuple overloads/extensions | Intentional adapter for Rust's direct tuple trait implementation. C# wrapper/record ergonomics are extra. Covered by `TupleLineV031Tests`. |
| Public line coefficient/intersection/clipping/conversion functions re-exported by `line` module | `LineOperations`, `Line2DExtensions`, and caller-selected generic conversion methods | All named line operations are inventoried in `API_AUDIT_V031_LINE_API.md`; no second detailed inventory is duplicated here. |

### Bézier curves

| Rust symbol/signature and constraints | C# counterpart | Result; coverage or rationale |
| --- | --- | --- |
| `BezierCurve: Geo + Clone + Sized`; required `start_point(&self)`, `end_point(&self)`, `control_points(&self)` | `IBezierCurve<TSelf,TPoint> : IGeo<TPoint>`; `Clone()`, `StartPoint`, `EndPoint`, `ControlPoints` | Matching contract. C# carries the Rust `Self` type as `TSelf` and models clone explicitly. |
| Defaults `reverse<Out: BezierCurveFactory<Point=Self::Point>>(self) -> Out`; `subdivide<Out>(...,t)->(Out,Out)` | Generic `Reverse<TCurve>()` and `Subdivide<TCurve>(double)` constrained to `IBezierCurveFactory<TCurve,TPoint>` | Matching factory-selection behavior. |
| Defaults `point_at_pos(f64)->Point`; `t_for_point(&Point)->Option<f64>` | `PointAtPos(double)`; nullable `TForPoint(TPoint)` | Matching mapping; the nullable result represents `Option`. Core solver behavior is detailed in the curve-core audit. |
| Defaults `bounding_box<B: BoundingBox<Point=Point>>() -> B`; `fast_bounding_box<B>() -> B` | Generic `BoundingBox<TBounds>()`, `FastBoundingBox<TBounds>()` constrained to `IBoundingBox<TBounds,TPoint>` | Matching output-factory contract. |
| Default `search_with_bounds<MatchFn: Fn(Point,Point)->bool>(&self,max_error,match_fn)->Vec<f64>`; `find_extremities()->Vec<f64>` | `SearchWithBounds(double, Func<TPoint,TPoint,bool>)`; `FindExtremities()->IReadOnlyList<double>` | Matching delegate and collection mappings. |
| Default `estimate_length(max_t:f64)->f64`; `section<'a>(&'a self,...)->CurveSection<'a,Self>` | `EstimateLength(double)`; `Section(double,double)->CurveSection<TSelf,TPoint>` | Matching operations. C# stores the curve self-type instead of Rust's borrow lifetime. |
| `BezierCurveFactory: BezierCurve`; required `from_points`; defaults `from_curve<Source: BezierCurve<Point=Self::Point>>(&Source)` and `fit_from_points(&[Point],max_error)->Option<Vec<Self>>` | `IBezierCurveFactory<TSelf,TPoint>`; static `FromPoints`, `FromCurve<TSource>`, `FitFromPoints` | Matching source/output point constraints; nullable list maps `Option<Vec<_>>`. |
| `BezierCurve2D: BezierCurve`; `characteristics()`, `features(accuracy)`; blanket for `Point: Coordinate + Coordinate2D` | `Curve2DExtensions.Characteristics/Features` for self-typed curves with `IVectorCoordinate2D<TPoint>` | Intentional blanket-trait-to-extension mapping. No `TangentAtPos` or nearest-point member is part of the pinned trait. Curve-core and characteristics audits provide detailed coverage. |
| `Curve<Coord: Coordinate>` public fields `start_point`, `end_point`, `control_points`; derives `Clone, Copy, Debug, PartialEq`; implements `Geo`, factory, and curve traits | `V0_3_1.Bezier.Curve<TPoint>` struct with settable properties and same generic factory/curve interfaces | Matching stored data and operational API; C# supplies `IEquatable`, `==`, `!=`, hash, and `Clone` conveniences. Rust does not implement `Default`; C# `default(Curve<TPoint>)` is a zero-initialized struct. Debug formatting has no direct interface equivalent. Covered by `BezierV031Tests`. |

### Paths

| Rust symbol/signature and constraints | C# counterpart | Result; coverage or rationale |
| --- | --- | --- |
| `BezierPath: Geo + Clone + Sized`; associated `PointIter: Iterator<Item=(Point,Point,Point)>`; required `start_point`, `points` | `IBezierPath<TPoint>` (`StartPoint`, `GetSegments`) plus self-typed `IBezierPath<TSelf,TPoint>` (`Clone`) | Matching iterator/clone contract through split interfaces. C# exposes `IEnumerable<PathSegment<TPoint>>`; `Segments` is a materialized convenience property. |
| Defaults `bounding_box<B: BoundingBox<Point=Point>>()`, `fast_bounding_box<B>()` | Matching generic methods on `IBezierPath<TPoint>` and concrete path classes | Matching caller-selected bounds factory contract. |
| Default `to_curves<C: BezierCurveFactory<Point=Point>>()->Vec<C>` | `ToCurves<TCurve>() where TCurve : IBezierCurveFactory<TCurve,TPoint>` | Matching output-factory choice; C# arrays replace `Vec`. `BezierPathConversions.ToCurves` is the lazy iterator counterpart. |
| Default `reversed<P: BezierPathFactory<Point=Point>>()->P` | `Reversed<TPath>() where TPath : IBezierPathFactory<TPath,TPoint>` | Matching generic output selection and pinned 0.3.1 start-point behavior. |
| `BezierPathFactory: BezierPath`; `from_points<IntoIterator<Item=(Point,Point,Point)>>`; default `from_path<Source: BezierPath<Point=Point>>(&Source)` | `IBezierPathFactory<TSelf,TPoint>` with static `FromPoints(IEnumerable<PathSegment<TPoint>>)` and `FromPath(IBezierPath<TPoint>)` | Matching factory contract. Tuple segment alias is represented by `PathSegment<TPoint>`. |
| `(Point,Vec<(Point,Point,Point)>): Geo + BezierPath + BezierPathFactory` when `Point: Clone + Coordinate`; `SimpleBezierPath` alias specializes `Coord2` | `TupleBezierPath<TPoint>` adapter and `SimpleBezierPath` C# convenience type | Intentional wrapper because tuples cannot implement the self-typed static factory interfaces; C# also provides immutable `BezierPath<TPoint>`. The Rust alias has no distinct nominal type. Covered by `TupleBezierPathV031Tests` and `BezierPathV031Tests`. |
| `BezierPathBuilder<P: BezierPath>`; `start`, factory-only `build`, chainable `line_to(Point)`, `curve_to((Point,Point),Point)` | `BezierPathBuilder<TPoint>.Start`, `Build<TPath>()`, `LineTo`, `CurveTo` | C# moves the Rust path type parameter from builder type to the generic `Build<TPath>()` call; default `Build()` is convenience. The source line control factors (`0.6666`, `0.3333`) match. |
| `path_to_curves<Path: BezierPath, Curve: BezierCurveFactory<Point=Path::Point>>(&Path)->impl Iterator<Item=Curve>` | `BezierPathConversions.ToCurves<TPoint,TCurve>(IBezierPath<TPoint>)->IEnumerable<TCurve>` | Matching lazy conversion and factory bounds. |
| `points_are_clockwise<Point: Coordinate + Coordinate2D, Iter: Iterator<Item=Point>>(Iter)->bool`; blanket `PathWithIsClockwise` for matching point bounds | `PathAlgorithms.PointsAreClockwise(IEnumerable<TPoint>)`; `IsClockwise` extension on `IBezierPath<TPoint>` | Intentional iterator/interface mapping; C# uses 2D coordinate bounds and preserves the upward-positive-Y convention and zero/empty result. |

## Findings and coverage

No missing named `geo`, line, curve-core, or path-foundation symbol or generic factory contract was found. The module exports map to the versioned C# namespaces and extension/helper classes. The observed extras are deliberate .NET adaptations: explicit self-type parameters, value-type constraints for `Copy`, extension classes for blanket traits, wrappers for Rust tuple implementations, lazy `IEnumerable` in place of `impl Iterator`, `PathSegment` in place of anonymous triples, and ordinary .NET equality/record conveniences.

The audit relies on the focused evidence already maintained in `API_AUDIT_V031_COORDINATES.md`, `API_AUDIT_V031_LINE_API.md`, `API_AUDIT_V031_CURVE_CORE.md`, and `API_AUDIT_V031_PATH_FOUNDATION.md`. Corresponding test groups include `CoordinateTests`, `CoordinateDimensionsV031Tests`, `CoordinateDimensionTraitTests`, `CoordinateEdgeOracleV031Tests`, `GenericCoordinateOracleV031Tests`, `LineV031Tests`, `TupleLineV031Tests`, `GenericLineApiParityTests`, `BezierV031Tests`, `CurveSectionV031Tests`, `Path/BezierPathV031Tests`, and `TupleBezierPathV031Tests`. This is a source/API inventory, not a new behavior oracle or a claim of exhaustive testing for arbitrary third-party trait implementations.
