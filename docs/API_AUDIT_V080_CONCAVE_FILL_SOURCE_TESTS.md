# flo_curves 0.8.0 concave-fill source-test map

This map compares `tests/bezier/algorithms/fill_concave.rs` at the published 0.8.0 source commit `59e235e20cf1d2de919d257a9eead53f49671128` with the current versioned C# tests. The Rust file has seven behavioral tests after its two ray-cast helper tests. The C# suite has broader shape and oracle coverage, but several cases use different ray callbacks or seeds; those are behavioral coverage, not claims of line-for-line translation.

| Pinned Rust test | Current C# coverage | Assessment |
| --- | --- | --- |
| `fill_concave_circle` | `PathConcaveFillV080Tests.ConcaveCircleFloodFillPreservesPinnedRadius` | Same basic circle fill and radial-error contract. |
| `fill_concave_circle_offset` | `PathConcaveFillV080Tests.ConcaveCircleFloodFillPreservesPinnedRadius` and `ConcaveFillWithUnreachableOuterRaysSupportsOffsetStart` | Offset seed is exercised, but the latter uses a callback with unreachable outer rays rather than the exact source circle callback. |
| `fill_concave_doughnut` | `PathConcaveFillV080Tests.ConcaveDoughnutFloodFillReturnsSeparateOuterAndInnerLoops`; `PathConcaveFillIrregularV080Tests.ConcaveOuterWithTwoIrregularHolesMatchesPinnedRustOracle` | Two-loop and hole behavior are covered; the irregular-hole case is additionally compared against a Rust oracle. |
| `fill_doughnut_with_extra_holes` | `PathConcaveFillV080Tests.ConcaveDoughnutWithSparseRayHitsStillFindsBothLoops` | Similar sparse-hit behavior, but not the exact callback condition or `with_step(1.0)` setup from the source test. |
| `fill_circle_without_escaping_gaps` | `PathConcaveFillV080Tests.ConcaveFillWithUnreachableOuterRaysKeepsOnlyTheReachableCircle` | Covers omitted/unreachable ray hits and a single reachable loop with a different callback setup. |
| `fill_circle_without_escaping_gaps_offset` | `PathConcaveFillV080Tests.ConcaveFillWithUnreachableOuterRaysSupportsOffsetStart` | Covers a non-central seed and unreachable outer rays; not an exact reproduction of the source's direction-dependent omitted-hit callback. |
| `fill_doughnut_without_escaping_gaps` | `PathConcaveFillV080Tests.ConcaveDoughnutWithUnreachableOuterRaysKeepsInnerAndOuterLoops` | Covers retained inner and outer loops with unreachable outer rays; callback and seed details differ from the source. |

Additional version-specific cases compare fitted paths, graph topology, and sampled interior classification for asymmetric C/S shapes, a diagonal notch, narrow channels, opposed notches, multiple irregular holes, three-lobe holes, seed boundaries, and fill-step/error boundaries. See `PathConcaveFillIrregularV080Tests`, `ConcaveFillSeedBoundaryV080Tests`, `ConcaveFillStepBoundaryOracleV080Tests`, and the generator notes in `tests/FloCurves.Tests/Fixtures/Generators/README.md`.

No missing broad concave-fill behavior was confirmed in this source-test map. Exact source callback/seed differentials for the two gap-omission callbacks remain a possible follow-up; current tests should not be described as exact reproductions of those cases. This map is not a complete API or behavior audit.
