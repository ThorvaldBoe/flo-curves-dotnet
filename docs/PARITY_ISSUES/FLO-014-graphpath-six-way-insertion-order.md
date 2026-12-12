# FLO-014: 0.8.0 six-way GraphPath insertion-order parity

**Triage:** resolved for per-host six-way parity: all 720 insertion orders match each host's pinned 0.8.0 Rust output. The upstream 0.8.0 output is structurally host-dependent in 20 orders; those Windows/Linux differences are recorded below.
**Phase:** Phase 2 behavior finding, discovered 2026-12-12 while extending FLO-003 collision-order coverage.

## Baseline and reproduction

- `flo_curves` 0.8.0 published crate SHA-256: `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`.
- Source commit: `59e235e20cf1d2de919d257a9eead53f49671128`; dependency baseline `roots` 0.0.8.
- The checked-in Rust generator builds six one-segment cubic paths. For each direction `u=(ux,uy)`, let `n=(-uy,ux)` and `P(a,b)=a*u+b*n`; use start `P(-10,0)`, controls `P(-3,1.5)` and `P(3,-1.5)`, and end `P(10,0)`. Directions are `(1,0)`, `(0.42261826174069944,0.9063077870366499)`, `(-0.8660254037844387,0.5)`, `(-0.5735764363510462,-0.8191520442889918)`, `(0.5,-0.8660254037844386)`, and `(0,1)`. Labels are 11, 22, 33, 44, 55, and 66; collision accuracy is 0.01.
- Rust produces all 720 insertion permutations in `tests/FloCurves.Tests/Fixtures/graphpath-six-cubic-concurrent-0.8.0-windows.csv`. The C# test compares ordered point slots and coordinates, outgoing edge order and metadata, and every successor link.

## Originally observed mismatches

These three mismatches were found before the shared fat-line arithmetic correction; all now pass the complete fixture comparison:

| Case | Insert order | Rust output | C# output |
| --- | --- | --- | --- |
| 82 | 11, 55, 33, 66, 22, 44 | 41 points | 43 points |
| 90 | 11, 55, 66, 22, 33, 44 | Point 4 `(-0.00204422975480758, 0.00051543760138902)` | Point 4 `(-0.0019825586901915057, 0.0005000148814436624)` |
| 617 | 66, 11, 44, 55, 33, 22 | Point 17 X `2.597678083093e-5` | Point 17 X `2.2103361329500793e-5` |

For case 90, the original Rust and C# collision event references had the same order, but some intersection parameters differed by a few ULPs near `t=0.5`, changing their subsequent edge-split order. A blanket near-tie reorder changed another permutation and was reverted. Matching the fat-line convex-hull operation order resolves case 90 without changing the exact parameter sort.

A separate six-way case 83 exposed a missing pair of outgoing edges under the earlier eager root-alias rewrite. The 0.8.0 remap implementation now retains pair-local remap links and resolves their chains when transferring edges, following Rust's operation order; case 83 passes.

## Case 82 trace and resolution

A stage-by-stage Windows trace before the fix narrowed case 82 to collision-point creation during the final insertion of label 44. Rust and C# had the same point/edge counts after each of the first five insertions (2/2, 8/8, 11/15, 21/19, and 30/26). The stage-five edge 4:5 controls agreed to the printed precision; its endpoint 26 X coordinate differed by one ULP, so the entire intermediate graph was not claimed bit-identical.

On the final insertion, both implementations find 39 collision events in the same reference order. Two events differ: edge 4:5 against 30:0 and edge 4:5 against 31:0. Rust's short-edge solver returns first-curve parameters about `2.170068349804416e-12` and `5.42517087451104e-13`; collision cleanup rounds each to zero. C#'s ray hit positions differ from Rust by only a few `1e-15`, but its strict scalar-root filtering finds no accepted parameter for the short edge. The existing short-section fallback then assigns `t=0.5` for each event. This creates 41 points in Rust and 43 in C# before graph cleanup; the count difference is already present at collision-point creation.

Bit-level tracing confirms an upstream one-ULP difference while adding label 66, and explains why the collision event list initially appeared to attribute it to the wrong edge pair. Event 1 is produced by the intersection of source edge `2:0` and new edge `11:0`: its first parameter is `0.9999999999555923` in both implementations, then endpoint cleanup rounds it to `1.0` and remaps the source reference to following edge `4:0`. A distinct collision directly between `4:0` and `11:0` accounts for the other event with those references.

The `2:0` and `11:0` input control points are bit-identical across Rust and C#. Their raw second-curve parameter differed by one ULP (`0x3fdffffffffffff4` in Rust, `0x3fdffffffffffff3` in C#). The first fat-line clip returned the same interval in both implementations (`[0.42740313461311413, 0.6206797180308601]`), and the resulting second-curve subsection was bit-identical. The next clip, of the first curve against that subsection, was the first observed divergence: Rust returned a minimum bound of `0.9989504986051789` (`0x3feff767093aa0de`), while C# returned `0.9989504986051787` (`0x3feff767093aa0dc`). Matching Rust's convex-hull operation order for the one-third slope term (`slope * (1/3)` rather than `slope / 3`) made the clip bound and raw collision parameter bit-identical. The corresponding curved-ray parameter then matched as well. Re-enabling the full graph comparison shows that the same shared arithmetic correction resolves cases 82, 90, and 617 for this six-way fixture.
## Current coverage and next work

- The 0.3.1 and 0.8.0 matrices each compare complete ordered graph state for all 720 insertion orders on Windows and Linux, with no exclusions. Focused matrix tests pass 2/2 on both hosts.
- The 0.3.1 Windows/MSVC and native Linux Rust 1.100.1 outputs have identical graph structure in all 720 orders; 2,368 coordinate fields differ by at most `3.41948691584548e-14`.
- The 0.8.0 Windows and Linux Rust outputs differ structurally in 20 orders: 14 have different point or edge counts, and six more have the same counts but different ordered graph records. The remaining 700 orders have the same ordered graph structure; among those, 25,131 coordinate fields differ by at most `0.00213027095742153`. C# matches each host's corresponding Rust fixture, so these differences are upstream host behavior and must not be collapsed into one expected output.
- The full .NET 8 Release suites pass 1,938/1,938 on Windows and Linux, with no skips or failures.

This finding adds one issue note, not a general claim about all 0.8.0 GraphPath operations. The wider distribution and host gaps remain tracked in [FLO-003](FLO-003-graphpath-residual-matrices.md) and [FLO-008](FLO-008-macos-native-parity.md).
