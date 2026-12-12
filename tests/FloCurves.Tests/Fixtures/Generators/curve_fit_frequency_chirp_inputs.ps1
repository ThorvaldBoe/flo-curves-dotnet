param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-frequency-chirp-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.25d
$sampleCount = 257
for ($index = 0; $index -lt $sampleCount; $index++) {
    $u = [double]$index / [double]($sampleCount - 1)
    $phase = 2d * $u + 8d * $u * $u
    $x = 100d * $u
    $y = 20d * [Math]::Sin(2d * [Math]::PI * $phase)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount increasing-frequency chirp samples to $absoluteOutput"