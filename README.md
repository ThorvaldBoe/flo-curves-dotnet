# FloCurves.NET

An independent .NET 10 port of [Logicalshift/flo_curves](https://github.com/Logicalshift/flo_curves). The library provides coordinate, line, Bézier, path arithmetic, rasterization, and vectorization APIs.

## Package status

The candidate package is `FloCurves.NET 0.1.0-preview.1`. It has been built and validated from the coordinated local NuGet feed, but has not been published to nuget.org yet.

Planned package reference:

```xml
<PackageReference Include="FloCurves.NET" Version="0.1.0-preview.1" />
```

## Quick start: fit a cubic Bézier path

The shared VisionCortex/VTracer consumer surface uses the published flo_curves 0.8.1 fitting behavior:

```csharp
using FloCurves;
using FloCurves.Geometry;
using FloCurves.V0_8_1.Bezier;

Coord2[] points =
[
    new(0, 0),
    new(1, 1),
    new(2, 0)
];

var curves = CurveFitting.FitCurveCubic(
    points,
    startTangent: new Coord2(1, 1),
    endTangent: new Coord2(1, -1),
    maxError: 0.1);
```

The port keeps the 0.3.1 and 0.8.0 source baselines in versioned namespaces for compatibility and comparison. The consumer-required 0.8.1 fitting API is exposed in `FloCurves.V0_8_1`. Behavior differences and known parity limits are recorded in the [API audits](https://github.com/ThorvaldBoe/flo-curves-dotnet/tree/main/docs) and [third-party notices](https://github.com/ThorvaldBoe/flo-curves-dotnet/blob/main/THIRD_PARTY_NOTICES.md).

## Build and validate from source

```powershell
dotnet test FloCurves.slnx --configuration Release
```

The current Release suite passes 1,969 tests on .NET 10. The extensive parity notes and historical .NET 8 snapshots are kept in the [porting plan](https://github.com/ThorvaldBoe/flo-curves-dotnet/blob/main/PORTING_PLAN.md).

Package license expression: `Apache-2.0 AND BSD-2-Clause`. The BSD-2-Clause notice applies to adapted root-solving routines and is included in the package. See [LICENSE](https://github.com/ThorvaldBoe/flo-curves-dotnet/blob/main/LICENSE) and [third-party notices](https://github.com/ThorvaldBoe/flo-curves-dotnet/blob/main/THIRD_PARTY_NOTICES.md).
