param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-dual-feature-mixed-density-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$sampleParameters = [System.Collections.Generic.List[double]]::new()

# Uniform coverage across the interval plus two denser bands around separate transitions.
for ($index = 0; $index -lt 85; $index++) {
    $sampleParameters.Add([double]$index / 84d)
}
for ($index = 0; $index -lt 86; $index++) {
    $fraction = [double]$index / 85d
    $sampleParameters.Add(0.30d + 0.10d * (2d * $fraction - 1d))
    $sampleParameters.Add(0.70d + 0.04d * (2d * $fraction - 1d))
}

$parameters = @($sampleParameters | Sort-Object -Unique)
if ($parameters.Count -ne 257) {
    throw "Expected 257 distinct parameters, got $($parameters.Count)"
}

$maxError = 0.25d
for ($index = 0; $index -lt $parameters.Count; $index++) {
    $u = $parameters[$index]
    $x = 200d * $u
    $y = 15d * [Math]::Tanh(28d * ($u - 0.30d)) - 9d * [Math]::Tanh(36d * ($u - 0.70d)) + 3d * [Math]::Sin(12d * [Math]::PI * $u)
    $rows.Add(('0,{0},{1},{2},{3}' -f $index, $maxError.ToString('R', $culture),
        $x.ToString('R', $culture), $y.ToString('R', $culture)))
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($parameters.Count) mixed-density samples around two localized transitions to $absoluteOutput"
