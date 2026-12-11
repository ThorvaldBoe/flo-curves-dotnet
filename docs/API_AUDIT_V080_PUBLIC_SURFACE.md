# flo_curves 0.8.0 public surface audit index

## Baseline and method

This inventory uses the published `flo_curves` 0.8.0 crate archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the manifest pins `roots` 0.0.8. The archive source, its public `mod`/`pub use` declarations, and declarations with effective public visibility were checked against the versioned C# namespace and existing focused audits. The archive excludes the crate's external `tests/` directory; active source-test evidence is identified by the existing source-commit-based audit notes and fixtures.

This is an aggregate index, not a duplicate transcription of all method tables. Each linked focused audit records the signatures, generic bounds, C# mapping, and relevant test evidence for its listed source family. The rows below account for all modules publicly reachable from `lib.rs` and `bezier/mod.rs`; private implementation modules are identified separately.

## Crate exports

| Rust export route and source surface | C# public counterpart | Signature inventory |
| --- | --- | --- |
| `lib.rs`: public modules `geo`, `line`, `bezier`, `arc`, `debug`; root re-exports `geo::*`, `BezierCurve`, `BezierCurveFactory`, and `Line` | Versioned namespaces `FloCurves.V0_8_0.Geometry`, `.Line`, `.Bezier`, `.Arc`, and `.Debug` | The C# port uses versioned namespaces rather than a Rust-style crate-root import. `geo`, line, and Bézier core traits are itemized in [the geo/core export audit](API_AUDIT_V080_GEO_BEZIER_CORE_EXPORTS.md). |
| `geo`: `geo`, `coordinate`, `coord2`, `coord3`, `coordinate_ext`, `bounding_box`, `has_bounds`, `space1`, and `sweep` exports | `Geometry` coordinate, bounds, `IGeo`, `IHasBoundingBox`, `Space1D`, and `SweepOperations` types | [Geo/core exports](API_AUDIT_V080_GEO_BEZIER_CORE_EXPORTS.md), [coordinate extensions](API_AUDIT_V080_COORDINATE_EXT.md), and [Space1D](API_AUDIT_V080_SPACE1D.md). |
| `line`: line traits/types, coefficient helpers, line conversion, and line/ray intersections | `ILine`, `Line`, `TupleLine`, `Line2DExtensions`, and `LineOperations` | [Line and ray audit](API_AUDIT_V080_LINE_RAY.md); geo/core export mapping also records the `Line` root re-export. |
| `arc`: `Circle` and `CircularArc` from `circle.rs` | `Arc.Circle<TPoint>` and its arc conversion methods | [Arc audit](API_AUDIT_V080_ARC.md). |
| `debug`: path Rust-definition and GraphPath SVG formatters | `Debug.BezierDebugUtilities` | [Debug audit](API_AUDIT_V080_DEBUG.md). |

## Bézier exports

`bezier/mod.rs` re-exports the public items of `curve`, `section`, `basis`, `subdivide`, `derivative`, `tangent`, `normal`, `bounds`, `deform`, `fit`, the four offset modules, `search`, `solve`, `overlaps`, `intersection`, `characteristics`, `length`, `walk`, `distort`, and `nearest_point`. It exposes `path`, `vectorize`, `rasterize`, and `roots` as public submodules. The C# versioned `Bezier` namespace maps these surfaces as follows:

| Rust source family | C# counterpart and signature inventory |
| --- | --- |
| `curve`, `section`, `bounds`, `search`, `basis`, `subdivide`, `derivative`, `tangent`, `normal`, `characteristics`, `length`, `solve`, `nearest_point`, `roots` | `IBezierCurve`, `IBezierCurveFactory`, `Curve<TPoint>`, `CurveSection`, and `BezierAlgorithms`; see [core](API_AUDIT_V080_CURVE_CORE.md), [basis](API_AUDIT_V080_BASIS.md), [subdivision](API_AUDIT_V080_SUBDIVISION.md), [characteristics](API_AUDIT_V080_CURVE_CHARACTERISTICS.md), [roots](API_AUDIT_V080_BEZIER_ROOTS.md), [nearest point](API_AUDIT_V080_NEAREST_POINT.md), and [versioned length](API_AUDIT_CURVE_LENGTH_VERSIONED.md). |
| `fit` | `CurveFitting`, fitting result/factory methods | [Curve fitting audit](API_AUDIT_V080_CURVE_FITTING.md). |
| `deform`, `walk`, `distort` | `CurveDeformation`, `CurveWalking`, and `CurveDistortion` direct and generic operations | [Offset and deformation](API_AUDIT_V080_OFFSET.md) and [walking/distortion](API_AUDIT_V080_CURVE_WALKING_DISTORTION.md). |
| `overlaps`, `intersection::{curve_line,curve_curve_clip,self_intersection}` | `BezierAlgorithms` overlap, line/ray, curve-clip, and self-intersection operations | [Overlap audit](API_AUDIT_V080_OVERLAPS.md), [line/ray audit](API_AUDIT_V080_LINE_RAY.md), [core source-test map](API_AUDIT_V080_CURVE_CORE.md), and the curve-clipping evidence in [API differences](API_DIFFERENCES.md#generic-fatline-curve-inputs-and-factories). `intersection::fat_line` is a private module and is not re-exported; the C# `FatLine` adapters are supplemental and are explicitly outside the baseline API. |
| `offset`, `offset_scaling`, `offset_lms`, `offset_subdivision_lms` | `CurveOffset` built-in and generic curve-factory overloads; `SubdivisionOffsetOptions` | Exact public signatures and the generic call-shape regression are listed below. `CurveOffsetApiV080Tests.GenericOffsetOverloadReturnsTheCallerSelectedCurveFactoryType` covers the caller-selected factory shape; behavior fixtures and stress tests are in the generator README's offset sections and `CurveOffset*V080Tests`. |
| `path::{path,to_curves,point,bounds,intersection,path_builder,graph_path,is_clockwise,arithmetic,stroke,algorithms}` | `Bezier.Path` path types, algorithms, `GraphPath`, fill/stroke operations | [Path foundation](API_AUDIT_V080_PATH_FOUNDATION.md), [bounds](API_AUDIT_V080_PATH_BOUNDS.md), [intersection](API_AUDIT_V080_PATH_INTERSECTION.md), [fill](API_AUDIT_V080_PATH_FILL.md), [stroke](API_AUDIT_V080_PATH_STROKING.md), [GraphPath core](API_AUDIT_V080_GRAPH_PATH_CORE.md), [ray collisions](API_AUDIT_V080_GRAPH_RAY_COLLISIONS.md), and [GraphPath arithmetic](API_AUDIT_V080_GRAPH_PATH_ARITHMETIC.md). `PathContour` and its point queries are covered by [the contour audit](API_AUDIT_V080_PATH_CONTOUR.md). |
| `vectorize` | `Bezier.Vectorize` contours, distance fields, brushes, tracing, and scanline iteration | [Vectorize audit](API_AUDIT_V080_VECTORIZE.md). |
| `rasterize` | `Bezier.Rasterize` contours, distance fields, and raster adapters | [Rasterization audit](API_AUDIT_V080_RASTERIZATION.md). |

## Previously unitemized public offset signatures

The offset family was implemented and behavior-tested but had no dedicated 0.8.0 API signature table. In the archive, `bezier/mod.rs` re-exports these functions directly from `offset.rs`, `offset_scaling.rs`, `offset_lms.rs`, and `offset_subdivision_lms.rs`:

| Rust public declaration and bounds | C# counterpart | Mapping |
| --- | --- | --- |
| `offset<Curve>(&Curve, initial_offset: f64, final_offset: f64) -> Vec<Curve>`; `Curve: BezierCurveFactory + NormalCurve`, `Curve::Point: Normalize + Coordinate2D` | `CurveOffset.Offset<TPoint>(Curve<TPoint>, double, double)` and `Offset<TCurve,TPoint>(TCurve, double, double)` | Direct and caller-selected curve-factory forms. The convenience function is the LMS sampler with linearly interpolated normal offset, zero tangent offset, 32 subdivisions, and max error 0.1. |
| `offset_scaling<Curve>(&Curve, initial_offset: f64, final_offset: f64) -> Vec<Curve>`; same curve/point bounds | `CurveOffset.OffsetScaling<TPoint>` and `OffsetScaling<TCurve,TPoint>` | Direct and generic factory forms; the generic C# form retains the Rust `Curve` output type. |
| `offset_lms_sampling<Curve, NormalOffsetFn, TangentOffsetFn>(&Curve, NormalOffsetFn, TangentOffsetFn, subdivisions: u32, max_error: f64) -> Option<Vec<Curve>>`; `Curve: BezierCurveFactory + NormalCurve`, `Curve::Point: Normalize + Coordinate2D`, both callbacks `Fn(f64)->f64` | `CurveOffset.OffsetLmsSampling` direct and generic overloads with `Func<double,double>` callbacks, `uint`, and nullable result | `Option<Vec<_>>` maps to nullable `IReadOnlyList<_>`; `u32` maps to `uint`. |
| `SubdivisionOffsetOptions: Copy + Clone + Default`; private fields, defaults `(initial_subdivisions=3, min_distance=0.1, max_distance=30.0, max_error=1.0)`; consuming builders `with_initial_subdivisions(usize)`, `with_min_distance(f64)`, `with_max_distance(f64)`, `with_max_error(f64)` | `SubdivisionOffsetOptions` readonly value type, constructor/default value, and `WithInitialSubdivisions(nuint)`, `WithMinDistance(double)`, `WithMaxDistance(double)`, `WithMaxError(double)` | Private Rust fields remain non-public in C#. `usize` maps to `nuint`; value copying represents `Copy`/`Clone`; builder calls return the new options value. |
| `offset_lms_subdivisions<Curve, NormalOffsetFn, TangentOffsetFn>(&Curve, NormalOffsetFn, TangentOffsetFn, &SubdivisionOffsetOptions) -> Option<Vec<Curve>>`; same curve/point/callback bounds | `CurveOffset.OffsetLmsSubdivisions` direct and generic overloads | Matching optional result and caller-selected curve factory; the options reference becomes a value parameter. |

## Curve intersection export signatures

The active `intersection` module re-exports these public functions from three private implementation files. `fat_line.rs` is explicitly omitted from `intersection/mod.rs` re-exports, as noted above.

| Rust public declaration and bounds | C# counterpart | Mapping |
| --- | --- | --- |
| `curve_intersects_ray<C: BezierCurve, L: Line<Point=C::Point>>(&C, &L) -> SmallVec<[(f64, f64, C::Point); 4]>` | `BezierAlgorithms.CurveIntersectsRay` direct and generic overloads | Ordered `(curve_t, ray_t, position)` hits; C# exposes a read-only list. |
| `curve_intersects_line<C: BezierCurve, L: Line<Point=C::Point>>(&C, &L) -> SmallVec<[(f64, f64, C::Point); 4]>` | `BezierAlgorithms.CurveIntersectsLine` direct and generic overloads | Same hit tuple shape, with the finite line's parameter range applied. |
| `curve_intersects_curve_clip<'a, C: BezierCurve>(&'a C, &'a C, accuracy: f64) -> SmallVec<[(f64, f64); 8]>` | `BezierAlgorithms.CurveIntersectsCurveClip` direct and generic overloads | Rust uses the same concrete curve type for both arguments; the C# generic overload permits two self-typed curve implementations sharing `TPoint`. Each result retains the two curve parameters. |
| `find_self_intersection_point<C: BezierCurve>(&C, accuracy: f64) -> Option<(f64, f64)>` | `BezierAlgorithms.FindSelfIntersectionPoint` direct and generic overloads | Matching optional parameter pair; C# maps `Option` to nullable value tuple. |

Existing offset tests cover all four functions, options defaults/builders, exceptional values, transformed scales, and custom-coordinate normal dispatch. The generic `Offset<TCurve,TPoint>` overload itself had no direct call-shape regression. `CurveOffsetApiV080Tests.GenericOffsetOverloadReturnsTheCallerSelectedCurveFactoryType` now calls it with a custom factory curve and compares complete ordered output geometry to the built-in curve result. The focused test passes 1/1. Curve line/ray, curve-curve clipping, and self-intersection behavior are covered by the source-derived curve intersection tests referenced above. This audit found no missing public Rust symbol or confirmed production behavior mismatch.

## Findings

Every public export route in the pinned archive maps to a C# versioned public surface or is explicitly documented as a supplemental/private adaptation. The only missing baseline-level exposure observed was none: in particular `FatLine` is not a public Rust export, while `CurveOffset` contains all four public functions and their output-factory call shapes. One generic offset call shape was not directly tested and is now covered. No production change was warranted.
