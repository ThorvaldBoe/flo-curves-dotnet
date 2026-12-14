# Published flo_curves 0.8.1 fitting update

## Scope and source identity

This is the consumer-required fitting update from the published `flo_curves` 0.8.1 crate, limited to `src/bezier/fit.rs` behavior used by VTracer.NET and VisionCortex.NET. The published archive checksum recorded by the crates.io index is `5937462c05a3c43fecd2b0402b995b92888a35cc7dd6ca39306094c9b60a32fd`. The versioned published source and `fit_curve_cubic` API were inspected through [docs.rs 0.8.1 source](https://docs.rs/flo_curves/0.8.1/source/) and [docs.rs API documentation](https://docs.rs/flo_curves/0.8.1/flo_curves/bezier/fn.fit_curve_cubic.html). No upstream Rust checkout was read or modified for implementation.

The original 0.3.1 and published 0.8.0 APIs retain their baseline-specific fit behavior. The shared 0.8.1 consumer API is [`FloCurves.V0_8_1.Bezier.CurveFitting`](../src/FloCurves/V0_8_1/Bezier/CurveFitting.cs), with methods `FitCurve`, `FitCurveLoop`, and `FitCurveCubic`. It accepts any `ICoordinate<TPoint>` input and has generic factory overloads using the existing `V0_8_0.Bezier.IBezierCurveFactory<TCurve,TPoint>` contract, which stayed structurally suitable for both consumers.

## Released 0.8.1 delta applied

The 0.8.0 fitter allowed four total reparameterization iterations and entered them only when the error was less than four times the requested tolerance. Published 0.8.1 sets `MAX_ITERATIONS` to 8, tries refinement whenever error exceeds tolerance, and stops early when `error / last_error > 0.95` or the tolerance is met. The Newton-refined parameter for each sample is clamped to the inclusive range `[0,1]` before it becomes the next chord parameter.

The 0.8.1 source also adds `fit_curve_cubic_with_predicted_t` and `chords_for_predicted_t`. They are not exposed here because neither consumer calls them. Batch fitting retains the 0.8.1 source policy of at most 200 points per block, and recursive splitting uses the same shared 0.8.1 fitter implementation.

## Consumer call shape

```csharp
using FloCurves.V0_8_1.Bezier;

var fitted = CurveFitting.FitCurve<PointF64>(points, maxError);
var cubic = CurveFitting.FitCurveCubic<Coord2>(points, startTangent, endTangent, maxError);
```

The automatic and cubic methods also have factory overloads for custom curve representations. Returned built-in curves use the existing 0.8.0 `Curve<TPoint>` value type so this narrow fitting update does not duplicate curve geometry APIs.

The Flow Curves Release suite passed 1,969/1,969. Consumer-specific behavior and updated VisionCortex fit expectations are recorded in the consumer repositories.
