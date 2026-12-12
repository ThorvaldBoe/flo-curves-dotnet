# flo_curves 0.3.1 irregular GraphPath pair replay

## Baseline and shared inputs

The Rust baseline is the exact `0.3.1` tag at commit `fccd933942532562557be2a61a706ebc0a1f1888`, with `roots` 0.0.6. The 240 deterministic six-cubic loop-pair input headers are reused from the Windows fixture for the 0.8.0 randomized matrix. Each header stores independent winding flags and all 76 input coordinates; the 0.3.1 oracle reads those values directly and does not regenerate or alter the cases. The corpus covers 40 disjoint, 40 contained, and 160 partial-overlap placements from five seed groups.

## Pinned output and target comparison

The 0.3.1 Rust generator replays both closed paths at collision accuracy `0.01` and records each case header, point/edge counts, ordered point coordinates, directed edge endpoints, labels, controls and kinds, plus successor indices obtained from the public following-edge API. `GraphPathIrregularCubicMatrixV031Tests.SeededIrregularSixCubicCollisionMatrixMatchesPinnedTagGraphs` reconstructs the same input headers in C# and compares all serialized graph fields for all 240 cases. The focused differential passes on Windows with no C# mismatch. Native Linux Rust output is now pinned separately, and the Linux C# run passes against that host-specific fixture.

The 0.3.1 source count distribution is 80 cases with 12 points/12 edges, 155 with 14/16, and 5 with 16/20. On the same input, 0.8.0 has one 15/17 case; case 178 is 14/16 in 0.3.1 and 15/17 in 0.8.0. This is a source-version behavior difference, so the C# versions are checked against separate fixtures. Native Linux 0.3.1 output is now verified for this matrix; native macOS remains unverified.

## Reproduction

In a disposable binary crate using exact tag `0.3.1` and `roots` 0.0.6, place `graphpath_irregular_cubic_matrix_oracle_031.rs` at `src/main.rs` and run it with the checked-in 0.8.0 Windows matrix fixture path as its sole argument. The generator emits the 0.3.1 full-graph fixture. No upstream checkout is modified.

| Artifact | SHA-256 |
| --- | --- |
| `graphpath_irregular_cubic_matrix_oracle_031.rs` | `642DB07125F07152457204135BA94BB5BEE5D20896BF0321EAC51F9ACCA391BE` |
| `graphpath-irregular-cubic-matrix-0.3.1-windows.csv` | `C9773B78D56ADAC3A4C2A52141A560687D53B25C3C2081D562BF8313893E6087` |

This is bounded evidence for the shared deterministic corpus; it does not establish GraphPath parity for arbitrary random inputs or all collision topologies.
