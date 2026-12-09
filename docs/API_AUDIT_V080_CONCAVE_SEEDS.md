# flo_curves 0.8.0 concave-fill seed-position boundary

This focused differential varies the start point passed to `flood_fill_concave` for the same exact L-shaped polygon. The six seeds include the ordinary interior point, positions one thousandth of a unit to either side of the reflex corner, points near two exterior boundaries, and a point near the far end of the upper arm.

The exact published 0.8.0 source returns one path in every case, but its fitted curve counts vary by seed: 18, 10, 17, 18, 19, and 18. The C# test compares every ordered cubic control and endpoint plus seven `PathContour` topology queries per seed. This pins seed-dependent tracing behavior; it does not claim complete coverage of arbitrary seed positions or all concave boundaries.

The oracle uses source commit `59e235e20cf1d2de919d257a9eead53f49671128` from published archive SHA-256 `09185b48758f5ae32e6927210f428dfa9ba5810e389562a8c7d653bc94337841`, with roots 0.0.8. Generator: `concave_start_boundary_oracle_080.rs`; fixture SHA-256: `7AA81B09A27D332BD883D2C06CAAC14F059EBEEC4C09913737842BBCC3E10B94`.
