param(
    [string] $InputPath = (Join-Path $PSScriptRoot '..\curve-fit-adversarial-inputs.csv'),
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-adversarial-reversed-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$inputPath = [IO.Path]::GetFullPath($InputPath)
$outputPath = [IO.Path]::GetFullPath($OutputPath)
$source = [IO.File]::ReadAllLines($inputPath)
if ($source.Length -lt 2 -or $source[0] -ne 'case,index,max_error,x,y') {
    throw "Unexpected curve-fit input header or empty input: $inputPath"
}

$groups = [System.Collections.Generic.SortedDictionary[int,System.Collections.Generic.List[object]]]::new()
foreach ($line in $source | Select-Object -Skip 1) {
    $fields = $line.Split(',')
    if ($fields.Length -ne 5) { throw "Malformed source row: $line" }
    $caseId = [int]$fields[0]
    $pointId = [int]$fields[1]
    if (-not $groups.ContainsKey($caseId)) {
        $groups.Add($caseId, [System.Collections.Generic.List[object]]::new())
    }
    $groups[$caseId].Add([pscustomobject]@{ PointId = $pointId; Fields = $fields })
}

$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add($source[0])
foreach ($entry in $groups.GetEnumerator()) {
    $ordered = @($entry.Value | Sort-Object PointId -Descending)
    for ($index = 0; $index -lt $ordered.Count; $index++) {
        $fields = $ordered[$index].Fields
        $rows.Add(('{0},{1},{2},{3},{4}' -f $entry.Key, $index, $fields[2], $fields[3], $fields[4]))
    }
}

[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outputPath)) | Out-Null
[IO.File]::WriteAllLines($outputPath, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($groups.Count) reversed cases and $($rows.Count - 1) samples to $outputPath"