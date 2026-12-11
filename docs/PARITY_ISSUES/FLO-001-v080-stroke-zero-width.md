# FLO-001: 0.8.0 nonempty stroke at zero width

**Triage:** unresolved termination/output investigation; not a confirmed C# parity defect.  
**Phase:** Ordinary-scale terminal behavior remains unresolved; a tiny-scale output differential is now pinned. Do not treat a timeout as proof of nontermination or the tiny-scale output as evidence that ordinary-scale calls return.

## Baseline and scope

- Rust package: published `flo_curves` 0.8.0 archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`.
- Embedded source commit: `59e235e20cf1d2de919d257a9eead53f49671128`; the archive manifest pins `roots` 0.0.8.
- Rust API: `bezier::path::stroke_path` in `src/bezier/path/stroke.rs`.
- C# API: `FloCurves.V0_8_0.Bezier.Path.PathStroking.StrokePath`.
- Shared algorithm under investigation: Rust `bezier/offset_subdivision_lms.rs`; C# `FloCurves.V0_8_0.Bezier.CurveOffset.OffsetLmsSubdivisions`.

## Minimal reproduction

Use one cubic arch and default stroke options:

```rust
let arch = (
    Coord2(0.0, 0.0),
    vec![(Coord2(0.0, 10.0), Coord2(10.0, 10.0), Coord2(10.0, 0.0))],
);
let output = stroke_path::<SimpleBezierPath, Coord2>(
    &arch, 0.0, &StrokeOptions::default()
);
```

Equivalent C# input is a `BezierPath<Coord2>` from `(0,0)` through controls `(0,10)`, `(10,10)` to `(10,0)`, passed to `PathStroking.StrokePath(path, 0d, new StrokeOptions())`.

## Evidence so far

- Bounded Rust 1.100.1 Windows/MSVC runs of the arch at widths `0` and `-2`, a straight line at both widths, and a constant cubic at width `0` each exceeded five seconds without output. A network-disabled Linux Rust 1.100.1 run of the minimal zero-width arch also hit `timeout -k 1s 5s` exit code `124` without output; the probe was built offline from a disposable copy of the exact archive source.
- The .NET 8 C# implementation exceeded five seconds on the arch at both widths.
- An extended Windows/MSVC Rust 1.100.1 probe and isolated .NET 8 harness ran the same arch at widths `2`, `0`, and `-2`, each with an in-process 15-second watchdog. Both positive-width controls returned one path (Rust 75 ms; C# 467 ms). Rust zero/negative runs exited via watchdog code 124 at 15.9/15.8 seconds; C# zero/negative runs exited via watchdog code 124 at 16.2/16.2 seconds. Each logged `START` but no `DONE`. This confirms the prior five-second timeout observation over a longer bounded interval on Windows; it still does not prove nontermination or compare stroke outputs. Repeatable Rust probe: `stroke_zero_width_bounded_probe_080.rs`; the disposable C# harness and logs are under `C:\Code\Temp`.
- A later isolated 30-second-watchdog probe of the zero-width arch used an additional parent working-set guard. The exact-archive Rust process logged `START`, reached an observed working set of about 1,052 MiB under the 1 GiB guard, and was externally killed after about 1.39 seconds (parent kill exit `-1`). The current-branch .NET 8 process likewise logged `START`, reached about 857 MiB under the 512 MiB guard, and was externally killed after about 1.37 seconds. Neither produced `DONE`; both guards fired before the in-process 30-second timer. Rebuilt positive-width controls in the same harnesses returned one path in about 0.65 seconds (Rust) and 0.58 seconds (C#). Scratch harnesses and stdout/stderr are under `C:\Code\Temp\flo001-probe-30s`. This adds evidence of rapid memory growth on the zero-width input, not a terminal result, nontermination proof, or output comparison; the issue remains unresolved.
- A decade scale sweep of the same zero-width arch found that Rust exceeded isolated two-second watchdogs for scales `1e-151` through `1e-156`, then returned at `1e-157` through `1e-160`. At the pinned scales `2e-157`, `1e-157`, `1e-160`, and `1e-162`, the exact 0.8.0 archive returns one path with four segments; the first and third segments contain NaN controls. The .NET 8 target matches the full ordered paths exactly, including NaNs. The pinned source generator and fixture are `stroke_zero_width_underflow_oracle_080.rs` and `path-stroke-zero-width-underflow-0.8.0.csv`; generator regeneration is byte-identical. The likely transition is caused by squared-distance underflow allowing the refinement loop to stop, but the interval between `1e-156` and `1e-157` has not been characterized. These tiny-scale outputs do not resolve the ordinary-scale arch's terminal behavior and are not evidence that the call generally terminates.
- A disposable copy of the exact 0.8.0 archive source was instrumented to log sample counts and return `None` after reaching 262,144 samples. On the same zero-width arch, each of the two stroke-side offset calls grew from 9 samples to 17, 65, 1,025, and 262,145 by refinement round 16, then hit the artificial cap. The cap and early return are instrumentation only; this does not describe the unmodified crate's result or prove whether the original eventually terminates. It confirms exponential sample growth before the guard and provides a safe stopping point for further diagnosis. The instrumented crate is isolated under `C:\Code\Temp\flo001-instrumented`; no upstream checkout or target source was changed.
- These timeouts are observations only; they do not prove that either call never returns. The Windows and Linux results agree at the five-second bound, but output parity remains unknown.
- A bounded exact-source Rust microprobe evaluated the 10-unit arch and straight line at the last two binary64 parameters, `t1 = 0.99999999999999989` and `t2 = 1`. In both cases `(t1+t2)/2` rounds to `t2`, while the sample-point distances remain positive (`3.33e-15` for the arch and `1.78e-15` for the line). With zero width, the subdivision threshold is zero; if this adjacent pair is reached, the loop inserts the same endpoint while leaving the positive-distance pair in place. This is a local stagnation witness, not proof that the full invocation reaches it before resource exhaustion; terminal process behavior remains unresolved.
- A temporary .NET 8 point-evaluation harness produces the same last-ULP sample coordinates and positive distances for both shapes. It does not invoke `StrokePath`; this confirms the shared local stagnation condition only, not output or terminal parity for the full stroke call.
- `stroke_path` sets `max_distance` to `width * 20`. The offset subdivision loop inserts a midpoint whenever sample distance is greater than `max_distance`, and it has no explicit midpoint-stagnation check. At zero width this can force extremely deep refinement for nonzero sample distances; negative width makes the threshold negative. This explains the risk but does not establish the exact terminal behavior for every input.
- Empty paths return before subdivision, and their zero/negative-width results are already covered by `PathStrokingEdgeOracleV080Tests.EmptyPathWithDefaultZeroAndNegativeWidthsMatchesPinnedRust`.

The existing detailed source analysis is in [the 0.8.0 path-stroking audit](../API_AUDIT_V080_PATH_STROKING.md), and the bounded generator observations are in the [generator notes](../../tests/FloCurves.Tests/Fixtures/Generators/README.md#flo-curves-080-stroke-empty-path-and-sampling-boundaries).

## Phase 2 entry criteria and acceptance

1. Run the exact minimal input in isolated Rust and C# processes with explicit time limits; preserve the process exit status and elapsed time. The minimal Linux Rust run is recorded above; extend the bound only if a concrete follow-up requires it.
2. If Rust returns within a useful bound, capture its full ordered output as an oracle and compare C# output, including path/segment counts and all coordinates. A mismatch becomes a confirmed parity defect with a focused regression.
3. If both implementations fail to return within the agreed bound, record the timeouts and source-level explanation, but keep terminal behavior unresolved; a timeout does not prove nontermination. Do not add an output fixture or claim value parity.
4. If Rust returns but C# does not, or vice versa, compare the shared subdivision loop and isolate the smallest code change. Any change to `CurveOffset.OffsetLmsSubdivisions` must also be checked against its direct public API tests, not only `StrokePath`.

Do not add this case to the normal test suite while the baseline has no bounded result. Do not add an arbitrary iteration cap or claim a Rust-compatible output without oracle evidence.

## Dependencies

No prerequisite fix is known. The C# stroke and direct curve-offset APIs share the subdivision implementation, so a Phase 2 code change there has a broader regression surface. This investigation can proceed independently of the unrelated GraphPath, fill, and root-finder audit items.
