# flo_curves 0.8.0 Curve Deformation API Audit

## Baseline and export

The baseline is the published `flo_curves-0.8.0.crate`, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its `.cargo_vcs_info.json` identifies source commit `59e235e20cf1d2de919d257a9eead53f49671128`; the release uses `roots` 0.0.8. In `src/bezier/mod.rs`, `deform` is private and `pub use deform::*` re-exports its public `move_point` function from `bezier`.

## Rust contract and arithmetic

The only public item in `src/bezier/deform.rs` is:

```rust
pub fn move_point<CurveOut: BezierCurveFactory>(
    curve: &impl BezierCurve<Point = CurveOut::Point>,
    t: f64,
    offset: &CurveOut::Point,
) -> CurveOut
```

The input and output curve types are independent; their associated point types must match. `BezierCurveFactory` implies the output also implements `BezierCurve`. The point type is the curve's `Coordinate` type. The implementation reads the source endpoints and controls, computes the original point and de Casteljau intermediates at `t`, translates the point and the two second-level intermediates by `offset`, derives the new controls, and constructs `CurveOut` with the unchanged endpoints. Arithmetic operation order matches the 0.3.1 implementation: the endpoint baseline point uses `u = (1-t)^3 / (t^3 + (1-t)^3)`, then the control reconstruction uses `abs((t^3 + (1-t)^3)/(t^3 + (1-t)^3 - 1))` and inverses of `t` and `t-1`.

The function does not clamp or validate `t`. Its divisions by `t`, `t-1`, and the ratio denominator mean the documented/tested contract is interior parameters; the active source test explicitly samples `0.05` through `0.941` and excludes endpoints. This is consistent with 0.3.1, not a newly inferred endpoint guarantee.

## C# mapping

`FloCurves.V0_8_0.Bezier.CurveDeformation` exposes both a built-in-curve convenience overload and the generic adapter in `GenericCurveOperations.cs`:

```csharp
MovePoint<TCurveIn, TCurveOut, TPoint>(TCurveIn curve, double t, TPoint offset)
    where TCurveIn : IBezierCurve<TCurveIn, TPoint>
    where TCurveOut : IBezierCurveFactory<TCurveOut, TPoint>
    where TPoint : struct, ICoordinate<TPoint>
```

The generic overload maps Rust's input `BezierCurve<Point=...>` and output `BezierCurveFactory` bounds while allowing a caller-selected output factory. The concrete `Curve<TPoint>` overload is a C# convenience. Both delegate to `CurveDeformationGeometry.MovePoint`; its scalar operation order matches the pinned Rust implementation and neither adapter validates the parameter range. Passing the C# input by value is an ordinary .NET call-shape adaptation; the operation does not mutate the input.

## Active source-test mapping

The exact source tests are in `tests/bezier/deform.rs` at the embedded source commit. The published crate archive does not include the `tests/` directory, so these rows map the active upstream source assertions from that exact commit, rather than treating tests as archive contents.

| Rust assertion | C# coverage | Result |
| --- | --- | --- |
| `deform_line_upwards`: move the midpoint of a straight line by `(0,4)`; displacement and endpoint distances are below `0.01` | `DeformV0_8_0Tests.MovingStraightLineMidpointPreservesEndpoints` | Direct translation. |
| `deform_curve_at_halfway_point`: move a cubic's midpoint by `(3,4)`; preserve endpoints within `0.01` | `DeformV0_8_0Tests.MovingMidpointPreservesEndpointsAndAppliesRequestedOffset` | Direct translation. |
| `deform_curve_at_other_point`: repeat on the same cubic at `t=0.32` | `DeformV0_8_0Tests.DeformationWorksForAnInteriorParameterOtherThanOneHalf` | Direct translation. |
| `deform_curve_at_many_other_points`: for 100 interior `t` values from `0.05` to `0.941`, move by `(6,-4)` and preserve endpoints within `0.01` | `DeformV0_8_0Tests.MovingInteriorPointsAcrossParameterRangePreservesEachRequestedOffset` | Same parameter generation, offset, and assertions. |

`DeformV0_8_0Tests.GenericMovePointUsesTheCallerSelectedOutputFactory` additionally verifies that the generic adapter constructs the caller-selected `FactoryCurve080`; the Rust test file uses the default `Curve` output factory and has no separate assertion for this type-selection contract. The existing case used a built-in input curve, so it did not exercise Rust's independent `&impl BezierCurve` input bound through a non-built-in C# input type. `GenericMovePointAcceptsANonBuiltInInputCurve` now passes a custom `IBezierCurve` implementation to the generic adapter and selects the built-in `Curve` as the output factory. The concrete and generic C# overloads share the same geometry helper. No arithmetic mismatch or missing public symbol was found.
