# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
# Builds lockup-animated.svg and lockup-light-animated.svg from lockup.svg and lockup-light.svg: the
# same pictures, with MALP's motion (draft 5, "2 then 1") in CSS, for the README. When the image loads,
# the orange trace draws itself up to the probe, the blue area fades in behind it, the probe appears
# and the antenna sends one ping; then every 12 s a ping goes out and a smaller blue echo comes back.
# The stars drift and twinkle as Chappa'ai's do. With reduced motion asked for, it is the still lockup.
# Reads and writes in its own folder. Run after build-lockups.ps1.
# A renderer that reads the CSS but runs no animation draws the still lockup: every base rule is the
# settled picture, and the extra stars show only while their twinkle runs.
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$inv = [Globalization.CultureInfo]::InvariantCulture
function F([double]$v) { $v.ToString('0.###', $inv) }

# Everything below is in the mark's own 256 grid: the lockup draws the mark inside a scaled group, and
# the stars, the arcs and their clips go inside that group.
# x, y, radius, opacity, twinkle cycle (s), its phase: mark.svg's five, then five fainter ones that only show moving
$stars = @(@(62, 56, 2.6, .75, 7.0, .10), @(118, 40, 1.6, .45, 9.0, .55), @(38, 118, 1.4, .35, 6.0, .30), @(206, 200, 2.0, .55, 8.0, .80), @(146, 220, 1.4, .35, 6.5, .40),
           @(164, 30, 1.1, .30, 7.5, .65), @(226, 128, 1.0, .25, 8.5, .20), @(24, 170, 1.1, .30, 6.8, .90), @(96, 228, 1.2, .30, 9.5, .35), @(222, 232, 1.0, .28, 7.8, .70))
$run = 268 / 0.96
$css = New-Object System.Text.StringBuilder
$dots = New-Object System.Text.StringBuilder
for ($i = 0; $i -lt $stars.Count; $i++) {
    $s = $stars[$i]; $v = 3 + 1.8 * $s[2]; $T = $run / $v; $s0 = (262 - $s[0]) / 0.96
    $x0 = 262 - $s[0]; $x1 = -6 - $s[0]; $y0 = -0.28 * $s0; $y1 = 0.28 * ($run - $s0)
    [void]$css.Append("@keyframes d$i{from{transform:translate($(F $x0)px,$(F $y0)px)}to{transform:translate($(F $x1)px,$(F $y1)px)}}`n")
    [void]$css.Append(".s$i{animation:d$i $(F $T)s linear $(F (-$s0 / $v))s infinite,tw $(F ($s[4] / 2))s ease-in-out $(F (-$s[5] * $s[4]))s infinite alternate}`n")
    $cls = if ($i -ge 5) { "s s$i x" } else { "s s$i" }
    [void]$dots.Append("<circle class=`"$cls`" cx=`"$($s[0])`" cy=`"$($s[1])`" r=`"$($s[2])`" fill-opacity=`"$($s[3])`"/>")
}

# The antenna's tip (the outer end of the mast: x 225.5 of its rect, turned by rotate(-45 191.5 82.5)),
# and the arcs: circles of radius 14 clipped to the quarter towards the top-right corner. A ping grows from 0.45 to 1.5 of that, an echo shrinks from
# 1.5 to 0.5; the radius itself is animated, so the 3-unit stroke scales with the lockup.
# While the probe fades in, the trace's head is already under its body (from about 2.15 s), so the
# trace is masked off under the body, inset by half a unit so the body's own edge still covers the trace
# as in the still; nothing the still shows is hidden.
# With reduced motion the stars' clip and the trace's mask are dropped too (they no longer move, and the clip alone shifts
# their edges by a shade), so the picture matches the still lockup pixel for pixel.
$tx = 215.5; $ty = 58.5; $r = 14
$trace = 187   # the trace's length (132 x sqrt 2 = 186.7)
$styles = @"
<style>
@keyframes tw{from{opacity:.6}to{opacity:1}}
$($css.ToString())@keyframes dr{from{stroke-dashoffset:$trace}to{stroke-dashoffset:0}}
@keyframes fa{from{opacity:0}to{opacity:1}}
.intro-trace{stroke-dasharray:$trace;animation:dr 2.4s ease-in-out .3s both}
.intro-area{animation:fa 1.6s ease-out 1.1s both}
.intro-probe{animation:fa .8s ease-out 2.3s both}
@keyframes pg{0%{r:$(F (.45 * $r))px;opacity:0}8%{opacity:.85}100%{r:$(F (1.5 * $r))px;opacity:0}}
@keyframes ec{0%{r:$(F (1.5 * $r))px;opacity:0}30%{opacity:.6}100%{r:$(F (.5 * $r))px;opacity:0}}
@keyframes pgl{0%,8%{r:$(F (.45 * $r))px;opacity:0}10%{opacity:.85}24%,100%{r:$(F (1.5 * $r))px;opacity:0}}
@keyframes ecl{0%,26%{r:$(F (1.5 * $r))px;opacity:0}30%{opacity:.6}40%,100%{r:$(F (.5 * $r))px;opacity:0}}
.ping,.echo,.x{opacity:0}
.once1{animation:pg 1.8s ease-out 3s both}.once2{animation:pg 1.8s ease-out 3.4s both}.e0{animation:ec 1.4s ease-in 4.6s both}
.p1{animation:pgl 12s ease-out 6s infinite}.p2{animation:pgl 12s ease-out 6.4s infinite}.e1{animation:ecl 12s ease-in 6s infinite}
@media (prefers-reduced-motion:reduce){.s,.intro,.ping,.echo{animation:none}.x{display:none}.sky{clip-path:none}.intro-trace{stroke-dasharray:none;mask:none}}
</style>
"@ -replace "`r`n", "`n"

$arc = "<circle class=`"{0}`" cx=`"$(F $tx)`" cy=`"$(F $ty)`" r=`"$r`"/>"
$arcs = "  <clipPath id=`"ne`"><rect x=`"$(F $tx)`" y=`"18`" width=`"24`" height=`"$(F ($ty - 18))`"/></clipPath>`n" +
    "  <g clip-path=`"url(#ne)`" fill=`"none`" stroke=`"#A3A9AF`" stroke-width=`"3`" stroke-linecap=`"round`">" +
    ((($arc -f 'ping once1'), ($arc -f 'ping once2'), ($arc -f 'ping p1'), ($arc -f 'ping p2')) -join '') +
    "<g stroke=`"#338CED`">$($arc -f 'echo e0')$($arc -f 'echo e1')</g></g>`n"

foreach ($name in 'lockup', 'lockup-light') {
    $src = [IO.File]::ReadAllText((Join-Path $here "$name.svg")) -replace "`r`n", "`n"
    $starsOld = [regex]::Match($src, '  <g fill="#A3A9AF"><circle[^\n]*</g>\n')
    $areaOld = [regex]::Match($src, '  <path mask="url\(#\w+\)" d="M42 212 ')
    $traceOld = '  <path d="M46 186 L78 154 L94 170 L130 134 L144 148 L178 114" fill="none" stroke="#E76624"'
    $probeOpen = '  <g transform="rotate(-45 191.5 82.5)">' + "`n"
    $probeBody = '  <path d="M163 74 H183 L200 91 V111 A13 13 0 0 1 187 124 H163 A13 13 0 0 1 150 111 V87 A13 13 0 0 1 163 74 Z" fill="#F2F4F6"/>' + "`n"
    $markClose = $probeBody + "</g>`n"
    if (-not $starsOld.Success -or -not $areaOld.Success -or -not $src.Contains($traceOld) -or -not $src.Contains($probeOpen) -or -not $src.Contains($markClose)) { throw "$name.svg is not laid out as build-lockups.ps1 writes it" }
    $out = $src.Replace($starsOld.Value, "  <clipPath id=`"tile`"><rect x=`"16`" y=`"16`" width=`"224`" height=`"224`" rx=`"52`"/></clipPath>`n  <g class=`"sky`" fill=`"#A3A9AF`" clip-path=`"url(#tile)`">$($dots.ToString())</g>`n")
    $out = $out.Replace($areaOld.Value, $areaOld.Value.Replace('<path ', '<path class="intro intro-area" '))
    $under = $probeBody.Trim().Replace('fill="#F2F4F6"', 'fill="#000" stroke="#fff" stroke-width="1"')
    $out = $out.Replace($traceOld, "  <mask id=`"under`" maskUnits=`"userSpaceOnUse`" x=`"0`" y=`"0`" width=`"256`" height=`"256`"><rect width=`"256`" height=`"256`" fill=`"#fff`"/>$under</mask>`n" +
        $traceOld.Replace('<path ', '<path class="intro intro-trace" mask="url(#under)" '))
    # the probe (mast, collar and body) fades in as one; the arcs go last, still inside the mark's group
    $out = $out.Replace($probeOpen, "  <g class=`"intro intro-probe`">`n" + $probeOpen)
    $out = $out.Replace($markClose, $probeBody + "  </g>`n" + $arcs + "</g>`n")
    $out = $out -replace '(<svg [^>]*>\n)', ('$1' + $styles + "`n")
    $out = $out -replace '<!-- MALP lockup, for (\w+) backgrounds\.', '<!-- MALP lockup, for $1 backgrounds, with its motion (build-animated.ps1); still when reduced motion is asked for.'
    [IO.File]::WriteAllText((Join-Path $here "$name-animated.svg"), $out, (New-Object Text.UTF8Encoding $false))
    "$name-animated.svg"
}
