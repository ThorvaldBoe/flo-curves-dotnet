# flo-curves-dotnet

Independent C# porting project for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves).

The target preserves two Rust behavior baselines: 0.3.1 and the 0.8.0 crate release source commit. The port covers coordinate, line, Bézier, path arithmetic and graph, rasterization, and vectorization APIs across the two versioned namespaces. The full .NET 8 Windows suite passes 1,567 tests. Offline Linux last passed 1,565 tests before two 0.3.1 fitting-contract cases were added; those cases and the full suite now pass on Windows. This is substantial but incomplete parity work: macOS and remaining source/API gaps are still under review. This is substantial but incomplete parity work: macOS and remaining source/API gaps are still under review. See [PORTING_PLAN.md](PORTING_PLAN.md) for pinned commits, known version differences, licensing evidence, QA scope, and milestones. A partial pinned-source API comparison is in [docs/API_DIFFERENCES.md](docs/API_DIFFERENCES.md).

License profile: Apache-2.0. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
