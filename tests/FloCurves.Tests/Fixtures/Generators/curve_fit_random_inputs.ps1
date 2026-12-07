param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-random-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$script:state = [long]260612

function NextUnit {
    $script:state = ($script:state * 48271) % 2147483647
    return [double]$script:state / 2147483647d
}

function FormatNumber([double] $Value) {
    return $Value.ToString('R', $culture)
}

$scales = @(0.01d, 0.1d, 1d, 10d, 100d)
$errors = @(0.02d, 0.05d, 0.12d)

for ($caseId = 0; $caseId -lt 48; $caseId++) {
    $mode = $caseId % 6
    $count = 12 + (($caseId * 37) % 85)
    $scale = $scales[[int](($caseId / 8) % $scales.Length)]
    $maxError = $scale * $errors[[int](($caseId / 3) % $errors.Length)]
    $offsetX = (($caseId % 3) - 1) * $scale * 128d
    $offsetY = -0.37d * $offsetX
    $walkX = 0d
    $walkY = 0d
    $previousX = 0d
    $previousY = 0d

    for ($index = 0; $index -lt $count; $index++) {
        $u = [double]$index / [double]($count - 1)
        $noise = (NextUnit * 2d) - 1d
        switch ($mode) {
            0 {
                $x = $offsetX + $scale * 100d * $u
                $y = $offsetY + $scale * (45d * $u * (1d - $u) * (2d * $u - 1d) + 4d * $noise)
            }
            1 {
                $walkX += 3d + 2d * $noise
                $walkY += (NextUnit * 2d - 1d) * 12d
                $x = $offsetX + $scale * $walkX
                $y = $offsetY + $scale * $walkY
            }
            2 {
                if ($u -le 0.5d) { $loopX = 200d * $u } else { $loopX = 200d * (1d - $u) }
                $x = $offsetX + $scale * $loopX
                $y = $offsetY + $scale * (100d * $u + 8d * $noise)
            }
            3 {
                $centered = 2d * $u - 1d
                $x = $offsetX + $scale * 100d * $u
                $y = $offsetY + $scale * (80d * $centered * $centered * $centered + 2d * $noise)
            }
            4 {
                $alternating = if (($index % 2) -eq 0) { -25d } else { 25d }
                $x = $offsetX + $scale * 100d * $u
                $y = $offsetY + $scale * ($alternating + 3d * $noise)
            }
            default {
                if (($index % 7) -eq 6 -and $index -gt 0) {
                    $x = $previousX
                    $y = $previousY
                } else {
                    $x = $offsetX + $scale * 100d * $u
                    $y = $offsetY + $scale * (30d * $u * (1d - $u) + 6d * $noise)
                }
            }
        }

        $rows.Add(('{0},{1},{2},{3},{4}' -f $caseId, $index, (FormatNumber $maxError), (FormatNumber $x), (FormatNumber $y)))
        $previousX = $x
        $previousY = $y
    }
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($rows.Count - 1) points across 48 curve-fitting cases to $absoluteOutput"
