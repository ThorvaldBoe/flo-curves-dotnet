# flo-curves-dotnet

Independent C# porting project for [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves).

The target preserves two Rust behavior baselines: 0.3.1 and the 0.8.0 crate release source commit. The port now covers coordinate, line, Bézier, path arithmetic and graph, rasterization, and vectorization APIs across the two versioned namespaces. The full C# suite passes 1,350 tests on Windows and offline Linux (.NET 8); Linux validation runs in an isolated Docker container with network access disabled. This is substantial but incomplete parity work: macOS and remaining source/API gaps are still under review. See [PORTING_PLAN.md](PORTING_PLAN.md) for pinned commits, known version differences, licensing evidence, QA scope, and milestones. A partial pinned-source API comparison is in [docs/API_DIFFERENCES.md](docs/API_DIFFERENCES.md).

License profile: Apache-2.0. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
