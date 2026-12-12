# FLO-014: 0.8.0 six-way GraphPath insertion-order parity

**Triage:** confirmed bounded mismatches against the exact 0.8.0 Rust source output; the general cause and scope remain open.
**Phase:** Phase 2 behavior finding, discovered 2026-12-12 while extending FLO-003 collision-order coverage.

## Baseline and reproduction

- `flo_curves` 0.8.0 published crate SHA-256: `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`.
- Source commit: `59e235e20cf1d2de919d257a9eead53f49671128`; dependency baseline `roots` 0.0.8.
- The checked-in Rust generator builds six one-segment cubic paths. For each direction `u=(ux,uy)`, let `n=(-uy,ux)` and `P(a,b)=a*u+b*n`; use start `P(-10,0)`, controls `P(-3,1.5)` and `P(3,-1.5)`, and end `P(10,0)`. Directions are `(1,0)`, `(0.42261826174069944,0.9063077870366499)`, `(-0.8660254037844387,0.5)`, `(-0.5735764363510462,-0.8191520442889918)`, `(0.5,-0.8660254037844386)`, and `(0,1)`. Labels are 11, 22, 33, 44, 55, and 66; collision accuracy is 0.01.
- Rust produces all 720 insertion permutations in `tests/FloCurves.Tests/Fixtures/graphpath-six-cubic-concurrent-0.8.0-windows.csv`. The C# test compares ordered point slots and coordinates, outgoing edge order and metadata, and every successor link.

## Observed mismatches

The C# 0.8.0 implementation does not match the pinned Rust output in these three cases:

| Case | Insert order | Rust output | C# output |
| --- | --- | --- | --- |
| 82 | 11, 55, 33, 66, 22, 44 | 41 points | 43 points |
| 90 | 11, 55, 66, 22, 33, 44 | Point 4 `(-0.00204422975480758, 0.00051543760138902)` | Point 4 `(-0.0019825586901915057, 0.0005000148814436624)` |
| 617 | 66, 11, 44, 55, 33, 22 | Point 17 X `2.597678083093e-5` | Point 17 X `2.2103361329500793e-5` |

For case 90, the Rust and C# collision event references have the same order, but some intersection parameters differ by a few ULPs near `t=0.5`. Their subsequent edge-split order changes. A blanket near-tie reorder also changed another permutation, so it was removed. Keep the exact parameter sort while the source/port arithmetic is investigated.

A separate six-way case 83 exposed a missing pair of outgoing edges under the earlier eager root-alias rewrite. The 0.8.0 remap implementation now retains pair-local remap links and resolves their chains when transferring edges, following Rust's operation order; case 83 passes. This change does not resolve the three cases listed above.

## Current coverage and next work

- The paired 0.3.1 six-way matrix matches all 720 insertion orders on Windows.
- The 0.8.0 matrix matches 717 of 720; the test explicitly excludes cases 82, 90, and 617 pending a targeted fix. Other cases compare complete ordered graph state.
- Both Rust fixtures were generated on Windows/MSVC from their exact baselines. The 0.8.0 fixture has SHA-256 `46E7B7C5E93A618B9D4DFE3DCE7B0097EE602518596DF4E7B1EAFB12F2D0FC94`; native Linux output for this new matrix has not been generated.
- Next isolate whether case 82 comes from collision-point creation or remap-chain resolution, and whether cases 90/617 diverge in curve-clip parameters or edge subdivision. Then rerun all 720 orders before removing any exclusions.

This finding adds one issue note, not a general claim about all 0.8.0 GraphPath operations. The wider distribution and host gaps remain tracked in [FLO-003](FLO-003-graphpath-residual-matrices.md) and [FLO-008](FLO-008-macos-native-parity.md).
