# flo_curves 0.3.1 GraphPath merge distribution

## Baseline and input

This differential uses the exact `0.3.1` tag at `fccd933942532562557be2a61a706ebc0a1f1888`. The tag's manifest pins `roots` 0.0.6. `graphpath_merge_dense_distribution_oracle_031.rs` builds 230 one-segment line paths at accuracy `0.2`. It places starts around 32 centers spaced `0.3` apart, with deterministic offsets in `[-0.15, 0.15]`, using xorshift seed `0x031d_3e5e_0202_2026`; each path has a unique distant endpoint and label.

## Pinned behavior

The Rust oracle returns `changed=true` and preserves all 460 point slots and 460 edges. Since merged source slots remain in the graph, point count alone does not reveal merges. The output has 55 start-point slots with multiple outgoing edges, 154 empty slots, and a maximum fan-in of 8. The existing 215-path distribution has 59 merged start slots and maximum fan-in 6; the test pins those respective fan-in values. Each fixture records every point coordinate, outgoing edge, label, control point, and following-edge ordinal.

The Windows/MSVC oracle was run three times with identical output. Its normalized output matches Rust 1.100.1 on Linux byte-for-byte. `GraphPathV031Tests.CombineOverlappingPointsMatchesSeededMultiClusterDistribution` now checks both distributions against their complete pinned graphs, including edge-successor consistency, and asserts fan-in values of 6 and 8 respectively. The focused C# test passes 2/2 on Windows. Full .NET 8 Release suites pass 1,713/1,713 on Windows and Linux, with no failures or skips.

The fixture SHA-256 is `2D362BF6FD60BC0B3E3B998B5E813D0C251DEF99F4375A3DF86B8F1A7A840861`; the generator's LF-normalized SHA-256 is `16FB3AB04682BC66676D8CA5AEE86336208A23C6BD296B054063FDCD77EAB587`. Oracle output is based on the pinned Rust source; upstream files were not modified.

This adds a dense deterministic distribution case to the bounded GraphPath merge audit. It does not establish behavior parity for every possible arrangement or the complete library API.
