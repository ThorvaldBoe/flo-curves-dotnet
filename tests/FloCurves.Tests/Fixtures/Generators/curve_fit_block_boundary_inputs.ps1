param(
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-block-boundary-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('case,index,max_error,x,y')
$sampleCounts = @(99, 100, 101, 199, 200, 201)
$maxError = 0.4d

for ($caseId = 0; $caseId -lt $sampleCounts.Count; $caseId++) {
    $sampleCount = $sampleCounts[$caseId]
    for ($index = 0; $index -lt $sampleCount; $index++) {
        $u = [double]$index / [double]($sampleCount - 1)
        $x = 100d * $u
        $y = 40d * $u * (1d - $u) + 5d * $u * (1d - 2d * $u) * (1d - $u)
        $rows.Add(('{0},{1},{2},{3},{4}' -f $caseId, $index, $maxError.ToString('R', $culture),
            $x.ToString('R', $culture), $y.ToString('R', $culture)))
    }
}

$absoluteOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($absoluteOutput)) | Out-Null
[IO.File]::WriteAllLines($absoluteOutput, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote sample-count boundary cases $($sampleCounts -join ', ') to $absoluteOutput"
