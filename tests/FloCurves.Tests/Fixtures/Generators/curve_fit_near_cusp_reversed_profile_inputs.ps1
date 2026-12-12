param([string]$InputPath=(Join-Path $PSScriptRoot '..\curve-fit-near-cusp-profile-inputs.csv'),[string]$OutputPath=(Join-Path $PSScriptRoot '..\curve-fit-near-cusp-reversed-profile-inputs.csv'))
$ErrorActionPreference='Stop'
$rows=Import-Csv $InputPath | Sort-Object { [int]$_.index } -Descending
$output=[System.Collections.Generic.List[string]]::new(); $output.Add('case,index,max_error,x,y')
$index=0; foreach ($row in $rows) { $output.Add(('0,{0},{1},{2},{3}' -f $index,$row.max_error,$row.x,$row.y)); $index++ }
if ($index -ne 257) { throw 'Unexpected sample count' }
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath),$output,[Text.UTF8Encoding]::new($false))
