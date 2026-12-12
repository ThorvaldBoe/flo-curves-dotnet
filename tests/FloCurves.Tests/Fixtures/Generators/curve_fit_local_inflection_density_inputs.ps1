param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-local-inflection-density-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$maxError = 0.15d
$sampleCount = 257
$alpha = 0.035d
$sharpness = 24d
$normalizer = 1d - $alpha * ([Math]::Tanh($sharpness / 2d) - [Math]::Tanh(-$sharpness / 2d))

for ($index = 0; $index -lt $sampleCount; $index++) {
    $s = [double]$index / [double]($sampleCount - 1)
    $u = ($s - $alpha * ([Math]::Tanh($sharpness * ($s - 0.5d)) - [Math]::Tanh(-$sharpness / 2d))) / $normalizer
    $x = 100d * $u
    $y = 40d * [Math]::Tanh(18d * ($u - 0.5d))
    $rows.Add(('0,{0},{1},{2},{3}' -f $index,
        $maxError.ToString('R', $culture), $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $sampleCount samples around one smooth inflection with a localized parameter-density transition to $absoluteOutput"
