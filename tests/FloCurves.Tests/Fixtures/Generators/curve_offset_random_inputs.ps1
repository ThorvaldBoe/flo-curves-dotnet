param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\curve-offset-random-inputs.csv')
)
$ErrorActionPreference = 'Stop'
$culture = [System.Globalization.CultureInfo]::InvariantCulture
$random = [System.Random]::new(260612)
function Next-Range([double]$minimum, [double]$maximum) {
    return $minimum + $random.NextDouble() * ($maximum - $minimum)
}
function F([double]$value) { return $value.ToString('R', $culture) }
$rows = [System.Collections.Generic.List[string]]::new()
for ($index = 0; $index -lt 48; $index++) {
    $mode = [Math]::Floor($index / 16)
    if ($mode -eq 0) {
        $points = @(for ($j = 0; $j -lt 8; $j++) { Next-Range -100 100 })
    } elseif ($mode -eq 1) {
        $x0 = Next-Range -100 100; $y0 = Next-Range -100 100
        $x3 = $x0 + (Next-Range 20 140); $y3 = Next-Range -100 100
        $points = @($x0,$y0,($x0 + (Next-Range -20 50)),($y0 + (Next-Range 40 180)),($x3 - (Next-Range -20 50)),($y3 + (Next-Range 40 180)),$x3,$y3)
    } else {
        $x0 = Next-Range -100 100; $x3 = $x0 + (Next-Range 20 140)
        $y0 = Next-Range -100 100; $y3 = Next-Range -100 100
        $points = @($x0,$y0,($x0 + (Next-Range 0 40)),($y0 + (Next-Range 40 180)),($x3 - (Next-Range 0 40)),($y3 - (Next-Range 40 180)),$x3,$y3)
    }
    $initial = Next-Range -10 10
    $final = Next-Range -10 10
    $fields = @([string]$index) + @($points | ForEach-Object { F $_ }) + @((F $initial), (F $final))
    $rows.Add(($fields -join ','))
}
$directory = Split-Path -Parent $OutputPath
New-Item -ItemType Directory -Force -Path $directory | Out-Null
[System.IO.File]::WriteAllLines($OutputPath, $rows, [System.Text.UTF8Encoding]::new($false))