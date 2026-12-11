param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-near-cusp-profile-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.15d
$sampleCount = 257

for ($index = 0; $index -lt $sampleCount; $index++) {
    $s = 2d * [double]$index / [double]($sampleCount - 1) - 1d
    $q = [Math]::Sign($s) * [Math]::Pow([Math]::Abs($s), 2d)
    $x = 100d * $q * $q
    $y = 100d * $q * $q * $q
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount unevenly sampled points around a semicubical cusp to $absoluteOutput"
