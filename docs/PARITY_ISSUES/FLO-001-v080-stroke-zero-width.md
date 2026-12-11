# FLO-001: 0.8.0 nonempty stroke at zero width

**Triage:** negative width on nonempty paths now fails fast in C#; ordinary-scale zero-width terminal behavior remains unresolved. Tiny-scale behavior matches Rust.
**Phase:** Phase 2 negative-width safeguard implemented and tested; zero-width terminal behavior remains unresolved. Do not treat a timeout alone as proof of nontermination.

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
- A decade scale sweep of the same zero-width arch exceeded two-second Rust watchdogs from `1e-151` through `1e-156`; longer runs returned at `1e-156` in 6.4 seconds and at `1e-157` through `1e-160`. At pinned scales `1e-156`, `2e-157`, `1e-157`, `1e-160`, and `1e-162`, the exact 0.8.0 archive returns one path with four segments; the first and third segments contain NaN controls. C# matches all five ordered outputs exactly, including NaNs. At `1e-156`, the Rust run peaked around 1,165 MiB and each of the two offset calls refined 15,211,085 samples. Before the C# memory change below, the .NET 8 process exceeded a 2 GiB parent cap without returning. The pinned source generator and fixture are `stroke_zero_width_underflow_oracle_080.rs` and `path-stroke-zero-width-underflow-0.8.0.csv`; generator regeneration is byte-identical. Native Linux Rust 1.100.1 regenerated all 30 fixture rows exactly under a 2 GiB memory cap; the SHA-256 remains `3AC8BA53F68CB8D6BF5FB72B82A6BCBC8ABD5FFA2A86872C2510B629EF2905D4`. The focused Linux .NET 8 class passes 2/2 (four lower-memory zero-width scales plus the negative-width fail-fast check; the `1e-156` case remains a separate manual run). The scale dependence is consistent with squared-distance underflow, but the threshold interval has not been characterized. This does not resolve ordinary-scale terminal behavior.
- `CurveOffset.OffsetLmsSubdivisions` now stores only the sample parameter and point (the carried tangent was never read), reuses the two refinement lists, and collects superseded large backing arrays at capacity-growth boundaries. An isolated .NET 8 run of the exact `1e-156` input now returns the same four-segment output in 8.6 seconds at a 1,044 MiB peak working set, below the Rust peak. This resource-heavy case remains outside the regular test suite; the smaller pinned cases and full suite cover the updated implementation. Ordinary-scale Rust and C# probes still do not return within the existing 15-second observation.
- A disposable copy of the exact 0.8.0 archive source was instrumented to log sample counts and return `None` after reaching 262,144 samples. On the same zero-width arch, each of the two stroke-side offset calls grew from 9 samples to 17, 65, 1,025, and 262,145 by refinement round 16, then hit the artificial cap. The cap and early return are instrumentation only; this does not describe the unmodified crate's result or prove whether the original eventually terminates. It confirms exponential sample growth before the guard and provides a safe stopping point for further diagnosis. The instrumented crate is isolated under `C:\Code\Temp\flo001-instrumented`; no upstream checkout or target source was changed.
- The ordinary-arch and negative-width timeouts are bounded observations only; they do not prove that either call never returns. Windows and Linux Rust agree at the five-second bound, and no geometry is available to compare for those profiles.
- A new exact-source Linux Rust 1.100.1 probe covers four ordinary-scale degenerate inputs at zero width: exactly linear horizontal, vertical, and diagonal cubics with integer controls, plus a constant cubic. Each isolated Docker run had a 1 GiB memory cap and a 15-second timeout. All logged `START` but no `DONE`, returned no geometry, and exited 137 with Docker confirming `OOMKilled=true`; elapsed times ranged from 7.25 to 7.62 seconds. This confirms rapid memory exhaustion on these four inputs under the stated cap. It is not proof of algorithmic nontermination and provides no output oracle. The reproducible probe is `stroke_zero_width_exact_line_probe_080.rs`; details and hash are in the generator notes.
- The tracked .NET 8 diagnostic at `tools/Flo001ZeroWidthProbe` was run against the same four inputs with the same Linux 1 GiB container cap and 15-second timeout. All logged `START`, then `Out of memory.`; GNU `timeout` reported that the child dumped core and returned exit 134. Docker reported `OOMKilled=false` for each, with elapsed times from 10.78 to 11.14 seconds; no geometry was written. This is a different process-level OOM outcome than Rust's cgroup kill, not output parity. The harness builds cleanly and remains outside the normal test suite.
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

### Negative-width source control flow

For the documented ordinary arch at width `-2`, `stroke_path` sets `max_distance` to `-40`. In the exact 0.8.0 `offset_subdivision_lms` loop, the arch's adjacent sample distances remain nonnegative and non-NaN, so `distance > max_distance` always holds. That branch inserts a midpoint and sets `subdivided = true` without checking `max_error`; consequently the loop cannot reach its normal `!subdivided` exit for this input. The C# 0.8.0 loop has the same predicate and midpoint/flag flow. This is a source-level proof of no normal algorithmic return for this bounded input, not a prediction of the process-level outcome under allocation exhaustion. The existing watchdog observations remain bounded observations. Ordinary-scale zero-width behavior is still unresolved.

### Bounded subdivision-prefix comparison

The post-`3f2f226` C# loop and a disposable exact-source Rust 0.8.0 copy were instrumented with the same cap after a completed subdivision round at 262,145 samples. On the standard arch at width zero, both reached the cap at round 15 without producing geometry. Their ordered sample counts and FNV-1a hashes over every `(t, x, y)` sample matched at round 1 (17; `64305F97F3AABB89`), round 2 (33; `A232EC28CBDC1B4C`), round 4 (129; `B4795FE9C5D0DD76`), round 8 (2,049; `EE71961D4E2243D2`), and capped round 15 (262,145; `A2DFCB954420138E`). The cap exists only in disposable probes. This verifies the sampled-state prefix for this input; it does not establish the unmodified call's eventual terminal behavior or output.

### Negative-width fail-fast policy

`PathStroking.StrokePath` now throws `ArgumentOutOfRangeException` with parameter `width` for negative widths on nonempty paths, after preserving the existing empty-path fast return. The pinned Rust 0.8.0 and prior C# probes for the ordinary arch at width `-2` both failed to return under a 15-second watchdog, and source control flow keeps inserting samples because finite distances exceed the negative maximum-distance threshold. The bounded failure mode has no output oracle; this is a deliberate safe policy, not exact terminal-behavior parity. The regression is `PathStrokingZeroWidthUnderflowV080Tests.NonemptyPathWithNegativeWidthFailsFast`. The focused stroke suite passes 36/36 and the full Windows Release suite passes 1,907/1,907. Zero width remains allowed and unchanged, including the exact tiny-scale outputs pinned in this file. FLO-001 stays open for ordinary-scale zero-width behavior.
