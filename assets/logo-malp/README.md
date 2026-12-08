# MALP logo: Readings

MALP (Monitor for Activity, Latency and Ping) is the network meter that sits beside Chappa'ai. Its mark is a live traffic graph climbing the diagonal of the same dark tile: a solid blue area (download) rising from the bottom-left, an orange zigzag (upload) riding above it with an even gap of tile between them, and, at the top of the climb, the probe that takes the readings: a light body with a short muted antenna pointing at the top-right corner. Chappa'ai's mark is a route between two places; MALP's is the measurement taken along it.

## Design notes

- The composition runs corner to corner like Chappa'ai's: the wedge's tip is in the bottom-left, the antenna's tip in the top-right, and the bottom-right corner stays empty, so the tray's health dot sits there without covering anything. Chappa'ai and MALP share the tile, the rim, the faint unmirrored stars, the palette and the diagonal, and differ in everything else: Chappa'ai is two hollow rings and a thin span, MALP is a solid blue mass, a zigzag and a square probe. They never read alike, even at 16 px in the tray.
- The trace is a real zigzag (peak, dip, peak, dip, climb), every segment at 45 degrees, and it ends in the probe rather than in an arrowhead, so the mark reads as a meter taking readings, not as a generic stock-market icon. The blue area under it is the second series, as in a network graph; its top is the trace moved 22 units down, so the gap is even everywhere.
- The probe is one plain shape and the heaviest one in the mark: a light rounded body (50 units, rx 13) whose top-right corner is chamfered at 45 degrees. A slate collar sits flush on the chamfer and a plain muted mast (round end, no ball) runs out of it, so it reads as an antenna and not as a second knob, and the graph reads as the probe's reading rather than a stock chart. The collar is slate like Chappa'ai's docking stubs, quieter than the mast; the body is the brightest thing in the mark. There is no port, lens, dish, camera, wheel or face, and no artwork or prop from any film or series.
- 16, 20, 24 and 32 are pixel maps, hinted by hand (`src\`, `build-maps.ps1`, helpers in `gen-lib.ps1`). Below 32 the trace has one peak and one dip (the least a 2 px pixel zigzag can show with its peak still open), the wedge is a right-angled solid, the probe is a 4, 5 or 6 px square with only its top-right corner pixel cut (where the antenna leaves, the large icon's chamfer; the other corners stay square so it never reads as a ball on a stick), and the antenna is a 1 px diagonal. The collar is left out below 32, as Chappa'ai's stubs are.
- At 32 the probe and antenna had to stay clear: the probe is a 6 x 6 square whose top-right pixel is the slate collar, and the antenna is a plain 3 px diagonal (no tip, as the large mast has no ball). The trace has the large icon's two peaks and the wedge becomes its band, running on under the probe.
- 48 is the vector drawing with a heavier trace (16), area edge and mast (11), and two stars. 40 and up use `mark.svg`.
- The health dot's cut-out (r 4.4 at (12.2, 12.2) on the 16 grid) touches no mark pixel at 16, 20 or 24; the wedge is not clipped. The nearest pixels are 0.80, 0.75 and 0.70 px outside it. `build-maps.ps1` checks this by supersampling and prints the nearest pixel at each size.
- On a light taskbar the probe body turns dark (`#2B3037`) and the antenna turns slate (`#6B737C`). Blue and orange stay. In high contrast every part is one colour (`mark-mono*.svg`); the one clear pixel between trace and wedge keeps them apart.

Colours: blue `#338CED`, orange `#E76624`, tile `#1E2227`, rim `#2B3037`, light `#F2F4F6`, muted `#A3A9AF` (the antenna), slate `#6B737C` (the collar; the antenna on a light taskbar). Tagline grey: `#A3A9AF` on dark (6.9:1 on `#202020`), `#5F666E` on light (5.2:1 on `#F3F3F3`). Tray rules, pixel maps, contrast and health-dot details are in `tray-spec.md`.

## Files

- `mark.svg`: the 256 app icon. `mark-48.svg`, `mark-32.svg`: the .ico entries at those sizes.
- `mark-16.svg`, `mark-20.svg`, `mark-24.svg`: the tray marks for a dark taskbar (no tile). `mark-N-light.svg`: the tray marks for a light taskbar. `mark-N-tile.svg`: the 16, 20 and 24 .ico entries. The 16 tile is full bleed with only its corner pixels cut, while 20 and 24 keep a 1 px margin with rounded corners, as Chappa'ai's.
- `mark-mono.svg`, `mark-mono-16.svg`, `mark-mono-20.svg`, `mark-mono-24.svg`: single colour (`currentColor`). The gap in `mark-mono.svg` is a real cut-out (a mask), not tile colour.
- `lockup.svg`, `lockup-light.svg`: 640 x 200, mark, the wordmark "MALP" (Segoe UI Semibold 96, as Chappa'ai's) and the tagline underneath (Segoe UI 21), both outlined. The tile's left edge is Chappa'ai's (48.38, translate 35.38), so the family's lockups share a left edge when stacked; the wider tagline sets the right margin (30.6). `lockup-text.svg`, `lockup-light-text.svg` are the same with live text, the wordmark set in Segoe UI Semibold first so that it lies on the outlines.
- `lockup-animated.svg`, `lockup-light-animated.svg`: the lockups with MALP's motion in CSS, for a README (`build-animated.ps1`, run after `build-lockups.ps1`). When the image loads, the orange trace draws itself up to the probe, the blue area fades in behind it and the probe appears; then the antenna sends out two grey arcs and one blue echo comes back, shrinking towards its tip. The arcs and echo go out again every 12 s, and the stars drift and twinkle as Chappa'ai's do. With reduced motion asked for, or in a renderer that reads the CSS but runs no animation, they are the still lockups.
- `png\icon-16.png` to `png\icon-256.png`: transparent, exact sizes. `MALP.ico` has 16, 20, 24, 32, 40, 48, 64, 128 and 256 (all nine checked with `LoadImage`, and below 256 with `[System.Drawing.Icon]::new(path, s, s)`).
- `preview.html` / `preview.png`: everything on light and dark, plus the pair: Chappa'ai beside MALP at 64, 32, 24 and 16, both tray marks in a mock taskbar, and both lockups stacked. The pair sections load Chappa'ai's files from `..\logo-chappaai\`.

## Rebuild order

1. `build-vectors.ps1` writes `mark.svg`, `mark-48.svg` and `mark-mono.svg` from one geometry.
2. `build-maps.ps1` writes `src\map-*.txt` and every pixel SVG: 16, 20 and 24 (tray, light, mono and tile), and 32. It uses `gen-lib.ps1` and `pixelmap-to-svg.ps1`, and prints the health-dot check.
3. `build-lockups.ps1` writes the four lockups from `mark.svg`; then `build-animated.ps1` writes the two animated ones from them.
4. `render-pngs.ps1` writes `png\icon-*.png` with headless Edge.
5. `powershell -NoProfile -ExecutionPolicy Bypass -File <repo>\tools\Make-Icon.ps1 -Png <this folder>\png -Out <this folder>\MALP.ico`
6. `shot.ps1 preview.html preview.png 1272 3110` re-renders the preview. Give it absolute paths.

Headless Edge keeps a profile in `.edge\`. Delete it after rendering.
