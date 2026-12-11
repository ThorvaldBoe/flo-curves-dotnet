param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-threshold-boundary-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$thresholds = @(0.0011d, 0.0012d, 0.0024d, 0.0025d, 0.024d, 0.026d, 0.056d, 0.058d)

for ($case = 0; $case -lt $thresholds.Count; $case++) {
    for ($index = 0; $index -lt 9; $index++) {
        $x = [double]$index
        $y = 0.08d * $index * $index + 0.003d * $index * $index * $index
        $rows.Add(($case.ToString($culture) + ',' + $index.ToString($culture) + ',' +
            $thresholds[$case].ToString('R', $culture) + ',' + $x.ToString('R', $culture) + ',' + $y.ToString('R', $culture)))
    }
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote 9 polynomial samples at $($thresholds.Count) fit thresholds to $absoluteOutput"
