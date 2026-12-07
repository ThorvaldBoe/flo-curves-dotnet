param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-adversarial-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$script:state = [long]1732050807

function NextUnit {
    $script:state = ($script:state * 48271) % 2147483647
    return [double]$script:state / 2147483647d
}

function FormatNumber([double] $Value) {
    return $Value.ToString('R', $culture)
}

$scales = @(1e-8, 1e-4, 1d, 1e4, 1e8)
$errorFractions = @(0.0005d, 0.002d, 0.01d, 0.04d)

for ($caseId = 0; $caseId -lt 60; $caseId++) {
    $mode = $caseId % 4
    $count = 15 + (($caseId * 11) % 30)
    $scale = $scales[[int](($caseId / 4) % $scales.Length)]
    $maxError = $scale * $errorFractions[[int](($caseId / 3) % $errorFractions.Length)]
    $offsetMode = [int](($caseId / 20) % 3)
    $offset = switch ($offsetMode) {
        0 { 0d }
        1 { $scale * 1e6 }
        default { -$scale * 1e8 }
    }
    $previousX = 0d
    $previousY = 0d

    for ($index = 0; $index -lt $count; $index++) {
        $u = [double]$index / [double]($count - 1)
        $noise = (NextUnit * 2d) - 1d
        switch ($mode) {
            0 {
                if ($u -lt 0.5d) { $shapeX = 4d * $u } else { $shapeX = 4d * (1d - $u) }
                $shapeY = 2d * $u + 0.01d * $noise
            }
            1 {
                $centered = 2d * $u - 1d
                $shapeX = 10d * $u
                $shapeY = 4d * $centered * $centered * $centered + 0.02d * $noise
            }
            2 {
                $shapeX = 10d * $u
                $shapeY = 0.02d * $noise
            }
            default {
                $shapeX = 10d * $u + 0.15d * [Math]::Sin(8d * [Math]::PI * $u)
                $shapeY = 5d * $u * (1d - $u) + 0.03d * $noise
            }
        }

        $x = $offset + $scale * $shapeX
        $y = -0.375d * $offset + $scale * $shapeY
        if ($mode -eq 3 -and $index -gt 0 -and ($index % 9) -eq 8) {
            $x = $previousX
            $y = $previousY
        }

        $rows.Add(('{0},{1},{2},{3},{4}' -f $caseId, $index, (FormatNumber $maxError), (FormatNumber $x), (FormatNumber $y)))
        $previousX = $x
        $previousY = $y
    }
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($rows.Count - 1) samples across 60 adversarial curve-fitting cases to $absoluteOutput"
