# FLO-001 zero-width probe

This standalone diagnostic invokes the 0.8.0 `StrokePath` API once for an exactly linear horizontal, vertical, or diagonal cubic, or a constant cubic at `(2,3)` or `(0,0)`. It is intentionally outside the normal test suite for the cases where the Rust baseline produces no bounded geometry; the origin-centered constant case has a separate pinned regression.

Build with `dotnet build tools/Flo001ZeroWidthProbe/Flo001ZeroWidthProbe.csproj -c Release`, then run the resulting executable with one case name. Run it only in an externally time-limited process with a memory limit. The process prints `START` before calling the API and `DONE` only if the call returns.
