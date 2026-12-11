param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-nonuniform-profile-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.35d
$sampleCount = 257

for ($index = 0; $index -lt $sampleCount; $index++) {
    $t = [double]$index / [double]($sampleCount - 1)
    $u = [Math]::Pow($t, 2d)
    $x = 100d * $u + 1.5d * [Math]::Sin(12d * [Math]::PI * $u)
    $y = 25d * [Math]::Sin(2d * [Math]::PI * $u) + 6d * [Math]::Sin(38d * [Math]::PI * $u)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount nonuniformly sampled points to $absoluteOutput"
