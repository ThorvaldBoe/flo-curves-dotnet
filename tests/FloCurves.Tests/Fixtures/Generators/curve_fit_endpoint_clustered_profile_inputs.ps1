param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-endpoint-clustered-profile-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.35d
$sampleCount = 257

for ($index = 0; $index -lt $sampleCount; $index++) {
    $t = [double]$index / [double]($sampleCount - 1)
    if ($index -eq 0) { $u = 0d }
    elseif ($index -eq $sampleCount - 1) { $u = 1d }
    else { $u = (1d - [Math]::Cos([Math]::PI * $t)) / 2d }

    $x = 100d * $u + 1.25d * [Math]::Sin(16d * [Math]::PI * $u)
    $y = 24d * [Math]::Sin(2d * [Math]::PI * $u) + 7d * [Math]::Sin(42d * [Math]::PI * $u)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount endpoint-clustered samples to $absoluteOutput"
