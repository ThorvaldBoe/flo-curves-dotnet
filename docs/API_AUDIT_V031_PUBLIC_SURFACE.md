# flo_curves 0.3.1 public surface inventory

## Baseline

This inventory targets the exact upstream tag commit `fccd933942532562557be2a61a706ebc0a1f1888` (`flo_curves` 0.3.1), whose manifest depends on `roots` 0.0.6. The C# comparison is limited to `FloCurves.V0_3_1` and its explicitly named supplemental namespace. The focused audits below contain the itemized signatures and behavior details; this document maps the complete exported module surface to those audits and records the generic call-shape review.

## Export map

| Rust public export area | C# counterpart | Detailed inventory / coverage |
| --- | --- | --- |
| `geo` and root `pub use geo::*`: `Geo`, `Coordinate`, `Coordinate2D`, `Coordinate3D`, `Coord2`, `BoundingBox`, `Bounds` | Shared `FloCurves.Geometry` traits and coordinate types; versioned `V0_3_1.Geometry.Bounds<TPoint>` | [Core exports](API_AUDIT_V031_GEO_BEZIER_CORE_EXPORTS.md), [coordinates](API_AUDIT_V031_COORDINATES.md), [path bounds](API_AUDIT_V031_PATH_BOUNDS.md). Primitive `f64` is represented with a coordinate wrapper in C#. |
| `line` and root `Line`: line traits/types, coefficients, finite line/line intersection and clipping, conversion | `V0_3_1.Line` and shared geometry interfaces | [Line API](API_AUDIT_V031_LINE_API.md), [Bézier line/ray behavior](API_AUDIT_V031_BEZIER_LINE_RAY.md). Tuple-line support is an adapter for Rust's tuple trait implementation; this module has no ray-intersection export. |
| `bezier` core: curve/factory traits, concrete `Curve`, sections, basis, subdivision, derivatives, tangent/normal, bounds, search, point solving, characteristics, length | `V0_3_1.Bezier` interfaces, structs, extensions, and static operation classes | [Core exports](API_AUDIT_V031_GEO_BEZIER_CORE_EXPORTS.md), [curve core](API_AUDIT_V031_CURVE_CORE.md), [sections](API_AUDIT_V031_CURVE_SECTION.md), [characteristics](API_AUDIT_V031_CURVE_CHARACTERISTICS.md), [fitting](API_AUDIT_V031_CURVE_FITTING.md). Search, subdivision, and other directly tested helpers are mapped in the core audit and tests. |
| `deform`, `normal`, and legacy `offset` re-exports | `CurveDeformation`, `CurveGeometryExtensions`, and `CurveOffset` | [Offset/deformation audit](API_AUDIT_V031_OFFSET.md). The public generic `CurveOffset.Offset<TCurve,TPoint>` and output-factory `MovePoint<TCurveIn,TCurveOut,TPoint>` are mapped below. |
| `walk` and `distort` | `CurveWalking`, `CurveDistortion` | [Walking/distortion audit](API_AUDIT_V031_CURVE_WALKING_DISTORTION.md). |
| curve overlap and curve intersection exports | `BezierAlgorithms` overlap, curve/line intersection, and clipping methods | [Overlap audit](API_AUDIT_V031_OVERLAPS.md), [line/ray audit](API_AUDIT_V031_BEZIER_LINE_RAY.md), and [path intersection audit](API_AUDIT_V031_PATH_INTERSECTION.md). `FatLine` is an implementation helper, not a Rust public export. |
| `path` re-exports: path/factory traits, tuple path, builder/conversions, point containment, exact/fast bounds, path intersection, orientation, graph path and arithmetic | `V0_3_1.Bezier.Path` interfaces, path types, and algorithm classes | [Path foundation](API_AUDIT_V031_PATH_FOUNDATION.md), [point containment](API_AUDIT_V031_PATH_CONTAINS_POINT.md), [path bounds](API_AUDIT_V031_PATH_BOUNDS.md), [path intersection](API_AUDIT_V031_PATH_INTERSECTION.md), [GraphPath](API_AUDIT_V031_GRAPH_PATH.md), [GraphPath arithmetic](API_AUDIT_V031_GRAPH_PATH_ARITHMETIC.md), [convex fill](API_AUDIT_V031_CONVEX_FILL.md). |
| `arc` and `debug` | `V0_3_1.Arc` and `V0_3_1.Debug` | [Arc](API_AUDIT_V031_ARC.md) and [debug](API_AUDIT_V031_DEBUG.md). |
| Rasterization/vectorization and path stroking | Not exported by this baseline; related retained C# utilities are under `FloCurves.Supplemental.V0_3_1` | These are not missing versioned Rust APIs. The 0.3.1 tag has no rasterize/vectorize modules and no path-stroke module. |

## Generic call-shape review

| Rust contract | Public C# call shape | Test evidence | Result |
| --- | --- | --- | --- |
| `offset<Curve: BezierCurveFactory + NormalCurve>(&Curve, f64, f64) -> Vec<Curve>`, with a 2D normalizable point | `CurveOffset.Offset<TCurve,TPoint>(TCurve, double, double)` with `TCurve : IBezierCurveFactory<TCurve,TPoint>` and `TPoint : struct, IVectorCoordinate2D<TPoint>` | `CurveCurveClipTests.Generic031OffsetDispatchesThroughCustomSections`; the 0.3.1 oracle suites also compare complete built-in outputs | Public caller-selected curve type is available and tested. `CurveOffset.Offset<TPoint>(Curve<TPoint>,...)` is an additional built-in convenience. |
| `move_point< P: Coordinate, CurveIn: BezierCurve<Point=P>, CurveOut: BezierCurveFactory<Point=P>>(&CurveIn, t, &P) -> CurveOut` | `CurveDeformation.MovePoint<TCurveIn,TCurveOut,TPoint>(...)` with separate input and output curve types | `DeformV031Tests.GenericMovePointUsesTheCallerSelectedOutputFactory` (see the focused deformation coverage in `API_AUDIT_V031_OFFSET.md`) | Rust's independent input/output curve types and shared point constraint are represented and exercised. |
| `BezierCurveFactory::from_curve<Source: BezierCurve<Point=Self::Point>>(&Source)` and generic curve defaults such as `subdivide<Out>` | `IBezierCurveFactory<TSelf,TPoint>.FromCurve<TSource>` and generic default/interface methods | `BezierV031Tests` includes factory conversion and caller-selected subdivision; custom curve implementations are exercised in curve/path tests | Output-factory selection is represented. |
| `BezierPath::to_curves<Curve: BezierCurveFactory<Point=Point>>()` and generic bounds/factory methods | `IBezierPath<TPoint>.ToCurves<TCurve>()`, generic bounds, and `IBezierPathFactory<TPath,TPoint>` adapters | `Path/BezierPathV031Tests.GenericPathToCurvesUsesRequestedFactoryAndIsLazy`; tuple-path tests exercise generic bounds and builder construction | Caller-selected outputs are represented; tuple implementation differences are documented in the path foundation audit. |

The offset audit's prior “no missing call shape” conclusion is consistent with the public declarations: `GenericCurveOperations.cs` exposes the generic offset method publicly, while `CurveOffset.cs` adds the built-in convenience overload. The custom-section test calls the public generic API, not only an internal helper.

## Findings

The reviewed public exports and generic call shapes have corresponding C# surface mappings in `FloCurves.V0_3_1` and the focused audits. No confirmed missing public symbol or behavior mismatch was found in this inventory. No new test was added because the directly relevant generic offset, move-point factory, curve factory, and path factory shapes already have focused coverage. Rasterization, vectorization, and path stroking are absent from the pinned 0.3.1 source and are not omissions from its versioned C# API.
