# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
# Writes every hand-hinted pixel map in src\ and turns each into a crisp SVG (pixelmap-to-svg.ps1).
#   tray dark   O upload trace, B download area, W probe body (#F2F4F6), S antenna mast (#A3A9AF)      -> mark-N.svg
#   tray light  same pixels, W -> D (#2B3037), S -> L (#6B737C)                                     -> mark-N-light.svg
#   tray mono   every mark pixel -> # (currentColor)                                                -> mark-mono-N.svg
#   .ico entry  on a dark tile K, corners cut, faint stars                                          -> mark-N-tile.svg (16, 20, 24), mark-32.svg
#
# The drawings are built by New-Readings (gen-lib.ps1) from a few hand-picked numbers per size, then fixed pixel by pixel:
#   trace  a 2 px pixel zigzag: one pair of pixels per step, each step one right and one up or down, so every turn gets the
#          4-wide row a hand-drawn zigzag has. It starts at the left edge with a 1 px cap below the first pair and ends in
#          the probe's lower-left corner.
#   area   the download wedge: everything below the trace with one clear pixel between them (diagonals included), above a
#          45 degree ramp and left of a right edge; on the tray maps every pixel the health dot's cut-out would touch is
#          left out, so the dot clears nothing (Test-Cut below proves it).
#   probe  a light square body (4 x 4 at 16, 5 x 5 at 20, 6 x 6 at 24; at 20 and 24 only the top-right pixel is cut, and it is the antenna's first pixel, the large icon's chamfer; never all four corners, which read as a ball on a stick), and a 1 px muted antenna going
#          diagonally out of its top-right corner toward the tile corner.
# At 32 the trace has two peaks (as mark.svg), the wedge becomes mark.svg's band (its bottom edge lifts to the right and it runs on
# under the probe), the body is a 6 x 6 square whose top-right corner is a slate collar pixel (mark.svg's chamfer and collar),
# and the antenna is a plain 3 px diagonal (no tip, as mark.svg's mast has no ball).
param([string]$Dir = $PSScriptRoot)
. (Join-Path $Dir 'gen-lib.ps1')
$src = Join-Path $Dir 'src'; New-Item -ItemType Directory -Force $src | Out-Null
$conv = Join-Path $Dir 'pixelmap-to-svg.ps1'
function Diag([int]$x, [int]$y, [int]$len, [char]$c = 'S') { $o = @(); for ($i = 0; $i -lt $len; $i++) { $o += , @(($x + $i), ($y - $i), $c) }; , $o }

# ---- tray drawings (no tile, edge to edge) ----
$tray = @{
  16 = New-Readings 16 @{ body = @(9, 3, 4, $false); start = @(0, 8); steps = 'uuuddduu'; cap = @(, @(0, 9)); ant = (Diag 13 2 3)
                          area = @{ xmin = 0; xmax = 6; top = { param($x) 15 - $x }; bot = { 15 }; clear = $true } }
  20 = New-Readings 20 @{ body = @(11, 4, 5, $true); start = @(0, 12); steps = 'uuuuddduuu'; cap = @(, @(0, 13)); ant = (Diag 15 4 4)
                          area = @{ xmin = 0; xmax = 8; top = { param($x) 19 - $x }; bot = { 19 }; clear = $true } }
  24 = New-Readings 24 @{ body = @(13, 5, 6, $true); start = @(0, 15); steps = 'uuuuudddduuu'; cap = @(, @(0, 16)); ant = (Diag 18 5 4)
                          area = @{ xmin = 0; xmax = 10; top = { param($x) 23 - $x }; bot = { 23 }; clear = $true } }
}
# ---- .ico drawings (on the tile) ----
# 16 is the tray drawing on a full-bleed tile (no room for a margin), with the corner pixels cut, which shortens the antenna
# to 2 px and rounds the wedge's corner. 20 and 24 keep a 1 px margin with rounded corners: the trace starts one pixel in
# and the antenna stops short of the margin.
$tileArt = @{
  16 = @{ g = New-Readings 16 @{ bg = 'K'; body = @(9, 3, 4, $false); start = @(0, 8); steps = 'uuuddduu'; cap = @(, @(0, 9)); ant = (Diag 13 2 2)
                                 area = @{ xmin = 0; xmax = 6; top = { param($x) 15 - $x }; bot = { 15 } } }; cut = @(1); stars = @() }
  20 = @{ g = New-Readings 20 @{ bg = 'K'; body = @(11, 4, 5, $true); start = @(1, 11); steps = 'uuudddu' + 'uu'; cap = @(, @(1, 12)); ant = (Diag 15 4 3)
                                 area = @{ xmin = 1; xmax = 9; top = { param($x) 19 - $x }; bot = { 18 } } }; cut = @(2, 1); stars = @(, @(4, 3, 'L')) }
  24 = @{ g = New-Readings 24 @{ bg = 'K'; body = @(13, 5, 6, $true); start = @(1, 15); steps = 'uuuuddduuuu'; cap = @(, @(1, 16)); ant = (Diag 18 5 4)
                                 area = @{ xmin = 1; xmax = 11; top = { param($x) 23 - $x }; bot = { 22 } } }; cut = @(2, 1); stars = @(@(4, 4, 'S'), @(9, 2, 'L'), @(20, 19, 'L')) }
}

foreach ($n in 16, 20, 24) {
    $g = $tray[$n]
    Save $g (Join-Path $src "map-$n.txt")
    Save (Swap $g @{ W = 'D'; S = 'L' }) (Join-Path $src "map-$n-light.txt")
    Save (Swap $g @{ B = '#'; O = '#'; W = '#'; S = '#' }) (Join-Path $src "map-mono-$n.txt")
    $t = $tileArt[$n]; Cut $t.g $t.cut; foreach ($s in $t.stars) { $t.g[$s[1]][$s[0]] = [char]$s[2] }
    Save $t.g (Join-Path $src "map-$n-tile.txt")
    Test-Cut $g "map-$n"
    & $conv (Join-Path $src "map-$n.txt") (Join-Path $Dir "mark-$n.svg") "$n px tray mark for a dark taskbar: a 2 px orange upload zigzag over a blue download wedge, one clear pixel between them, running into a light probe body with a 1 px muted antenna. Bottom-right kept for the health dot. Not for the .ico (mark-$n-tile.svg)."
    & $conv (Join-Path $src "map-$n-light.txt") (Join-Path $Dir "mark-$n-light.svg") "$n px tray mark for a light taskbar: same pixels, probe body #2B3037, antenna slate #6B737C."
    & $conv (Join-Path $src "map-mono-$n.txt") (Join-Path $Dir "mark-mono-$n.svg") "$n px single colour (currentColor) for high contrast: the pixels of mark-$n.svg in one colour."
    & $conv (Join-Path $src "map-$n-tile.txt") (Join-Path $Dir "mark-$n-tile.svg") "$n px .ico entry on a #1E2227 tile, so it reads on light and dark surfaces alike."
}

# ---- 32 px .ico entry: rounded tile (2..30, radius 6.5) with a #2B3037 rim, as Chappa'ai's 32 ----
$n = 32; $g = New-Canvas $n
$in = { param($x, $y) $cx = $x + 0.5; $cy = $y + 0.5; $r = 6.5
    $qx = [math]::Max([math]::Max(2 + $r - $cx, $cx - (30 - $r)), 0); $qy = [math]::Max([math]::Max(2 + $r - $cy, $cy - (30 - $r)), 0)
    ($cx -ge 2 -and $cx -le 30 -and $cy -ge 2 -and $cy -le 30 -and ($qx * $qx + $qy * $qy) -le $r * $r + 0.6) }
for ($y = 0; $y -lt $n; $y++) { for ($x = 0; $x -lt $n; $x++) { if (& $in $x $y) { $g[$y][$x] = 'K' } } }
for ($y = 0; $y -lt $n; $y++) { for ($x = 0; $x -lt $n; $x++) { if ($g[$y][$x] -eq 'K') {
    $edge = $false; foreach ($dd in @(@(1,0),@(-1,0),@(0,1),@(0,-1))) { $xx = $x + $dd[0]; $yy = $y + $dd[1]; if ($xx -lt 0 -or $yy -lt 0 -or $xx -ge $n -or $yy -ge $n -or $g[$yy][$xx] -eq '.') { $edge = $true } }
    if ($edge) { $g[$y][$x] = 'D' } } } }
$o32 = @{ base = $g; bg = 'K'; body = @(19, 9, 6, $true); start = @(4, 23); steps = 'uuuudduuuudduuuu'; cap = @(, @(4, 24))
          ant = @(@(24, 9, 'L'), @(25, 8, 'S'), @(26, 7, 'S'), @(27, 6, 'S'))
          area = @{ xmin = 5; xmax = 22; bot = { param($x) [math]::Floor(26.6 - 0.3 * ($x - 5)) } } }
$g = New-Readings 32 $o32
foreach ($s in @(@(8,7,'S'),@(15,5,'L'),@(5,14,'L'),@(21,26,'S'),@(26,20,'L'))) { $g[$s[1]][$s[0]] = [char]$s[2] }  # stars, not mirrored
Save $g (Join-Path $src 'map-32-tile.txt')
& $conv (Join-Path $src 'map-32-tile.txt') (Join-Path $Dir 'mark-32.svg') '32 px .ico entry, hinted by hand: rounded tile with a #2B3037 rim, a 2 px orange zigzag with two peaks into a 6 x 6 light square probe body, a blue band whose top follows the zigzag one clear pixel below it and whose bottom edge lifts to the right, a slate collar pixel and a plain 3 px muted antenna, five faint stars.'
