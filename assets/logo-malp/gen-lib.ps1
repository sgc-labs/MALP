# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
# Shared helpers for build-maps.ps1 (dot-sourced). A drawing is a char[][] grid; see build-maps.ps1 for the letters.
function New-Canvas([int]$n, [char]$c = '.') { $g = New-Object 'char[][]' $n; for ($y = 0; $y -lt $n; $y++) { $g[$y] = ([string]$c * $n).ToCharArray() }; , $g }
function Copy-Grid($g) { $n = $g.Count; $o = New-Object 'char[][]' $n; for ($y = 0; $y -lt $n; $y++) { $o[$y] = [char[]]$g[$y].Clone() }; , $o }

# Fraction of pixel (x,y) inside the health dot's clear disc (r 4.4 at (12.2,12.2) on the 16 grid), by 8 x 8 supersampling.
function Get-CutCover([int]$n, [int]$x, [int]$y) {
    $s = $n / 16.0; $cx = 12.2 * $s; $cy = 12.2 * $s; $r = 4.4 * $s; $hit = 0
    for ($i = 0; $i -lt 8; $i++) { for ($j = 0; $j -lt 8; $j++) {
        $px = $x + ($i + 0.5) / 8; $py = $y + ($j + 0.5) / 8
        if ((($px - $cx) * ($px - $cx) + ($py - $cy) * ($py - $cy)) -lt $r * $r) { $hit++ } } }
    $hit / 64.0
}
# Distance from the dot centre to the nearest point of pixel (x,y), in pixels.
function Get-CutGap([int]$n, [int]$x, [int]$y) {
    $s = $n / 16.0; $cx = 12.2 * $s; $cy = 12.2 * $s
    $nx = [math]::Max([double]$x, [math]::Min($cx, [double]($x + 1))); $ny = [math]::Max([double]$y, [math]::Min($cy, [double]($y + 1)))
    [math]::Sqrt(($nx - $cx) * ($nx - $cx) + ($ny - $cy) * ($ny - $cy)) - 4.4 * $s
}

# One readings drawing.
#   bg     background char ('.' tray, 'K' tile)          start  first pair of the 2 px trace (x,y): pixels (x,y),(x+1,y)
#   steps  'u'/'d' per step; every step moves x+1 and y-1 (u) or y+1 (d), so turns get the 4-wide row of a pixel zigzag
#   cap    extra trace pixels (the start's end cap)        body   x, y, size; cut = top-right corner cut (bool)
#   ant    antenna pixels @(x,y,char)                       area   xmin, xmax, bot (scriptblock x -> last row), clear (skip dot cut-out)
#   put    pixels set last @(x,y,char)                     clr    pixels cleared last @(x,y)
function New-Readings([int]$n, [hashtable]$o) {
    $bg = if ($o.bg) { [char]$o.bg } else { [char]'.' }
    $g = if ($o.base) { Copy-Grid $o.base } else { New-Canvas $n $bg }
    $mark = { param($c) "$c" -cmatch '^[OWSL]$' }
    # body
    $b = $o.body
    for ($y = $b[1]; $y -lt $b[1] + $b[2]; $y++) { for ($x = $b[0]; $x -lt $b[0] + $b[2]; $x++) {
        # only the top-right corner may be cut (the chamfer where the antenna leaves); the other three stay square
        $tr = ($x -eq $b[0] + $b[2] - 1) -and ($y -eq $b[1])
        if (-not ($b[3] -and $tr)) { $g[$y][$x] = 'W' } } }
    # trace
    $x = $o.start[0]; $y = $o.start[1]; $pairs = @(, @($x, $y))
    foreach ($d in $o.steps.ToCharArray()) { $x++; if ($d -eq 'u') { $y-- } else { $y++ }; $pairs += , @($x, $y) }
    foreach ($p in $pairs) { $g[$p[1]][$p[0]] = 'O'; if ($p[0] + 1 -lt $n) { $g[$p[1]][$p[0] + 1] = 'O' } }
    foreach ($p in $o.cap) { $g[$p[1]][$p[0]] = 'O' }
    foreach ($p in $o.ant) { $g[$p[1]][$p[0]] = [char]$p[2] }
    # area: below the trace with a clear pixel between them, even diagonally
    $a = $o.area
    for ($x = $a.xmin; $x -le $a.xmax; $x++) {
        $top = -1
        for ($xx = $x - 1; $xx -le $x + 1; $xx++) { if ($xx -lt 0 -or $xx -ge $n) { continue }
            for ($yy = 0; $yy -lt $n; $yy++) { if (& $mark $g[$yy][$xx]) { if ($yy -gt $top) { $top = $yy } } } }
        $top += 2; if ($a['top']) { $top = [math]::Max($top, [int](& $a.top $x)) }
        $bot = & $a.bot $x
        for ($y = $top; $y -le $bot; $y++) {
            if ($y -lt 0 -or $y -ge $n -or $g[$y][$x] -ne $bg) { continue }
            if ($a['clear'] -eq $true -and (Get-CutGap $n $x $y) -lt 0) { continue }
            $g[$y][$x] = 'B' } }
    foreach ($p in $o.clr) { $g[$p[1]][$p[0]] = $bg }
    foreach ($p in $o.put) { $g[$p[1]][$p[0]] = [char]$p[2] }
    , $g
}
function Swap($g, [hashtable]$map) { $n = $g.Count; $o = Copy-Grid $g; for ($y = 0; $y -lt $n; $y++) { for ($x = 0; $x -lt $n; $x++) {
    $c = [string]$g[$y][$x]; if ($map.ContainsKey($c)) { $o[$y][$x] = [char]$map[$c] } } }; , $o }
function Cut($g, [int[]]$cut) { $n = $g.Count; for ($i = 0; $i -lt $cut.Count; $i++) { for ($j = 0; $j -lt $cut[$i]; $j++) {
    $g[$i][$j] = '.'; $g[$i][$n-1-$j] = '.'; $g[$n-1-$i][$j] = '.'; $g[$n-1-$i][$n-1-$j] = '.' } } }
function Save($g, [string]$path) { Set-Content -Path $path -Value ($g | ForEach-Object { '|' + (-join $_) + '|' }) }
# Lists every mark pixel the dot's clear disc touches (tray drawings).
function Test-Cut($g, [string]$name) {
    $n = $g.Count; $hits = @(); $near = $null
    for ($y = 0; $y -lt $n; $y++) { for ($x = 0; $x -lt $n; $x++) { if ($g[$y][$x] -ne '.') {
        $c = Get-CutCover $n $x $y; if ($c -gt 0) { $hits += "($x,$y) $($g[$y][$x]) $([math]::Round($c*100))%" }
        $d = Get-CutGap $n $x $y; if (-not $near -or $d -lt $near[0]) { $near = @($d, "($x,$y) $($g[$y][$x])") } } } }
    "{0}: cleared {1}; nearest {2}, {3:0.00} px outside" -f $name, $(if ($hits) { $hits -join ', ' } else { 'none' }), $near[1], $near[0]
}
