# flo_curves 0.8.0 concave-fill seed-position boundary

This focused differential varies the start point passed to `flood_fill_concave` for the same exact L-shaped polygon. Seventeen seeds cover an ordinary interior point, positions near the reflex corner and exterior boundaries, the upper arm, exact polygon vertices and edges, two exterior points that still produce paths, and two other exterior points that return empty path sets.

For the original six near-interior seeds, the exact published 0.8.0 source returns one path with 18, 10, 17, 18, 19, and 18 fitted curves. Exact vertex seeds `(0,0)`, `(40,40)`, and `(40,100)` return `Some(empty)`. The bottom and right edges return two paths with curve counts `[6,7]` and `[5,5]`; the reflex vertical edge returns four paths `[7,3,1,7]`, and the reflex horizontal edge returns two `[5,11]`. The exterior seed `(-1,50)` returns one path with two curves, while `(60,60)` in the L's notch returns one path with seven curves. Seeds `(101,20)` and `(20,101)` return empty path sets. These source results do not validate that the start point lies inside the polygon. The C# test compares every ordered cubic control and endpoint plus seven `PathContour` topology queries per seed.

The oracle uses published archive source commit `59e235e20cf1d2de919d257a9eead53f49671128` (archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`; roots 0.0.8). Windows/MSVC and offline Linux Rust 1.100.1 produce 320 rows with identical case/path/curve ordering and topology; 56 floating-point coordinate fields differ by at most `2.41584530158434e-13`, so the checked-in fixtures are host-specific. Generator: `concave_start_boundary_oracle_080.rs`; Windows fixture SHA-256 `A09D5D8147CF10301281E69D8988345C4CF432FB8770DA8F04FDE2BF999ACBB1`; Linux fixture SHA-256 `F7FA635ED3E8E54E74DF2FEC27776224C3871A31BBC69C56546EB60E23CAB7DB`; LF-normalized generator SHA-256 `774B14DB66FD65CDF4B39F9ED9F6CC2B857B6BDBE2A5657BC42174FD74566D91`.

## Asymmetric C-shape seed positions

A second outline probes eight seeds across the C-shape's left stem, upper and lower arms, open notch, top reflex corner, both sides of that corner, and an exterior point. Rust returns one path with 27, 23, 24, and 20 curves for the left-stem, upper-arm, lower-arm, and notch-center seeds. The exact reflex vertex returns `Some(empty)`; the two near-corner seeds each return one 14-curve path, and the exterior-left seed returns one 2-curve path. The C# differential checks all ordered cubics and nine topology samples per seed.

Windows/MSVC and offline Linux Rust 1.100.1 outputs have identical row structure and topology across 211 rows; one coordinate differs by `7.105427357601e-15`. Generator: `concave_c_shape_seed_oracle_080.rs`; Windows fixture SHA-256 `BD6923042DE45E2AD3AA99B1474F08E434DB6045D08DF63A911B97F50207E146`; Linux fixture SHA-256 `E52A2EB3BDC59BCB26F7EFE30CF2A25A42A690A03CC7ADBECC20A2012F24592E`; LF-normalized generator SHA-256 `0047780869D5A92374B67BF28F5C8C233F5FCF8FE8088E7A4A360A4AE8006F7F`. It uses the same published 0.8.0 archive and source commit recorded above.

## Three asymmetric triangular notches

The exact published 0.8.0 archive was used to compare 19 seeds on a simple x-monotone polygon with three unequal diagonal notches along its upper boundary. The inputs include interior body/lobe seeds, the three exact reflex tips, one-unit inside/outside pairs at each tip, exterior points above and to both sides, and an outer vertex. The oracle records 22 paths, 359 ordered cubics, and 285 `PathContour` queries. Exact reflex-tip seeds return empty path sets; two nearby outside-side seeds produce three paths each, and the above-boundary seed produces six. The target test compares every ordered cubic coordinate and all contour samples for every seed.

The Windows/MSVC oracle was generated with Rust 1.100.1 from published source commit `59e235e20cf1d2de919d257a9eead53f49671128` and roots 0.0.8. Windows C# comparisons pass. Native Linux Rust output for this geometry has not been generated, so the fixture is host-specific and cross-host floating-point behavior remains unverified.

## Opposing-notch neck width scale sweep

The opposing-notch polygon with an open central neck was tested at widths `0.005`, `0.00005`, and `0.0000005`. At each width, seven seeds probe the center, near-edge interior positions, exact left/right neck edges, and the two reflex vertices. The exact published 0.8.0 archive produces 37 paths and 202 ordered cubics across the 21 calls, plus 168 `PathContour` queries. Path counts change with both seed and neck width; they are pinned case outcomes and do not establish a monotonic scale law. The C# test compares each complete ordered curve and all eight contour samples.

The Windows/MSVC Rust 1.100.1 oracle uses published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, source commit `59e235e20cf1d2de919d257a9eead53f49671128`, and roots 0.0.8. The exact Rust generator was rerun and reproduced the checked-in fixture. Native Linux Rust output remains unverified.

## Asymmetric S-shape seed positions

A third outline probes twelve seeds across the top band, left stem, middle channel, lower stem, bottom band, three open notches, and both sides of two reflex corners. All twelve Rust calls return one path. The fitted curve counts in seed order are 36, 38, 32, 37, 31, 22, 19, 20, 12, 22, 33, and 24. The C# differential compares every ordered cubic coordinate and twelve topology samples for each seed, including the source's separate traces for near-corner inputs on opposite sides of a reflex point.

Windows/MSVC and offline Linux Rust 1.100.1 outputs preserve identical row topology/order across 494 rows; ten coordinate fields differ by at most `1.27897692436818e-13`. Generator: `concave_s_shape_seed_oracle_080.rs`; Windows fixture SHA-256 `0E8107337D4A2995C03D6E03EC342CC25FA6614C4DF308D064B51CB09F716A95`; Linux fixture SHA-256 `1633D3AAE644C9C164FE3C9B2BC3C1143CA10006C00A45D436CB857892772461`; LF-normalized generator SHA-256 `547C146552311E55A27D8ECC0BDE24B1D330963E2F30A22B0B844850326C7485`. The same published 0.8.0 archive, source commit, and roots 0.0.8 dependency apply.

## Asymmetric four-arm seed positions

The asymmetric plus-shaped polygon has a vertical arm spanning x=45–65 and a horizontal arm spanning y=40–60. Seventeen seeds cover each arm and the center, all four reflex vertices, inside/outside offsets near two reflexes, two boundary points, and exterior points in opposite quadrants. The exact published 0.8.0 archive returns 13 paths with 232 ordered cubics, and the generator also records 221 contour queries. Exact reflex vertices and the tested outside-side near-reflex points return empty path sets; the north-boundary seed returns three paths. The C# differential compares every ordered cubic and all recorded contour-query results; the focused test passes. Rust 1.100.1 Windows/MSVC generated the fixture; native Linux output has not been checked.

Generator `concave_asymmetric_plus_seed_oracle_080.rs` (LF-normalized) SHA-256: `F3C4D3554017DA49290FD76F484A9E21EF14DEBBD7CF4FC98ACFE3CF1E880821`. Fixture `concave-asymmetric-plus-seeds-0.8.0.csv` SHA-256: `C47C8FADD957CFED82A9ED5FBE5DA9EA4CC156768B7619F3677DD037166B6733`.

## Three-lobe asymmetric radial boundary

`ConcaveFillSeedMatrixV080Tests.SeedsAcrossAsymmetricThreeLobeBoundaryAndReflexVerticesMatchPinnedRust` adds a six-vertex radial boundary with three unequal lobes and three reflex vertices. The 15-seed matrix covers interior lobes, exact reflexes, near-reflex inside/outside pairs, an exterior location, and a boundary vertex. Rust returns empty paths for all three exact reflex seeds and the outer east vertex; the near/outside cases vary from one to seven paths. C# matches all ordered output curves and 225 contour queries against the exact published archive fixture. Windows/MSVC Rust fixture regeneration is byte-identical. Native Linux output remains unverified.

## C-shape with three irregular holes

The existing C-shaped contour with three irregular holes has a 23-seed matrix: twelve seeds in the filled stem and lobes or near the holes/inner contour; six exact outer, reflex, or hole vertices; two in the open notch or beyond the boundary; and three inside individual holes. Each exact-baseline call returns `Some`; six produce empty path sets. The three hole-interior seeds return one path with 10, 10, and 11 curves. C# compares all ordered output curves, the merged graph, and eleven contour queries per seed. The matrix contains 3,776 fixture rows and its exact-archive generator regenerates byte-for-byte. Native Linux output for this expanded matrix remains unverified.

Generator SHA-256: `7359770BCA4801AB5D9C0AEEF8E19D05EF5A4BC56C623CDFADFA79FCF9A3618F`; Windows fixture SHA-256: `5F2F3CEB58EF817AEDD95E970E8695241BD662820E382CF064C7BAAC8467A437`.
