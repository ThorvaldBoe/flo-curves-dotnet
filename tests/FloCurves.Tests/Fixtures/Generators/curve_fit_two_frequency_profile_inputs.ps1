param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-two-frequency-profile-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.5d
$sampleCount = 257

for ($index = 0; $index -lt $sampleCount; $index++) {
    $u = [double]$index / [double]($sampleCount - 1)
    $x = 100d * $u + 2d * [Math]::Sin(10d * [Math]::PI * $u)
    $y = 30d * [Math]::Sin(2d * [Math]::PI * $u) + 7d * [Math]::Sin(24d * [Math]::PI * $u)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($sampleCount) samples in a two-frequency profile to $absoluteOutput"
