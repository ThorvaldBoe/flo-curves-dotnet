# flo-curves-dotnet

Independent C# porting project for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves).

The target preserves two Rust behavior baselines: 0.3.1 and the 0.8.0 crate release source commit. The port covers coordinate, line, Bézier, path arithmetic and graph, rasterization, and vectorization APIs across the two versioned namespaces. As of 2026-12-11, the full Windows and network-disabled Linux .NET 8 Release suites both pass 1,899/1,899 with no skips; the parity code baseline is `a260c87`. The Phase 1 issue inventory is complete; 13 parity notes are tracked, with 7 still open and 6 resolved. Overall parity is roughly estimated at 88%, with macOS output and broader source/API behavior checks remaining. The H-bridge and asymmetric three-lobe fills have host-specific Linux Rust fixtures for sub-tolerance rounding; the 0.8.0 clockwise loop fitter has a host-specific Linux oracle; and the FLO-011 max-ULP path oracle matches byte-for-byte on Linux. See [PORTING_PLAN.md](PORTING_PLAN.md) for pinned commits, known version differences, licensing evidence, QA scope, and milestones. A partial pinned-source API comparison is in [docs/API_DIFFERENCES.md](docs/API_DIFFERENCES.md).

License profile: Apache-2.0. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
