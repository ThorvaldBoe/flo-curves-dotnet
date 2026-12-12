# flo_curves 0.8.0 concave-fill source-test map

This map compares `tests/bezier/algorithms/fill_concave.rs` at the published 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` with the current versioned C# tests. The Rust file has seven behavioral tests after its two ray-cast helper tests. The C# suite has broader shape and oracle coverage, but several cases use different ray callbacks or seeds; those are behavioral coverage, not claims of line-for-line translation.

| Pinned Rust test | Current C# coverage | Assessment |
| --- | --- | --- |
| `fill_concave_circle` | `PathConcaveFillV080Tests.ConcaveCircleFloodFillPreservesPinnedRadius` | Same basic circle fill and radial-error contract, now with a Windows Rust oracle for all five ordered cubics and five contour queries. |
| `fill_concave_circle_offset` | `PathConcaveFillV080Tests.ConcaveCircleFloodFillPreservesPinnedRadius` and `ConcaveFillWithUnreachableOuterRaysSupportsOffsetStart` | Exact one-unit source offset seed and circle callback; all five ordered cubics and five contour queries compare against a Windows Rust oracle. |
| `fill_concave_doughnut` | `PathConcaveFillV080Tests.ConcaveDoughnutFloodFillReturnsSeparateOuterAndInnerLoops`; `PathConcaveFillIrregularV080Tests.ConcaveOuterWithTwoIrregularHolesMatchesPinnedRustOracle` | Two-loop and hole behavior are covered; the irregular-hole case is additionally compared against a Rust oracle. |
| `fill_doughnut_with_extra_holes` | `PathConcaveFillV080Tests.ConcaveDoughnutWithSparseRayHitsStillFindsBothLoops` | Matches the source callback condition (omit outer-circle hits when `abs(ray.x/ray.y) < 0.1` or `ray.y/ray.x < 0.1`), the `center + (60, 0)` seed, `with_step(1.0)`, two-loop result, and separate outer `<5` / inner `<2` radial bounds. |
| `fill_circle_without_escaping_gaps` | `PathConcaveFillV080Tests.FillCircleWithoutEscapingGapsMatchesPinnedSourceCallback` | Translates the source's enclosing/outer circles, vertical-ray omission rule, center seed, one-loop result, and 5-unit radial bound. |
| `fill_circle_without_escaping_gaps_offset` | `PathConcaveFillV080Tests.FillCircleWithoutEscapingGapsOffsetMatchesPinnedSourceCallback` | Same source callback with the exact `center + (50, 70)` seed and radial bound. |
| `fill_doughnut_without_escaping_gaps` | `PathConcaveFillV080Tests.FillDoughnutWithoutEscapingGapsMatchesPinnedSourceCallback` | Translates the source's three-circle callback, omitted outer hits on vertical rays, `(60, 0)` seed, two-loop result, and separate radial bounds. |

Additional version-specific cases compare fitted paths, graph topology, and sampled interior classification for asymmetric C/S shapes, a diagonal notch, narrow channels, opposed notches, multiple irregular holes, three-lobe holes, seed boundaries, and fill-step/error boundaries. See `PathConcaveFillIrregularV080Tests`, `ConcaveFillSeedBoundaryV080Tests`, `ConcaveFillStepBoundaryOracleV080Tests`, and the generator notes in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

No missing broad concave-fill behavior was confirmed in this source-test map. The source-specific gap-omission callback cases are now represented by tests that reproduce their ray callback rules and seeds. This map is not a complete API or behavior audit.
