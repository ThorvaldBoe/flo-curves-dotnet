param(
    [string] $InputPath = (Join-Path $PSScriptRoot '..\curve-fit-dual-feature-mixed-density-inputs.csv'),
    [string] $OutputPath = (Join-Path $PSScriptRoot '..\curve-fit-dual-feature-reversed-inputs.csv')
)

$ErrorActionPreference = 'Stop'
$culture = [Globalization.CultureInfo]::InvariantCulture
$inputPath = [IO.Path]::GetFullPath($InputPath)
$outputPath = [IO.Path]::GetFullPath($OutputPath)
$source = [IO.File]::ReadAllLines($inputPath)
if ($source.Length -ne 258 -or $source[0] -ne 'case,index,max_error,x,y') {
    throw "Expected a header and 257 source samples in $inputPath"
}

$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add($source[0])
for ($index = 0; $index -lt 257; $index++) {
    $fields = $source[257 - $index].Split(',')
    if ($fields.Length -ne 5 -or $fields[0] -ne '0') {
        throw "Unexpected source row at reversed index $index"
    }
    $rows.Add(('0,{0},{1},{2},{3}' -f $index, $fields[2], $fields[3], $fields[4]))
}

[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outputPath)) | Out-Null
[IO.File]::WriteAllLines($outputPath, $rows, [Text.UTF8Encoding]::new($false))
Write-Output "Wrote 257 reversed mixed-density samples to $outputPath"