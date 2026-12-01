# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
# Builds the lockups from mark.svg: outlined wordmark and tagline (lockup*.svg, for distribution) and a live-text source
# (lockup*-text.svg). The tile's left edge is Midway's (48.38 in 640 x 200, translate 35.38), so stacked lockups share a left
# edge; the wider tagline sets the right margin (30.6, at least 24).
#   wordmark  'MALP', Segoe UI Semibold 96 px, letter-spacing -1.5 (Midway's settings), baseline y 112
#   tagline   'Monitor for Activity, Latency and Ping', Segoe UI 21 px, baseline y 148, left edge on the wordmark's ink
#             grey with at least 4.5:1 on its background: #A3A9AF on dark (6.9:1 on #202020, 6.7:1 on the tile colour),
#             #5F666E on light (5.2:1 on #F3F3F3, 5.8:1 on white). The wordmark is #F2F4F6 / #1E2227 as Midway's.
param([string]$Dir = $PSScriptRoot)
Add-Type -AssemblyName System.Drawing
$inv = [Globalization.CultureInfo]::InvariantCulture
function F([double]$v) { $v.ToString('0.##', $inv) }
$bmp = [System.Drawing.Bitmap]::new(10, 10); $g = [System.Drawing.Graphics]::FromImage($bmp)
$fmt = [System.Drawing.StringFormat]::GenericTypographic

# Outlines one line of text, letter by letter (so letter-spacing applies), at origin (0, top of the em box).
function Get-Outline([string]$family, [double]$em, [string]$text, [double]$track) {
    $fam = [System.Drawing.FontFamily]::new($family); $style = [System.Drawing.FontStyle]::Regular
    $font = [System.Drawing.Font]::new($fam, $em, $style, [System.Drawing.GraphicsUnit]::Pixel)
    $gp = [System.Drawing.Drawing2D.GraphicsPath]::new(); $x = 0.0
    foreach ($ch in $text.ToCharArray()) {
        if ($ch -ne ' ') { $gp.AddString([string]$ch, $fam, [int]$style, $em, [System.Drawing.PointF]::new($x, 0), $fmt) }
        $x += $g.MeasureString([string]$ch, $font, [System.Drawing.PointF]::new(0, 0), $fmt).Width + $track
    }
    @{ path = $gp; bounds = $gp.GetBounds(); ascent = $fam.GetCellAscent($style) / $fam.GetEmHeight($style) * $em; font = $font }
}
function To-D($o, [double]$tx, [double]$ty) {
    $pts = $o.path.PathPoints; $typ = $o.path.PathTypes; $sb = [System.Text.StringBuilder]::new()
    for ($i = 0; $i -lt $pts.Count; $i++) {
        $t = $typ[$i] -band 7; $px = F ($pts[$i].X + $tx); $py = F ($pts[$i].Y + $ty)
        if ($t -eq 0) { [void]$sb.Append("M$px $py") }
        elseif ($t -eq 1) { [void]$sb.Append("L$px $py") }
        else { [void]$sb.Append("C$px $py " + (F ($pts[$i+1].X + $tx)) + ' ' + (F ($pts[$i+1].Y + $ty)) + ' ' + (F ($pts[$i+2].X + $tx)) + ' ' + (F ($pts[$i+2].Y + $ty))); $i += 2 }
        if ($typ[$i] -band 0x80) { [void]$sb.Append('Z') }
    }
    $sb.ToString()
}

$tag = 'Monitor for Activity, Latency and Ping'
$word = Get-Outline 'Segoe UI Semibold' 96 'MALP' -1.5
# The tagline is outlined as a whole string (spaces need their real advance; no tracking).
$tagFam = [System.Drawing.FontFamily]::new('Segoe UI'); $tagEm = 21.0
$tagPath = [System.Drawing.Drawing2D.GraphicsPath]::new()
$tagPath.AddString($tag, $tagFam, 0, $tagEm, [System.Drawing.PointF]::new(0, 0), $fmt)
$tagO = @{ path = $tagPath; bounds = $tagPath.GetBounds(); ascent = $tagFam.GetCellAscent(0) / $tagFam.GetEmHeight(0) * $tagEm }

$wb = $word.bounds; $tb = $tagO.bounds
$textW = [math]::Max($wb.Width, $tb.Width)
$tileW = 182; $gap = 34
$groupW = $tileW + $gap + $textW
$left = 48.38   # Midway's tile left edge (its translate 35.38 + 16 x 0.8125), so the family's lockups share a left edge
$inkLeft = $left + $tileW + $gap
$wordBase = 112; $tagBase = 148
$wx = $inkLeft - $wb.X; $wy = $wordBase - $word.ascent
$tx = $inkLeft - $tb.X; $ty = $tagBase - $tagO.ascent
$wordD = To-D $word $wx $wy
$tagD = To-D $tagO $tx $ty
$top = $wb.Y + $wy; $bottom = $tb.Y + $tb.Height + $ty

$mark = Get-Content (Join-Path $Dir 'mark.svg') -Raw
$body = ($mark -replace '(?s)^.*?<svg[^>]*>', '') -replace '</svg>\s*$', ''
$body = $body -replace '\s*<title>[^<]*</title>', ''
$tileX = $left - 16 * 0.8125
$tileY = 100 - 128 * 0.8125

foreach ($v in @(@('lockup', '#F2F4F6', '#A3A9AF', 'dark', 'g'), @('lockup-light', '#1E2227', '#5F666E', 'light', 'gl'))) {
    $b = $body -replace 'id="gap"', "id=`"$($v[4])`"" -replace 'url\(#gap\)', "url(#$($v[4]))"   # unique mask id per file
    $head = "<svg xmlns=`"http://www.w3.org/2000/svg`" viewBox=`"0 0 640 200`" width=`"640`" height=`"200`">`n  <title>MALP</title>`n" +
            "  <!-- MALP lockup, for $($v[3]) backgrounds. Tile left edge $(F $left) as Midway's, right margin $(F (640 - $left - $groupW)); text block from y $(F $top) to $(F $bottom). -->`n" +
            "  <g transform=`"translate($(F $tileX) $(F $tileY)) scale(0.8125)`">$b</g>`n"
    $outlined = $head +
        "  <!-- wordmark 'MALP' as outlines (Segoe UI Semibold 96 px, letter-spacing -1.5); live-text source: $($v[0])-text.svg -->`n  <path fill=`"$($v[1])`" d=`"$wordD`"/>`n" +
        "  <!-- tagline as outlines (Segoe UI 21 px), $($v[2]) -->`n  <path fill=`"$($v[2])`" d=`"$tagD`"/>`n</svg>`n"
    $live = $head + "  <!-- live-text source; ship $($v[0]).svg (outlined) -->`n" +
        "  <text x=`"$(F $wx)`" y=`"$wordBase`" font-family=`"Segoe UI Variable Display, Segoe UI Semibold, Segoe UI, sans-serif`" font-weight=`"600`" font-size=`"96`" letter-spacing=`"-1.5`" fill=`"$($v[1])`">MALP</text>`n" +
        "  <text x=`"$(F $tx)`" y=`"$tagBase`" font-family=`"Segoe UI, sans-serif`" font-size=`"21`" fill=`"$($v[2])`">$tag</text>`n</svg>`n"
    Set-Content (Join-Path $Dir "$($v[0]).svg") $outlined -NoNewline
    Set-Content (Join-Path $Dir "$($v[0])-text.svg") $live -NoNewline
}
"group width $(F $groupW), margins $(F $left) / $(F (640 - $left - $groupW)); wordmark ink $(F $wb.Width), tagline ink $(F $tb.Width); text block y $(F $top)..$(F $bottom)"
$g.Dispose(); $bmp.Dispose()
