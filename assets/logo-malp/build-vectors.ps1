# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
# Writes the vector marks from one geometry: mark.svg (256 app icon), mark-48.svg (heavier strokes for 48 px)
# and mark-mono.svg (currentColor).
#
# Geometry (256 units), on the same tile as Chappa'ai (16..240, rx 52, 2 unit #2B3037 rim). The readings climb the family
# diagonal from bottom-left (42,212) to top-right (about 214,60), and the bottom-right corner stays clear, as Chappa'ai's does.
#   trace   the upload line, orange, 12 wide, round joins and caps. Every segment runs at 45 degrees: up 32, down 16, up 36,
#           down 14, then up into the probe, so the trace is a real zigzag (peak, dip, peak, dip, climb), not a stock arrow.
#   area    the download area, blue (6 unit round-joined edge): its top is the trace moved 22 down, so the gap is the same
#           everywhere (22 / sqrt 2 - 3 - 6 = 6.6 units of tile between them); its bottom is one straight edge from a sharp
#           tip at (42,212) to the foot of a short upright at x 180, under the probe. A 26 wide mask along the trace keeps the
#           gap clean at the turns (it touches no straight edge).
#   probe   a light body 50 x 50 (rx 13) with its top-right corner chamfered at 45 degrees (17 units); a slate collar sits
#           flush on the chamfer (18 along it, 7 out), and a muted mast (8 wide, round end, no ball) runs 34 out. The body is
#           the heaviest single shape in the mark, so the graph reads as the probe's reading, not as a stock chart; the plain
#           mast reads as an antenna, not as a second knob. The collar is the probe's one piece of hardware, slate like
#           Chappa'ai's docking stubs, so it stays quieter than the mast and the body. No port, lens, dish, wheels or face.
param([string]$Dir = $PSScriptRoot)
$inv = [Globalization.CultureInfo]::InvariantCulture
function F([double]$v) { $v.ToString('0.##', $inv) }
$C = @{ blue = '#338CED'; orange = '#E76624'; tile = '#1E2227'; rim = '#2B3037'; light = '#F2F4F6'; muted = '#A3A9AF'; slate = '#6B737C' }

$trace = 'M46 186 L78 154 L94 170 L130 134 L144 148 L178 114'
$area  = 'M42 212 L78 176 L94 192 L130 156 L144 170 L180 134 L180 168 Z'
# body: x 150..200, y 74..124, rx 13, top-right corner chamfered from (183,74) to (200,91); chamfer midpoint (191.5,82.5)
$bodyD = 'M163 74 H183 L200 91 V111 A13 13 0 0 1 187 124 H163 A13 13 0 0 1 150 111 V87 A13 13 0 0 1 163 74 Z'
# collar and mast in a frame turned -45 degrees about the chamfer midpoint, so local +x points out of the chamfer (up-right)
function Hardware([hashtable]$p, [string]$mastC, [string]$collarC) {
    $m = $p.mast / 2
    "  <g transform=`"rotate(-45 191.5 82.5)`">`n" +
    "    <rect x=`"189.5`" y=`"$(F (82.5 - $m))`" width=`"$(F (2 + $p.len))`" height=`"$(F $p.mast)`" rx=`"$(F $m)`" fill=`"$mastC`"/>`n" +
    "    <rect x=`"189.5`" y=`"$(F (82.5 - $p.collarW / 2))`" width=`"$(F (2 + $p.collar))`" height=`"$(F $p.collarW)`" rx=`"2.5`" fill=`"$collarC`"/>`n" +
    "  </g>`n"
}
$tile = "  <rect x=`"16`" y=`"16`" width=`"224`" height=`"224`" rx=`"52`" fill=`"$($C.tile)`"/>`n  <rect x=`"17`" y=`"17`" width=`"222`" height=`"222`" rx=`"51`" fill=`"none`" stroke=`"$($C.rim)`" stroke-width=`"2`"/>`n"
# stars: few, faint, not mirrored, and not where Chappa'ai's are (three top-left, two bottom-right)
$stars = "  <g fill=`"$($C.muted)`"><circle cx=`"62`" cy=`"56`" r=`"2.6`" fill-opacity=`".75`"/><circle cx=`"118`" cy=`"40`" r=`"1.6`" fill-opacity=`".45`"/><circle cx=`"38`" cy=`"118`" r=`"1.4`" fill-opacity=`".35`"/><circle cx=`"206`" cy=`"200`" r=`"2`" fill-opacity=`".55`"/><circle cx=`"146`" cy=`"220`" r=`"1.4`" fill-opacity=`".35`"/></g>`n"
function Mask([double]$gap) {
    "  <defs>`n    <mask id=`"gap`" maskUnits=`"userSpaceOnUse`" x=`"0`" y=`"0`" width=`"256`" height=`"256`">`n      <rect width=`"256`" height=`"256`" fill=`"#fff`"/>`n" +
    "      <path d=`"$trace`" fill=`"none`" stroke=`"#000`" stroke-width=`"$(F $gap)`" stroke-linejoin=`"round`" stroke-linecap=`"round`"/>`n    </mask>`n  </defs>`n"
}
function Readings([hashtable]$p, [string]$blue, [string]$orange, [string]$bodyC, [string]$mastC, [string]$collarC) {
    $s  = "  <path mask=`"url(#gap)`" d=`"$area`" fill=`"$blue`" stroke=`"$blue`" stroke-width=`"$(F $p.edge)`" stroke-linejoin=`"round`"/>`n"
    $s += "  <path d=`"$trace`" fill=`"none`" stroke=`"$orange`" stroke-width=`"$(F $p.line)`" stroke-linejoin=`"round`" stroke-linecap=`"round`"/>`n"
    $s += Hardware $p $mastC $collarC
    $s += "  <path d=`"$bodyD`" fill=`"$bodyC`"/>`n"
    $s
}
$head = "<svg xmlns=`"http://www.w3.org/2000/svg`" viewBox=`"0 0 256 256`" width=`"256`" height=`"256`">`n  <title>MALP</title>`n"

$full = @{ line = 12; gap = 26; edge = 6; mast = 8; len = 34; collar = 7; collarW = 18 }
$svg = $head + "  <!-- Readings: a traffic graph climbing the diagonal. Blue area = download, orange trace = upload, lifted off the area by an even gap of tile; the trace runs into a large light probe body whose chamfered corner carries a slate collar and a short plain muted mast. Bottom-right stays clear. -->`n" +
  (Mask $full.gap) + $tile + $stars + (Readings $full $C.blue $C.orange $C.light $C.muted $C.slate) + "</svg>`n"
Set-Content (Join-Path $Dir 'mark.svg') $svg -NoNewline

# mark-48.svg: heavier trace, edge and mast, a wider gap, two stars
$p48 = @{ line = 16; gap = 30; edge = 8; mast = 11; len = 32; collar = 8; collarW = 21 }
$stars48 = "  <g fill=`"$($C.muted)`"><circle cx=`"62`" cy=`"58`" r=`"4`" fill-opacity=`".7`"/><circle cx=`"204`" cy=`"204`" r=`"3.4`" fill-opacity=`".5`"/></g>`n"
$svg = $head + "  <!-- 48 px: mark.svg with trace 16, area edge 8, gap mask 30, mast 11 (no tip ball), collar 21 x 8, two stars. -->`n" +
  (Mask $p48.gap) + $tile + $stars48 + (Readings $p48 $C.blue $C.orange $C.light $C.muted $C.slate) + "</svg>`n"
Set-Content (Join-Path $Dir 'mark-48.svg') $svg -NoNewline

# mark-mono.svg: one colour, no tile. The gap is the same mask (a real cut-out). The collar joins the body flush, so the
# probe is one shape with its mast.
$svg = $head + "  <!-- Single colour (currentColor) for high contrast. The gap between the upload trace and the download area is a real cut-out (mask). -->`n" +
  (Mask $full.gap) + "  <g fill=`"currentColor`">`n" + ((Readings $full 'currentColor' 'currentColor' 'currentColor' 'currentColor' 'currentColor') -replace '(?m)^', '  ') + "  </g>`n</svg>`n"
Set-Content (Join-Path $Dir 'mark-mono.svg') ($svg -replace "`n  `$", "`n") -NoNewline
