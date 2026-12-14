# VTracer → flo_curves dependency map

This maps the `flo_curves` surface exercised by the VTracer 1.0.0 Rust library through both dependency edges in its locked workspace. It is a consumer-scope map, not a complete `flo_curves` API audit.

## Dependency paths and versions

```text
vtracer 1.0.0
├── flo_curves 0.8.0                 direct dependency
└── visioncortex 0.9.3
    └── flo_curves 0.3.1             transitive dependency
```

The versions must stay distinct when reproducing the Rust behavior. The VTracer workspace declares `flo_curves = "0.8"` directly, and `visioncortex` declares `flo_curves = "0.3"`. The lockfile resolves those to 0.8.0 and 0.3.1 respectively. The two `flo_curves` packages also resolve different roots versions (0.0.8 and 0.0.6). See the workspace manifests and lockfile: [VTracer Cargo.toml](../../upstream/vtracer/Cargo.toml), [VisionCortex Cargo.toml](../../upstream/visioncortex/Cargo.toml), [VTracer Cargo.lock](../../upstream/vtracer/Cargo.lock).

## Calls made by VTracer directly (flo_curves 0.8.0)

| flo_curves item | VTracer use | Conversion priority |
| --- | --- | --- |
| `bezier::fit_curve_cubic(points, start_tangent, end_tangent, max_error)` | `simplify::refit_run` samples a smooth chain, fits one or more cubics with explicit end tangents, and accepts the result only when it reduces the segment count. | **Core.** Preserve recursive splitting, endpoint/tangent conventions, and maximum-error behavior. |
| `Coord2` | Stores each sampled `(x, y)` point and the supplied tangent vectors. | **Core adapter.** The fitter's point type is this 2D coordinate. |
| `Curve<Coord2>` | Receives fitted cubics. VTracer reads `start_point`, `control_points.0/.1`, and `end_point`, then pins the outer endpoints to the original chain. | **Core result shape.** These public fields are the only curve operations VTracer reads. |

Relevant call sites: [simplify.rs](../../upstream/vtracer/crates/vtracer/src/simplify.rs#L13) imports the items; `refit_run` calls the fitter at line 134 and maps the result fields at lines 144–148. The complete sampling and endpoint-pinning wrapper is in that function.

VTracer does not call the 0.8.0 path, boolean, intersection, offset, arc, raster/vectorization, or distance-field APIs through this direct edge.

## Calls made through VisionCortex (flo_curves 0.3.1)

VTracer's spline fitting paths call VisionCortex `BinaryCluster::image_to_compound_path` with `PathSimplifyMode::Spline` and, for mosaic rings, `PathI32::smooth` followed by `Spline::from_path_f64`. Those VisionCortex paths use:

| flo_curves item | VisionCortex use | Conversion priority |
| --- | --- | --- |
| `BezierCurveFactory::fit_from_points(points, max_error)` | Called as `bezier::Curve::fit_from_points` by `SubdivideSmooth::fit_points_with_bezier` and `fit_points_with_beziers`. This is the automatic-tangent Schneider fit returning `Option<Vec<Curve>>`; its default implementation delegates to `fit_curve`. | **Core for VisionCortex spline mode.** Preserve the old-version split/fit behavior and optional failure result. |
| `Coordinate2D` | `Point2<F>` implements `x()` and `y()` for the fitter's 2D geometry. | **Required point contract.** |
| `Coordinate` | `Point2<F>` implements `from_components`, `origin`, `len`, `get`, `from_biggest_components`, and `from_smallest_components`, plus the required copy/arithmetic/equality bounds. | **Required point contract.** The fitting implementation consumes this generic coordinate contract. |

Relevant call sites: [smooth.rs](../../upstream/visioncortex/src/path/smooth.rs#L127) has the one-curve helper; the full-chain helper calls it at line 189. [point.rs](../../upstream/visioncortex/src/point.rs#L324) implements the coordinate traits. [spline.rs](../../upstream/visioncortex/src/path/spline.rs#L69) builds splines and calls the full-chain helper; [clusters.rs](../../upstream/visioncortex/src/clusters.rs#L90) selects spline mode for image-to-compound-path conversion.

The one-curve VisionCortex helper intentionally keeps only the first fitted cubic. The full-chain helper densifies its input, retains every fitted cubic, welds adjacent endpoints, and retracts handles. Those are VisionCortex behaviors around flo_curves and need to remain outside the flo_curves method itself.

## Practical conversion order

1. **0.8.0 direct fitter path:** `Coord2` + `Curve<Coord2>` result fields + `fit_curve_cubic`.
2. **0.3.1 VisionCortex path:** generic `Coordinate`/`Coordinate2D` support for `PointF64` + `BezierCurveFactory::fit_from_points` / underlying `fit_curve`.
3. Keep both versions' fitting behavior separate until differential fixtures prove they can share an implementation. VTracer's own source comment explicitly says it uses the newer direct dependency because VisionCortex is pinned to the older one.

The lockfile also shows flo_curves' package-level dependencies (`itertools`, `smallvec`, `roots`, and for 0.8.0 `ouroboros`). They are not additional flo_curves APIs called from VTracer source. The fitting call paths above do not directly invoke roots APIs; porting the full flo_curves surface may still require its separate dependency/version audit.
