# flo_curves 0.3.1 GraphPath merge distribution

## Baseline and input

This differential uses the exact `0.3.1` tag at `fccd933942532562557be2a61a706ebc0a1f1888`. The tag's manifest pins `roots` 0.0.6. `graphpath_merge_dense_distribution_oracle_031.rs` builds 230 one-segment line paths at accuracy `0.2`. It places starts around 32 centers spaced `0.3` apart, with deterministic offsets in `[-0.15, 0.15]`, using xorshift seed `0x031d_3e5e_0202_2026`; each path has a unique distant endpoint and label. A third distribution in `graphpath_merge_signed_large_distribution_oracle_031.rs` uses seed `0x31a9_64de_2026_1209`, accuracy `0.2`, 1,286 paths, 128 neighboring cluster centers across four regions around `(+/-1e9, +/-1e9)`, and deterministic offsets in `[-0.2, 0.2]`. This checks signed large-magnitude bucket coordinates and clustered points that straddle nearby accuracy cells.

## Pinned behavior

The 230-path dense Rust oracle returns `changed=true` and preserves all 460 point slots and 460 edges. Since merged source slots remain in the graph, point count alone does not reveal merges. The output has 55 start-point slots with multiple outgoing edges, 154 empty slots, and a maximum fan-in of 8. The existing 215-path distribution has 59 merged start slots and maximum fan-in 6. The new 1,286-path case preserves 2,572 point slots and 2,572 directed edges, with 164 multi-edge start slots, 1,106 slots without outgoing edges, and maximum fan-in 19. Each fixture records every point coordinate, outgoing edge, label, control point, and following-edge ordinal.

The Windows/MSVC oracle was rerun and produced identical output. The new signed large-coordinate output was independently rerun byte-for-byte on offline Linux Rust 1.100.1; the Windows and Linux fixtures are identical after newline normalization. `GraphPathV031Tests.CombineOverlappingPointsMatchesSeededMultiClusterDistribution` checks all three distributions against complete pinned graphs, including edge-successor consistency, and asserts maximum fan-ins of 6, 8, and 19. The focused tests pass 3/3 on Windows and Linux.

For the 230-path fixture, SHA-256 is `2D362BF6FD60BC0B3E3B998B5E813D0C251DEF99F4375A3DF86B8F1A7A840861`; its generator's LF-normalized SHA-256 is `16FB3AB04682BC66676D8CA5AEE86336208A23C6BD296B054063FDCD77EAB587`. For the new signed large-coordinate case, generator SHA-256 is `62CA52E9EE3370B59E424CCC3DD7C3B0D93A42D01BB5E4C974F66730A13AB637`, Windows fixture SHA-256 is `037DAC87C5B0000B76E17E1EE1B13A1FB98DA76FDF333DE1806799EAEE1AA50A`, and Linux fixture SHA-256 is `1561D48984DDF7E23CDB17FA07C625B253280A77A5D7A664DFF7E912A51DE082`. Oracle output is based on the pinned Rust source; upstream files were not modified.

This adds a dense deterministic distribution case to the bounded GraphPath merge audit. It does not establish behavior parity for every possible arrangement or the complete library API.
