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
# Keep the original 48-case seed corpus stable. Add 16 deterministic cases that
# vary scale and translation to stress offset calculations across coordinate ranges.
$random = [System.Random]::new(260613)
$scales = @(0.125, 1, 8, 64)
for ($localIndex = 0; $localIndex -lt 16; $localIndex++) {
    $scale = $scales[[Math]::Floor($localIndex / 4)]
    $shape = $localIndex % 4
    $translation = switch ($localIndex % 4) {
        0 { 0.0 }
        1 { 10000.0 }
        2 { -10000.0 }
        default { 100000.0 }
    }
    $x0 = $translation + (Next-Range (-$scale) $scale)
    $y0 = $translation + (Next-Range (-$scale) $scale)
    $x3 = $translation + (Next-Range (-$scale) $scale)
    $y3 = $translation + (Next-Range (-$scale) $scale)
    if ($shape -eq 0) {
        $points = @($x0,$y0,($translation + (Next-Range (-$scale) $scale)),($translation + (Next-Range (-$scale) $scale)),
            ($translation + (Next-Range (-$scale) $scale)),($translation + (Next-Range (-$scale) $scale)),$x3,$y3)
    } elseif ($shape -eq 1) {
        $points = @($x0,$y0,($x0 + (Next-Range (-0.5 * $scale) (0.5 * $scale))),($y0 + (Next-Range (0.25 * $scale) $scale)),
            ($x3 + (Next-Range (-0.5 * $scale) (0.5 * $scale))),($y3 + (Next-Range (0.25 * $scale) $scale)),$x3,$y3)
    } elseif ($shape -eq 2) {
        $points = @($x0,$y0,($x0 + (Next-Range (-0.25 * $scale) (0.5 * $scale))),($y0 + (Next-Range (0.25 * $scale) $scale)),
            ($x3 - (Next-Range (-0.25 * $scale) (0.5 * $scale))),($y3 - (Next-Range (0.25 * $scale) $scale)),$x3,$y3)
    } else {
        $points = @($x0,$y0,($x0 + (Next-Range 0 ($scale / 3))),($y0 + (Next-Range (-0.02 * $scale) (0.02 * $scale))),
            ($x3 - (Next-Range 0 ($scale / 3))),($y3 + (Next-Range (-0.02 * $scale) (0.02 * $scale))),$x3,$y3)
    }
    $initial = Next-Range (-0.1 * $scale) (0.1 * $scale)
    $final = Next-Range (-0.1 * $scale) (0.1 * $scale)
    $index = 48 + $localIndex
    $fields = @([string]$index) + @($points | ForEach-Object { F $_ }) + @((F $initial), (F $final))
    $rows.Add(($fields -join ','))
}
$directory = Split-Path -Parent $OutputPath
New-Item -ItemType Directory -Force -Path $directory | Out-Null
[System.IO.File]::WriteAllLines($OutputPath, $rows, [System.Text.UTF8Encoding]::new($false))
