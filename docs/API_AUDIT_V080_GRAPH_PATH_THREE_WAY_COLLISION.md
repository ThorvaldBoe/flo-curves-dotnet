# flo_curves 0.8.0 three-way closed-path collision differential

## Baseline

The oracle uses the published `flo_curves-0.8.0.crate` archive, SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`. Its embedded source commit is `59e235e20cf1d2de919d257a9eead53f49671128`, and its manifest pins `roots` 0.0.8. The archive was mounted read-only for oracle builds; the upstream checkout and archive were not changed.

## Case family

Three distinct closed triangles have base edges through the origin, creating a shared three-way junction. Each triangle is converted to `GraphPath` with label 11, 22, or 33, and the paths are collided in all six insertion orders at accuracy 0.01. Every pinned Rust call terminates under the 10-second bound. Each result has 19 point slots and 32 forward edges. One graph point is within `1e-6` of the origin and has exactly three outgoing edges whose labels are 11, 22, and 33.

## Observable result and C# coverage

`GraphPathThreeWayTriangleV080Tests.ThreeClosedTriangleCollisionsMatchPinnedRustPermutation` compares each case's ordered point coordinates and slots, ordered outgoing edge endpoints, labels, all four cubic-control coordinates, edge kinds, and the continuation index returned by `FollowingEdgeRef` for every edge reference. Rust 1.100.1 Windows/MSVC and network-disabled Linux generators produce byte-identical outputs for all six insertion orders. The C# theory passes 6/6 on both Windows and Linux. Generator source, commands, fixture hashes, and the full-suite result are documented in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

This adds closed-loop multi-way collision topology coverage alongside the existing open-line three-way junction, pairwise curved-path fixtures, and identical-rectangle tie cases. It found no C# mismatch; it does not establish coverage for every three-or-more-path arrangement.
