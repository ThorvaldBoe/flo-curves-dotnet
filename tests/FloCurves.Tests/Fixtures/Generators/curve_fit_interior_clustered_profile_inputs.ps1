param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-interior-clustered-profile-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.3d
$sampleCount = 257

for ($index = 0; $index -lt $sampleCount; $index++) {
    $t = [double]$index / [double]($sampleCount - 1)
    $v = 2d * $t - 1d
    $u = 0.5d + 0.5d * $v * [Math]::Abs($v)
    $x = 80d * $u + 1.75d * [Math]::Sin(14d * [Math]::PI * $u)
    $y = 21d * [Math]::Sin(2d * [Math]::PI * $u) + 8d * [Math]::Sin(34d * [Math]::PI * $u)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount interior-clustered samples to $absoluteOutput"
