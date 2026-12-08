# MALP .exe: the build plan

Written 4 Dec 2026 against this branch (HEAD `35db687`), for sgc-labs/Chappaai#80 and sgc-labs/Chappaai#40. Read only: nothing was run to write it. Every C# name below was found by grep in `src` or `tests`; anything marked **new** does not exist yet. Where this plan makes a planning decision of its own it says **Decided here:** with the reason. Decisions already taken are cited to `docs/decisions.md`, `docs/repo-split-plan.md`, `docs/elevated-helper.md`, `docs/design/puddle-jumper-design.md` or the issue that holds them.

## 1. Purpose and status

- **Today:** the network meter lives only in `Chappaai.ps1` (adapter counters, graph, connection quality prober, outages, allowance, History, CSV). The C# side has the meter's pure logic in `Sgc.Core` and two history views in `Sgc.Shell`, tested but called by no app; `src/MALP.App` is the empty WPF template (`App`, `MainWindow`, no code).
- **The .exe replaces** the meter half of the PowerShell widget with MALP, its own per-user app (sgc-labs/Chappaai#80, sgc-labs/Chappaai#61): widget, tray, Settings, History, Check connection, first-run welcome, About, installer and updates.
- **Nothing in MALP needs the Tor relay, and nothing in v1.0 runs as administrator.**

## 2. Rules this plan builds on

Already decided (not reopened here):

| Rule | Source |
|---|---|
| Names: app and exe `MALP`, data folder `%APPDATA%\MALP`, `Local\` names prefixed `MALP.` | sgc-labs/Chappaai#80 (30 Nov) |
| Per-user install, no service in v1.0; per-app traffic (#13) after v1.0 as an opt-in; taskbar mode (#12) after v1.0 | sgc-labs/Chappaai#61 comments (2 Dec) |
| The family's WiX kit for all three apps: an MSI inside a setup .exe with one shared setup window (replaced Velopack on 8 Dec 2026); whether MALP installs per user or per machine is decided when its installer is built | sgc-labs/sgc-shared#42, sgc-labs/PuddleJumper#109 |
| Updates: weekly check, background download, ask before restart, can be turned off; daily urgent-release file; nothing about the PC sent | sgc-labs/Chappaai#61 (2 Dec) |
| Default unit Mbps, each unit named as bits or bytes, with the one line under Units from sgc-labs/Chappaai#348 ("Small b is bits, capital B is bytes. 1 byte is 8 bits."; it replaced the #161 explanation); notifications on by default (internet down or back, allowance 80% and 100%) | sgc-labs/Chappaai#61 (2 Dec) |
| History kept per minute for 24 h, per day for 400 days, **outages for 3 years**, one switch for all history and logs (sgc-labs/Chappaai#163) | sgc-labs/Chappaai#61 (2 Dec) |
| Nothing third-party contacted by default; probes never more than three routers out; a probe that reaches 1.1.1.1 steps back; public target is an IP literal only (no DNS) | sgc-labs/Chappaai#80, sgc-labs/Chappaai#121, sgc-labs/Chappaai#145, sgc-labs/Chappaai#119 |
| Menu: no submenus, History bold and on double-click, hotkey **Ctrl+Alt+Shift+M**, touch long-press opens the menu | sgc-labs/Chappaai#80 (menus comment), #5 |
| Theme only (Match Windows, Light, Dark); high contrast followed with system colours; no tints, Frosted or See-through | sgc-labs/Chappaai#162 (round 2), sgc-labs/Chappaai#160 |
| Look frozen after v0.9.0; one graphics suite for all apps at v1.0 | sgc-labs/Chappaai#268 |
| WPF, .NET 11, H.NotifyIcon.Wpf 2.4.1, the family's WiX v7 kit for the installer | `docs/decisions.md` (Dependencies approved), sgc-labs/Chappaai#40 |
| The family design language (tokens, `BrandTheme`, `BrandControls`, word budgets) | `docs/design/puddle-jumper-design.md` sections 3 to 10 |
| Build order Puddle Jumper, Chappa'ai, MALP; release order library, Puddle Jumper, Chappa'ai, MALP | `docs/decisions.md`, `docs/repo-split-plan.md` section 7 |
| MALP's window is option B of round 2 (three-column row Today, Quality, Allowance); chosen in round 3, 4 Dec 2026: **P-B, the status window** (Puddle Jumper's pattern with the emblem beside the headline, Down and Up with the mirrored graph in a card, Today, Quality and Allowance as three tiles, the footer with Check connection…; `docs/design/chappaai-malp/`) | sgc-labs/Chappaai#162 |

Planning decisions taken here:

- **Decided here:** MALP's new code (everything new in `src/MALP.App` and `src/Malp.Core`, and its new tests) is built in MALP's own repository, after the split. The one exception is piece 0.2, which creates `src/Malp.Core` and `tests/Malp.Core.Tests` here, because it only moves code and tests that already exist and the split needs the cut made and tested first; it adds the paths to `tools\Split-Repos.ps1`'s rules (the two projects, and this plan and MALP's round 3 brief, which match no rule today), the two projects to its keep list and workflow step map, and a test step to `build.yml`. Why: MALP is built last and its issues move to that repository with `gh issue transfer`, so starting new work here would only add more paths to the rules for no gain. Shared-library changes are made where the library lives at the time (here before the split, `sgc-shared` after) and are flagged **shared library** below.
- **Decided here:** MALP v1.0 has no elevated helper project and no operation over the sgc-labs/Chappaai#165 protocol. Why: it installs per user and has no service (sgc-labs/Chappaai#61); the only elevated MALP feature, per-app byte counts (#13), is after v1.0. `docs/elevated-helper.md` keeps a slot for "later MALP's" helper; it stays empty until #13.
- **Decided here:** MALP never writes into `%APPDATA%\Chappaai`. It reads Chappa'ai's `settings.json`, `history.json` and `outages.json` once, on first start, and copies what is the meter's. Why: `SettingsStore` drops keys it was not told about at its next save (its own summary says so), and `HistoryStore.ToJson` writes only `v`, `lastClient`, `days`, `minutes` and `hours`, so two apps writing one file would lose each other's data.
- **Decided here:** the speed alert flash (sgc-labs/Chappaai#42) and "Hide while a full-screen app is open" stay in MALP although the round 2 Settings pages leave them out. Why: sgc-labs/Chappaai#80 lists the sustained-speed alert among the six things MALP is presented on, and the full-screen rule protects games (a click on the widget over a game once reset the GPU driver). The separate "Graph scale" setting goes: the chosen layout gives each half of the mirrored graph its own scale. The desktop-shortcut row goes too: Velopack makes the Start menu shortcut, and the round 2 pages, newer than #80's list, have no such row.

## 3. Feature inventory

"Bridge" = needs the running Tor relay to test for real. "Admin" = runs elevated. `Chappaai.ps1` functions are named; line numbers drift, so they are given only where a function has no name.

| Feature | Today (file: function) | What the .exe already has | Missing | Bridge | Admin |
|---|---|---|---|---|---|
| Adapter listing, 10 s cache, counters each sample | `Chappaai.ps1`: `Get-Nics`, `Get-Counters`, `Select-MeterNics` | `MeterAdapters.Select`, `MeterAdapter` (`Sgc.Core/Quality.cs`) | NIC enumeration (drop loopback and tunnel: `Select` does not look at type), `GetIPStatistics` read, counter wrap, vanished adapters | no | no |
| Busiest-adapter pick, rates, session totals, sleep gap | `Chappaai.ps1`: `Tick` (decay 0.85, gap over 5 s) | `Formats.ConvertRate`, `FormatRate`, `FormatRateFine`, `FormatTotal`, `NiceMax`, `FormatScale` | the sampler loop and its busy score | no | no |
| Live mirrored graph, eased scale, 500 ms ring of 80 samples | `Chappaai.ps1`: `Set-Series`, `Redraw`, `ChappaaiDraw` (compiled C#) | scale maths only (`Formats.NiceMax`, `FormatScale`) | a live graph control (shared with Chappa'ai's relay graph) | no | no |
| Speed alert flash (sgc-labs/Chappaai#42) | `Chappaai.ps1`: `Update-SpeedAlert`, `Start-MeterFlash`, `Get-AlertChoices` | `MotionPreference` (`Sgc.Shell`) | threshold timer, edge glow, per-unit choices, `AlertBps` key | no | no |
| Settings store and meter keys | `Chappaai.ps1`: `$script:Cfg`, `Load-Cfg`, `Repair-AllowanceCfg`, `Save-Cfg` | `SettingsStore` (`Load`, `Save`, `SyncFileOnlyKeys`, `Get<T>`, `Unreadable`) | MALP's key table; port of `Repair-AllowanceCfg`; first-start copy from Chappa'ai's file; tooltip line for an unreadable file | no | no |
| History file | `Chappaai.ps1`: `Add-History`, `Add-HistoryProbe`, `Save-History`, `Load-History` | `HistoryStore` (`Add`, `AddProbe`, `Save`, `CompleteSave`, `Load`, `Import`, `ToJson`, `Keep`, `HourDays` = 90, `ProbeHours`, `DeleteStaleTempFiles`) | wiring: the 5-minute background save, save on quit and sign-out, MALP's folder, first-start import of Chappa'ai's file | no | no |
| Connection quality prober (router leg, provider hop by TTL, TCP fallback, chosen public IP) | `Chappaai.ps1`: `$script:ProbeWorker`, `Start-Prober`, `Stop-Prober`, `Set-Responsiveness`, `Set-RespTarget`, `Test-RespTargetShown` | `NetworkAddress.IsPublicIPv4`, `NetworkAddress.HopKind` | all of it: `Ping` with TTL, TCP timing, gateway read (60 s), hop search (10 min, 1 min while none), 3 s cadence; no `new Ping` anywhere in `src` | no | no |
| Quality scoring, widget line and tooltip, bufferbloat | `Chappaai.ps1`: `Get-LegStats`, `Get-RespSummary`, `Get-Bufferbloat`, `Get-RespView`, `Update-Responsiveness` | `Quality.Leg`, `Summary`, `FormatMs`, `Bufferbloat`, `LegStats` | the sample lists (3 min, 200 loads), the text assembly of `Get-RespView` with its "Next:" advice | no | no |
| Outage detection and log | `Chappaai.ps1`: `Update-Responsiveness` (3 silent probes), `Save-Outages`, `Read-OutageFile`, `Get-Outages`, `Add-Outage`, `Get-OutageSummary` | `Outage` record, `Quality.OutageSummary`, `Statistics.Drops`; `PrivacySwitch` lists `outages.json` | detector, an outage store (damaged copy aside, atomic save, retention), kept for 3 years per sgc-labs/Chappaai#61 (the script keeps 30 days; `CalendarMonth.OutageDaysKept` is 30) | no | no |
| Outage notification (after 2 min) | `Chappaai.ps1`: `Update-OutageNotify`, `Send-Notification`, `ChappaaiNotify` | none (`PuddleJumper.App/TraySeams.cs` has its own tray only) | shared notification service with click targets; the 2-minute rule | no | no |
| Monthly allowance, pace, daily alert, 80/100% notices | `Chappaai.ps1`: `Get-AllowancePeriod`, `Get-AllowancePace`, `Get-AllowanceStatus`, `Get-DayUse`, `Update-AllowanceNotify`, `Set-Allowance` | `Allowance.Period`, `Status`, `Counted`, `DayUse`; `AllowanceStatus.Text`, `Pace`, `CorrectionText` | notifier state (once per period), Settings page, tooltip and History lines | no | no |
| Provider correction (#11) | `Chappaai.ps1`: `Read-AllowanceCorrection`, `New-AllowanceCorrection` | `UsageCorrection` (`Create`, `FromJson`, `ToJson`, `Apply`, `AppliesTo`, `Text`) | Settings field and store | no | no |
| Per-network allowance (#9) | none (not in the script on purpose) | `NetworkIdentity`, `KnownNetwork`, `NetworkUsage` (`Add`, `Days`, `Status`, `Import`, `ToJson`, `Limit`), `NetworkAllowance.NowLine`, `AppliesTo` | connection-profile reader, a file for `NetworkUsage`, the "Applies to" choice | no | no |
| Fill gaps from Windows' counters (#10) | none | nothing on main; `UsageFill` on unmerged branch `worktree-wf_8fac094c-acd-3` (`05b9eed`, under the old `Chappaai.Core` name) | rebase, rename, fix the five spike defects, accuracy check, WinRT carrier | no | no |
| Check connection, 20 probes, Copy for your provider (#5) | none (`Start-HopCheck` is the router-setup check, sgc-labs/Chappaai#113) | `ConnectionCheck.Judge`, `Report`, `CopyText`, `ProbeRun`, `CheckInput`, `CheckVerdict`, `ProblemPlace`, `DnsResult`, `ConnectionCheck.TargetSetting` | the probe runner, the window, the #1 override | no | no |
| Wi-Fi signal, band, link speed, band-drop notice (#6) | none | `LinkInfo` (`FromReadings`, `WeakSignalHint`), `BandWatch` (`Next`, `Notice`), `WindowsLinkReader.Read`, `ILinkReader` | calls from the prober cycle, the switch, the notice; a check on real Wi-Fi 5, 6 and 6E | no | no |
| History window: totals, 24 h charts, latency chart, 30-day bars | `Chappaai.ps1`: `Show-History`, `Build-HistoryWindow`, `Update-HistoryWindow`, `Update-History24`, `Update-HistoryResp`, `Get-Resp24h` | data: `HistoryStore.Sum`, `Last24Hours`, `GetProbes24Hours`, `ProbeDayText`; `HistoryPalette` | the window and its 24 h, latency and 30-day chart controls | no | no |
| 12-month chart (#8), calendar (#4) | none | `MonthChart.Build`, `MonthChartView`; `CalendarMonth.Build`, `CalendarView` (`DaySelected`) | a host window | no | no |
| Statistics sheet (#5, #2) | none | `Statistics.Of`, `Percentile`, `BusyHours`, `BusyHoursText`, `Drops`, `Latency`, `LatencyText`; `HourReading.ToSlot` | the sheet, Live/Pause on charts, "Scale to the plan speed" | no | no |
| CSV and Copy as text (#7, sgc-labs/Chappaai#53) | `Chappaai.ps1`: `Export-HistoryCsv`, `Save-HistoryCsv`, `Get-HistoryText` (old 7-column file) | `QualityExport.DailyCsv` (`MalpDailyHeader`), `OutagesCsv`, `OutageLines`, `DayText`, `ProviderSummary` | by-minute CSV writer, Save dialog, `MALP.exe --export-csv`, `docs/MALP-history.md`, Back up and Delete history | no | no |
| Privacy switch (sgc-labs/Chappaai#163) | `Chappaai.ps1`: `Get-KeptFiles`, `Get-PrivacyNote`, `Set-KeepHistory` | `PrivacySwitch` (`SettingName`, `IsKeeping`, `KeptFiles`, `DeleteKept`), `PrivacyCleanup`, `ErrorLog` (takes a keep function) | MALP's note text, the careful delete dialog, in-memory reset after deletion, the list of MALP's own files | no | no |
| Error log and tooltip | `Chappaai.ps1`: `Write-ErrorLog`, `Get-ErrorTip` | `ErrorLog` (constructor takes the app folder; `DefaultAppDir` is Chappa'ai's folder) | the 10-minute tooltip line; path scrubbing | no | no |
| Status report copy | `Chappaai.ps1`: `Get-StatusReport`, `Hide-PersonalText` | none (`SupportReport` is the helper's log) | a MALP status text with personal names masked | no | no |
| Single instance, show, quit for the uninstaller | `Chappaai.ps1`: `$script:Sig` (mutex, Show, Shown, Ready, Quit) | `SingleInstance.TryAcquire` (lock and Show only) | `MALP.` name; Quit signal for Velopack's uninstall | no | no |
| Tray icon, mark, badge, tooltip, menu | `Chappaai.ps1`: `Get-TrayState`, `Update-Tray`, `New-TrayIcon` | `TrayIconPainter.Render`, `RenderIcon`; `TrayLook.Current`; `TrayMarkSet`, `TrayPixelMap.Parse`; MALP pixel maps in `assets/logo-malp/src` (16, 20, 24, mono; 32 only as `map-32-tile.txt`) | a tray host (Puddle Jumper's is internal to `PuddleJumper.App`), MALP's tray model | no | no |
| Widget placement, behind windows, keep on top, full-screen aside, fade, corner | `Chappaai.ps1`: `Set-WindowLayer`, `Show-Widget`, `Hide-Widget`, `Update-FullScreenAside`, `Save-WinPos`, `Limit-ToWorkArea`, `ChappaaiDesk`, `ChappaaiWindowEvents` | `ScreenFollower` (internal to `Sgc.Shell`), `ScrollAccess`, `TextScale` | pixel placement and saving, z-order hook, full-screen and lock detection, session-ending save | no | no |
| Global hotkey | `Chappaai.ps1`: `ChappaaiHotkey` (Ctrl+Alt+Shift+N) | none (no `RegisterHotKey` in `src`) | shared wrapper; MALP registers Ctrl+Alt+Shift+M | no | no |
| Theme and high contrast | `Chappaai.ps1`: `Set-Theme`, `Set-HighContrast` and helpers | `BrandTheme.Follow`, `FollowWhile`, `BrandContrast`, `Brand*.xaml`, `BrandTitleBar.Apply`, `SecondaryText`, `Contrast` | MALP merges `Brand.xaml`; graph colours in high contrast | no | no |
| Start with Windows | `Chappaai.ps1`: `Set-Startup` (Startup shortcut) | `StartWithWindows` (`IsOn`, `Set`, `Refresh`, `TrayArgument` = `--tray`) | MALP's value name and row | no | no |
| First run | `Chappaai.ps1`: `Ask-FirstRun` (which panels) | none | the three-step welcome of round 2 | no | no |
| About with moving mark (#3) | none for MALP | `MarkView`, `MotionPreference`; Chappa'ai's `AboutWindow` as a pattern | MALP's About and mark motion | no | no |
| Installer, updates, uninstall | Chappa'ai's PowerShell installer (not MALP) | Velopack spike on `worktree-wf_8fac094c-acd-4` (`b092291`); `PuddleJumper.App` references Velopack 1.2.161 | MALP's packaging, update checks, uninstall question | no | no |
| Footprint and survive-list (#5) | none | `Footprint.Measure`, `ReadmeText`, `IsWorseThan`, `FootprintSample` | a measuring run on the built exe, the release checklist steps | no | no |
| Per-app traffic (#13) | none | none | after v1.0 (sgc-labs/Chappaai#61) | no | yes (bytes only) |

## 4. What moves with MALP at the split

`docs/repo-split-plan.md` section 7 keeps the meter code in the library until the meter leaves Chappa'ai; section 5 leaves `Malp.Core` uncreated because `HistoryStore` uses `Statistics` and `Sgc.Shell` holds the two meter views. The Chappa'ai .exe has no meter (sgc-labs/Chappaai#80: "its Settings loses the Network meter and Connection quality sections"), and grep finds no meter type used by `src/Chappaai.*` or `src/PuddleJumper.*` apart from `HistoryStore` (`Chappaai.Tor/RelayHistory.cs`), `Formats` (`PuddleJumper.Core/SnowflakeSummary.cs`) and `NetworkAddress` (declared in `Quality.cs`; `docs/plan-chappaai-exe.md` builds the bridge line and reachability on `IsPublicIPv4` and `HopKind`). That is true of `src` today, but not of the Chappa'ai plan: its row 58 and piece 32 (`feat/chappaai-exe-history-log`) build the Chappa'ai .exe's History CSV on `QualityExport.DailyCsv` with `ChappaaiDailyHeader`, and add `RelayDailyHeader` and a relay-only mode to it as a library change. `QualityExport` uses `Outage`, which is declared in `Quality.cs`. So at the split the meter leaves, except `HistoryStore`, `Formats`, `NetworkAddress`, and `QualityExport` with `Outage`.

**Decided here:** `Malp.Core` is created (piece 0.2), which reverses `docs/repo-split-plan.md` section 7, "Decided (programmer, 3 Dec 2026): there is no `Malp.Core` for now", and the same words in `docs/plan-chappaai-exe.md` (its rule table, "there is no `Malp.Core` yet"). Why: that decision rested on every meter file being used by shared code. Section 5's open bullet already named the cut that removes this (`CalendarView`, `MonthChartView` and `HistoryPalette` to `MALP.App`, and `HistoryStore` no longer needing `Statistics`), section 7 itself says MALP's repository then takes what only it uses, and without the cut `sgc-shared` would carry about 170 meter tests and a dozen meter files that no app in Puddle Jumper's or Chappa'ai's repository runs. 0.2 therefore also edits the two documents (see its Touches), so the three agree.

| File | Goes to | Note |
|---|---|---|
| `Sgc.Core/Allowance.cs`, `Quality.cs` (without `NetworkAddress` and `Outage`), `ConnectionCheck.cs`, `NetworkUsage.cs`, `UsageCorrection.cs`, `Statistics.cs`, `Calendar.cs`, `MonthChart.cs` | MALP: `src/Malp.Core` | section 2's list covers `QualityExport` as "`Quality*`", but see the next row. **Decided here:** `QualityBar.cs` is not meter code and stays in `sgc-shared` with its `QualityBarTests` (4). It holds `Footprint`, `FootprintSample`, `Footprint.Measure` and `Footprint.ReadmeText`, which measure an app's idle footprint in general, and Chappa'ai's own release checklist (`.github/RELEASE_CHECKLIST.md`, step 7) names `Footprint.Measure` in `src/Sgc.Core/QualityBar.cs`; `tools/Split-Repos.ps1` keeps that checklist only for Chappa'ai. The earlier grep covered `src` only and missed this. Why: moving it would leave Chappa'ai's release step naming a file and type Chappa'ai no longer has. Also **decided here:** `NetworkAddress` (`IsPublicIPv4`, `HopKind`) is split out of `Quality.cs` into its own `Sgc.Core/NetworkAddress.cs` and stays in `sgc-shared`, with its two `QualityTests` theories (`PublicAddresses`, `TheNextRouter`) moving to a new `NetworkAddressTests`. Why: `DependencyRuleTests.TheShapeTheSplitIsAimedAtIsAccepted` lets Chappa'ai reference only `Sgc.Core`, `Sgc.Shell` and `Chappaai.Tor`, and after the split `Malp.Core` is in another repository. |
| `Sgc.Core/QualityExport.cs`, with `Outage` (the record, split out of `Quality.cs` into its own `Sgc.Core/Outage.cs`) | stay in `sgc-shared` | **Decided here:** the CSV writer stays in the library, not in `Malp.Core`. Why: `docs/plan-chappaai-exe.md` row 58 and piece 32 build Chappa'ai's History CSV on it and add `RelayDailyHeader` and a relay-only mode to it (a library change); `ChappaaiDailyHeader` with the tor columns is already in the file (line 32). Once `Malp.Core` is in another repository, `Chappaai.App` could not reach it, because `DependencyRuleTests.TheShapeTheSplitIsAimedAtIsAccepted` lets Chappa'ai reference only `Sgc.Core`, `Sgc.Shell` and `Chappaai.Tor`. MALP uses it from the library (it already holds `MalpDailyHeader`). `QualityExportTests` (18) stay with it, and 0.2 does not touch `QualityExport.cs`, so it can be done before or after Chappa'ai's piece 32 with no conflict. |
| `Sgc.Core/Link.cs`, `WindowsLinkReader.cs` | MALP: `src/Malp.Core` | **Decided here:** section 2 lists them in the library, but in `src` only `ConnectionCheck` uses anything from `Link.cs` (the `LinkKind` type) and nothing uses `WindowsLinkReader` (only `LinkTests` does), as section 5 found. Both are meter-only in effect. |
| `Sgc.Shell/CalendarView.cs`, `MonthChartView.cs`, `HistoryPalette.cs` | MALP: `src/MALP.App` | meter-only views (section 5's first option) |
| `Sgc.Core/HistoryStore.cs`, `Formats.cs`, `SettingsStore.cs`, `PrivacySwitch.cs`, `ErrorLog.cs`, `StartWithWindows.cs` | stay in `sgc-shared` | used by Chappa'ai or Puddle Jumper |
| Their tests (`AllowanceTests` 8, `CalendarTests` 10, `ConnectionCheckTests` 65, `LinkTests` 11, `MonthChartTests` 13, `NetworkUsageTests` 17, `QualityTests` 5 (the other two theories become `NetworkAddressTests`), `StatisticsTests` 8, `UsageCorrectionTests` 16; `HistoryViewsTests` 18), and 0.1's `MeterParityTests` with its `Fixtures/meter/` folder | `tests/Malp.Core.Tests` (fixtures and `MeterParityTests` included), `tests/MALP.App.Tests` | counts are `[Fact]`/`[Theory]` attributes; the library classes add up to 153 (`QualityExportTests`, 18, stay in the library) |

The first knot: `HourReading.ToSlot()` in `HistoryStore.cs` returns `ProbeSlot`, which is declared in `Statistics.cs`. **Decided here:** `ProbeSlot` moves into `HistoryStore.cs` (a plain record, shared), `Statistics` goes to `Malp.Core`. Why: it is the smallest cut that keeps `HistoryStore` whole for `Chappaai.Tor` and lets `Statistics` leave.

There is no second knot: `tests/Sgc.Core.Tests/HistoryStoreTests.cs` (`ADayKeyIsAsciiDigitsWithNothingAfter`, line 363) calls `QualityExport.DailyCsv`, and because `QualityExport` stays in the library with its tests, that assertion stays where it is and the library's tests still compile.

## 5. Order of building

Each numbered piece is one branch. "Touches" names only that piece's projects; a piece that changes the library says **shared library** (it is reviewed as such and, after the split, made in `sgc-shared` and pinned by MALP in an ordinary commit). Test classes marked new do not exist yet. Pieces 0.x are in this repository; the rest are in MALP's.

### 5.0 Before the split (this repository)

**0.1 Parity fixtures from the PowerShell meter.** Branch `test/malp-parity-fixtures`.
- Touches: `tests/Sgc.Core.Tests/Fixtures/meter/` (new JSON files; 0.2 moves them with `MeterParityTests` to `tests/Malp.Core.Tests/Fixtures/meter/`, where MALP's repository gets them) and a developer script beside `Test-Chappaai.ps1` that loads the functions by AST, as `Test-Chappaai.ps1` already does (`Get-Fn`), and never starts the widget.
- Records inputs and outputs of `Select-MeterNics`, `Get-AlertChoices`, `Update-SpeedAlert` (timing on recorded rates), `Update-AllowanceNotify` (which notices fire on a given history), `Format-Rate`, `Get-NiceMax`, `Get-LegStats`, `Get-RespSummary`, `Get-Bufferbloat`, `Get-RespView`, `Get-OutageSummary`, `Get-AllowanceStatus`, `Get-AllowancePace`, `Get-DayUse`, `Read-OutageFile` (good, locked, damaged, and a file with a start time later than the clock), `Export-HistoryCsv` and `Repair-AllowanceCfg`. Three more, because pieces 4, 5 and 6 compare against them and have nothing else to compare with once `Chappaai.ps1` is gone: **`Tick`** (the busy score with decay 0.85, the sleep gap over 5 s, a counter wrap, a vanished adapter, session totals; `Test-Chappaai.ps1` already runs `Tick` on its own clock with stand-ins, `Invoke-TestTick`), **`$script:ProbeWorker`** (the probe sequence on a scripted fake network: router leg and fallback, TTL steps, the provider hop search and its step back after 1.1.1.1, gateway re-reads at 60 s, a new gateway restarting the search, never past three routers; `Test-Chappaai.ps1` already pulls the worker out by AST, line 1749) and the three-silent-probe outage rule of **`Update-Responsiveness`** (when an outage starts and ends, and its kind).
- Depends on: nothing. Tests: new `MeterParityTests` (library side, for the code that already exists; the `Tick`, `ProbeWorker` and `Update-Responsiveness` recordings wait for pieces 4, 5 and 6 and are marked so).
- Done when: every fixture is read by a C# test that passes against the existing `Sgc.Core` code or is marked as waiting for a named piece below. Why first: after the split `Chappaai.ps1` is not in MALP's repository, and the fixtures are what the C# must match.

**0.2 Cut `Malp.Core` (repo-split section 5, its open bullet).** Branch `refactor/malp-core-cut`. **Shared library.**
- Touches: `src/Sgc.Core`, `src/Sgc.Shell`, new `src/Malp.Core`, the test projects, `DependencyRuleTests`, `tools\Split-Repos.ps1` (the rules, the `Edit-Solution` keep list and the `Edit-Workflow` step map), `.github/workflows/build.yml`, `Chappaai.sln`, `docs/repo-split-plan.md` (section 5's open `Malp.Core` bullet becomes done, section 7 records the new decision and why, section 4's file list), `docs/plan-chappaai-exe.md` (its rule table's "there is no `Malp.Core` yet" row).
- Does the moves in section 4, `ProbeSlot` included, `NetworkAddress` and `Outage` out of `Quality.cs` (each into its own file, staying in `Sgc.Core`; `QualityExport.cs` and its tests do not move), and 0.1's fixtures and `MeterParityTests` to `Malp.Core.Tests`; `MALP.App` references `Malp.Core` and `Sgc.Shell`.
- Also takes in the #10 spike, so that 11a has code in MALP's repository to build on. `worktree-wf_8fac094c-acd-3` (`05b9eed`) is an unmerged branch of this repository holding two files, `src/Chappaai.Core/UsageFill.cs` and `tests/Chappaai.Core.Tests/UsageFillTests.cs` (15 tests); `tools\Split-Repos.ps1` clones with `--single-branch`, so nothing off the branch being split reaches the new repository, and no rule owns `src/Chappaai.Core`. 0.2 checks those two files out of the spike's commit into `src/Malp.Core/UsageFill.cs` and `tests/Malp.Core.Tests/UsageFillTests.cs` with the namespace `Malp.Core`, unchanged otherwise (their five defects are 11a's work). The branch itself is then not needed.
- Visibility for the moved tests. `tests/MALP.App.Tests` references `MALP.App` with `ReferenceOutputAssembly=false` ("not used by the code"), so it cannot see `CalendarView`, `MonthChartView` or `HistoryPalette`: 0.2 makes it a real reference. `HistoryViewsTests` also uses internals: `CalendarView.TitleBlock` (internal, moves with the view) and `Contrast.Force` (internal in `Sgc.Shell`). So `MALP.App` gets `InternalsVisibleTo MALP.App.Tests`, and `Sgc.Shell` (shared library; its list names only `Chappaai.App.Tests`, `PuddleJumper.App.Tests` and `Sgc.Shell.Tests`) gains `MALP.App.Tests`. `Malp.Core` gets `InternalsVisibleTo Malp.Core.Tests`, because `LinkTests` uses the internal `Wlan` class and the tests also reach the internal `Allowance.Status` overload and `NetworkUsage.IsDay`.
- `CalendarView`, `MonthChartView` and `HistoryPalette` leave `Sgc.Shell`, so `tests/PuddleJumper.App.Tests/WindowLookTests.cs` (`ColoursInCodeAreOnlyTheLogoAndTheTrayArtwork`) changes in the same commit: it scans only `PuddleJumper.App` and `Sgc.Shell` and fails if an allowed file is gone. The three entries and their reasons move to a colour check for `MALP.App`'s own sources (new, same rule), so the colours-in-code rule still covers them.
- `tools\Split-Repos.ps1`: a rule giving `^src/Malp\.Core/` and `^tests/Malp\.Core\.Tests/` to `malp` (today it gives MALP only `src/MALP.App`, `tests/MALP.App.Tests` and `assets/logo-malp`). Documents too, because a path that matches no rule stops the run (line 80) and no rule matches `docs/plan-malp-exe.md` or `docs/plan-chappaai-exe.md` today: `^docs/plan-malp-exe\.md$` goes to `malp`, `^docs/plan-chappaai-exe\.md$` to `chappaai`, and `^docs/design/` (owner `pj`, line 99) is narrowed to `^docs/design/(?!chappaai-malp/)` with `^docs/design/chappaai-malp/` going to `malp` with a copy to `chappaai` (the round 3 brief and its pictures are cited by both plans; MALP's layout options P-A to P-C are in it, and Puddle Jumper's tests do not draw it); `malp = @('MALP.App', 'MALP.App.Tests')` in `Edit-Solution` gains `Malp.Core` and `Malp.Core.Tests`; the `Edit-Workflow` map gains `'Test Malp.Core.Tests' = 'malp'`. `.github/workflows/build.yml` gets a `Test Malp.Core.Tests` step beside the others, or the moved tests stop running in CI.
- Depends on: 0.1. Tests: the moved classes unchanged apart from the changes above (the project reference and `InternalsVisibleTo` entries included); `DependencyRuleTests` already names `Malp.Core` in its shape check, so it only gains `Malp.Core` in `KnownSrc` and `Malp.Core.Tests` in `KnownTests`.
- Done when: the solution builds with warnings as errors, the test total is unchanged apart from the new colour check for `MALP.App`'s sources and the 15 `UsageFillTests` (`NetworkAddressTests` holds only tests moved out of `QualityTests`, so it adds none; the moved tests all still run, in CI too), and the dry run of `tools\Split-Repos.ps1` puts the moved files, this plan and the round 3 brief in MALP's repository.

**0.3 Chappa'ai keeps the settings for MALP (a requirement on the Chappa'ai plan, listed so it is not lost).**
- `docs/plan-chappaai-exe.md` piece 1 (`fix/settingsstore-keeps-unknown-keys`) makes `SettingsStore` keep keys it was not told about, so the Chappa'ai .exe need not declare the meter's keys as file-only. **Decided here:** this plan relies on that piece, not on a file-only list. Why: piece 2 reads more than the meter keys (`KeepOnTop`, `HideOverFullScreen`, `WidgetVisible`, `Theme`, `KeepHistoryAndLogs`, `SettingsHeight`, `NotifyBridgeDown`), and a list would have to name them all and keep up with the widget.
- Done when (on the Chappa'ai side): a Chappa'ai test saves over a widget-written `settings.json` and every key piece 2 reads is still there, meter or not.

**0.4 Chappa'ai reads MALP's published total (a requirement on the Chappa'ai plan).**
- Piece 7 publishes `%APPDATA%\MALP\allowance-total.json`; `docs/plan-chappaai-exe.md` has no piece that reads it (its only allowance mention is row 60, "nothing in Chappa'ai"). Chappa'ai's plan needs a piece that reads the file, or #80's decision is dropped and Chappa'ai shows no allowance.
- Done when: that piece exists in the Chappa'ai plan, or the owner has dropped the decision (question 3 below).

**0.5 Chappa'ai builds its shared desk-widget code in the library (a requirement on the Chappa'ai plan).**
- `docs/plan-chappaai-exe.md` builds most of S2 to S6 (below) inside Chappa'ai's own projects: piece 29 puts placement, the full-screen step-aside, the hotkey, the session-ending save and the lock pause in `src/Chappaai.App/WidgetPlacement.cs` and does not mark it [library]; piece 25 puts the notices in `src/Chappaai.Tor/RelayNotices.cs` on top of `ITrayIcon.Notify`, so there is no shared notification queue. After the split MALP would have to lift that code out of `Chappaai.App` or write it again. **Decided here:** the Chappa'ai plan makes those two pieces [library] for the shared parts (the notification queue, the window-message hooks, the desktop state, the hotkey wrapper, the placement maths), leaving in `Chappaai.App` only what names Chappa'ai. Why: Chappa'ai is built first, the code is the same, and the library is where the second app finds it.
- Done when (on the Chappa'ai side): pieces 25 and 29 carry the [library] mark and the S2 to S6 test classes named below. If the owner would rather keep them in Chappa'ai, those five rows are MALP's own work, built in `sgc-shared` on top of Chappa'ai's, and nothing else here changes.

### 5.1 Shared pieces MALP needs

Chappa'ai is built before MALP, but its plan builds only some of these in the library. Where each comes from is in the third column; "MALP builds it" means MALP's branch makes it, **shared library**, with the tests named. The branch is `feat/shared-<piece>-80` (for example `feat/shared-notifications-80`), made by whichever plan reaches it first.

| # | Piece | Built by | Today | Tests |
|---|---|---|---|---|
| S1 | App shell and tray seams in `Sgc.Shell`: `AppShell`, `ShellParts`, `IMainWindowHost`, `LookWatcher`, `ITrayIcon`, `ITrayTimer`, `ShellTrayIcon`, `DispatcherTrayTimer`, `UnexpectedErrors`, `NoticeLimit`, `BrandWindow`, `DialogLook`, `ConfirmWindow`; H.NotifyIcon.Wpf referenced from the library | Chappa'ai pieces 2 and 3 [library] | all internal to `PuddleJumper.App` except `ConfirmWindow`, which is public (still inside that assembly) | the moved `PuddleJumper.App.Tests` classes, re-pointed |
| S2 | Notification service: quiet balloon, title 63 and text 255 characters, last 8 click targets, 30 s freshness | Chappa'ai piece 25 builds the notices in `Chappaai.Tor`; library per 0.5 | `Send-Notification`, `ChappaaiNotify` in the script | new `NotificationQueueTests` |
| S3 | Window-message hooks: session ending (save first, re-arm on cancel), theme and contrast change, keep-behind z-order with bring-forward, display off | Chappa'ai piece 29 in `Chappaai.App`; library per 0.5 | `ChappaaiWindowEvents`, `ChappaaiDisplay` in the script | new `WindowEventsTests` |
| S4 | Desktop state: workstation locked, full-screen monitor, window covered | Chappa'ai piece 29 in `Chappaai.App`; library per 0.5 | `ChappaaiDesk` in the script | new `DesktopStateTests` (fakes; the real desktop by hand, section 9) |
| S5 | Global hotkey wrapper with `Registered` | Chappa'ai piece 29 in `Chappaai.App`; library per 0.5 | `ChappaaiHotkey` in the script | new `HotkeyTests` |
| S6 | Widget placement in physical pixels, saved position, work-area limit, corner move, edge snapping; `ScreenFollower` reachable or a public placement API | Chappa'ai piece 29 in `Chappaai.App`; library per 0.5 | `Save-WinPos`, `Limit-ToWorkArea` in the script; `ScreenFollower` is `internal` | `ScreenFollowerTests` plus new `WidgetPlacementTests` |
| S7 | Live graph control: frozen point collections, mirrored or shared scale, eased "nice" maximum, newest-point dot, high-contrast dashed up line | Chappa'ai piece 27 [library] (`Sgc.Shell/LiveGraph.cs`) | `ChappaaiDraw`, `Set-Series`, `Redraw` in the script | new `LiveGraphTests` (pixels in light, dark, high contrast) |
| S8 | App folder by name: `ErrorLog.DefaultAppDir` names Chappa'ai; `HistoryStore.Import`'s error says "Chappa'ai"; `PrivacySwitch`'s own-files pattern is one fixed list | MALP builds it: the Chappa'ai plan has no piece for it (its piece 4 is the elevated vocabulary) | as stated | `ErrorLogTests`, `PrivacySwitchTests`, `ChappaaiPrivacyTests` stay green; new cases for a second app's folder and list |
| S9 | (Replaced 8 Dec 2026 by the family's WiX kit, sgc-labs/sgc-shared#42; rewritten when the kit exists.) Velopack per-user packaging template, family splash, update check with the verified-update rule of sgc-labs/Chappaai#40, quit-for-uninstall signal | MALP builds it: Chappa'ai's piece 23 packs per machine with `PjPack` and has no per-user template | Puddle Jumper's per-machine packaging; spike branch `worktree-wf_8fac094c-acd-4` | the packaging tests of the template |

Each S piece is done when its named tests pass in the library and both apps' tests are still green.

**Decided here** (S8): `PrivacySwitch` takes the app's list of own file names, with Chappa'ai's list unchanged. Why: MALP adds files of its own (below), and `ChappaaiPrivacyTests` holds Chappa'ai's list to the widget's.

### 5.2 Layout-independent (MALP repository)

**1. App bootstrap.** Branch `feat/malp-bootstrap-80`.
- Also: `ErrorLog`'s 10-minute tooltip line (`Get-ErrorTip`) with path scrubbing, and the unreadable-settings tooltip line (`Write-CfgUnreadable`), as lines the tray tooltip can carry (shown by 13).
- Touches: `src/MALP.App` (`Program.Main`, `App.xaml` merging `Brand.xaml`, `BrandTheme.Follow`, `TextScale.Watch`, `SingleInstance.TryAcquire("MALP.SingleInstance", …)`, `ErrorLog` on `%APPDATA%\MALP`, `UnexpectedErrors`), `tests/MALP.App.Tests`.
- Depends on: 0.2, S1, S8. Tests: new `MalpStartupTests` (one copy; a second wakes the first; `--tray` starts hidden; no file written when keeping is off), existing `ProgramManifestTests`, `BuildOutputTests`, `AssetOwnershipTests`.
- Done when: `MALP.exe` starts to an empty hidden-able window, one copy at a time, with no file outside `%APPDATA%\MALP`.

**2. Settings and the first-start copy from Chappaai.** Branch `feat/malp-settings-migration-80`.
- Touches: `src/Malp.Core` (new `MalpSettings`: the key table, defaults as `$script:Cfg` has them, `Repair-AllowanceCfg`'s range rules: reset day 1 to 28, no negatives, no NaN or huge values; new `MeterMigration`), `tests/Malp.Core.Tests`.
- Keys kept: `Unit` (Mbps), `Adapter`, the `Allowance*` keys, `Responsiveness` (off), `ResponsivenessTarget`, `AlertBps`, `NotifyOutage`, `KeepOnTop`, `HideOverFullScreen`, `WidgetVisible`, `Theme`, `KeepHistoryAndLogs`, `SettingsHeight`. Dropped: `Opacity`, `Background`, tints, `GraphColours`, `Separate`, `ShowTor`, `ShowMeter`, and every position key (`Left`, `Top`, `Placed`, `PosX`, `PosY`, `PosPx`, `PosPanel`): positions start fresh because the window size changes anyway, and `PosX` and `PosY` mean nothing without the `PosPx` and `PosPanel` flags that define them.
- Migration: on a first start with no `%APPDATA%\MALP\settings.json`, read `%APPDATA%\Chappaai\settings.json` read-only and take the kept keys; an unreadable Chappa'ai file is skipped and said once. `NotifyOutage` missing in an old file inherits `NotifyBridgeDown`, as the widget does at start-up.
- Depends on: 1, 0.3. Tests: new `MalpSettingsTests`, `MeterMigrationTests` (with the 0.1 fixture of `Repair-AllowanceCfg`; a Chappa'ai file is byte-identical after the copy).
- Done when: a settings file written by the widget gives MALP the same unit, adapter, allowance, correction and quality choices, and Chappa'ai's file is untouched.

**3. History and outage stores, and the first-start import.** Branch `feat/malp-history-outages-80`.
- Touches: `src/Malp.Core` (new `OutageStore`: read, damaged file copied to `outages.json.damaged-<date>`, never saved over an unreadable file, temp-and-swap save, keep switch; new `HistoryImport`), `src/MALP.App` (5-minute background save, save on quit and on session ending via S3).
- Retention: outages 3 years (sgc-labs/Chappaai#61); `CalendarMonth.OutageDaysKept` follows (it is 30 today), and the calendar's tooltip wording is checked against it (#4).
- Import: Chappa'ai's `history.json` day slots 0 and 1 (PC down and up), slots 7 to 9 (probes), `hours`, and `minutes` with slots 0 and 1 (PC bytes) and 10 to 13 (probes) kept and slots 2 to 9 (the service's bytes, clients and peers, as `HistoryStore.cs` documents) zeroed; day slots 2 to 6 (relay) are not copied. Chappa'ai's `outages.json` is copied whole.
- Depends on: 2, S3, S8. Tests: new `OutageStoreTests` (from the 0.1 fixtures: locked, damaged, clock put back), `HistoryImportTests` (v1 and v2 files), existing `HistoryStoreTests`.
- Done when: MALP shows the same 400 days of PC use and the same outages the widget showed, and both of Chappa'ai's files are unchanged.

**4. Counter sampler.** Branch `feat/malp-sampler-116`.
- Touches: `src/Malp.Core` (new `INicSource`, `WindowsNicSource` over `NetworkInterface`, new `MeterSampler`), `tests/Malp.Core.Tests`.
- Behaviour: adapters that are up, not loopback, not tunnel; list cached 10 s, counters read each sample with the IPv4 fallback; `MeterAdapters.Select` for the gateway rule (sgc-labs/Chappaai#116); busy score with decay 0.85 or the chosen adapter; a gap over 5 s (sleep) adds nothing; counter wrap and a vanished adapter add nothing; feeds `HistoryStore.Add` with zeros in the relay slots.
- Depends on: 3. Tests: new `MeterSamplerTests` (fake source: wrap, vanish, sleep gap, the busiest pick, tunnel filtered), the 0.1 `Select-MeterNics` fixtures.
- Done when: on recorded counter sequences the totals equal the script's to the byte.

**5. Prober and hop search.** Branch `feat/malp-prober-55`.
- Touches: `src/Malp.Core` (new `IPinger`, `ITcpTimer`, `IGatewaySource` seams, new `Prober`, `HopSearch`; Windows versions over `Ping`, `PingOptions` and `TcpClient`), `tests/Malp.Core.Tests`.
- Rules kept from `$script:ProbeWorker`: every 3 s; router leg by echo, else TCP connect to 80 or 443 with nothing sent; provider hop by TTL toward 1.1.1.1, second router unless it has a home address, then the third, never past three (sgc-labs/Chappaai#121), fewer once a probe reached 1.1.1.1 (sgc-labs/Chappaai#145); the chosen target must pass `NetworkAddress.IsPublicIPv4`, no names; gateway re-read every 60 s, hop every 10 min (every minute while none); a new gateway restarts the search; stop checked between steps.
- **Decided here:** loss is counted on the probe the leg is judged by, not only when the fallback also fails (#80's open point 1). Why: hiding real Wi-Fi loss makes Check connection's verdicts (#5) wrong; the fallback still gives the latency when echo is blocked, and the leg says which method it used.
- **Decided here:** with a full-tunnel VPN the limit stays and is stated (#80's open point 2). Why: telling the VPN's router from the home router needs data from real tunnels, which is #139's recording; the limit is revisited there.
- Depends on: 4 (the load figure for bufferbloat). Tests: new `ProberTests`, `HopSearchTests` (a fake network: home second router, CGNAT, silent hops, 1.1.1.1 answering at hop 2, gateway change, never TTL 4).
- Done when: on fakes the probe sequence equals the script's step for step, and no test sends a real packet.

**6. Outage detector, quality view text and outage notices.** Branch `feat/malp-quality-view-55`.
- Touches: `src/Malp.Core` (new `OutageDetector`: three silent internet probes, kind "internet" or "local network" from the router result; new `QualityView`: the port of `Get-RespView`'s line, tooltip, method and "Next:" advice; new `OutageNotifier`: after 2 minutes, "back" with its length, only while quality is measured), `src/MALP.App` (wiring to S2).
- Depends on: 3, 5, S2. Tests: new `OutageDetectorTests`, `QualityViewTests` (0.1 fixtures of `Get-RespView`, `Get-RespSummary`, `Get-Bufferbloat`), `OutageNotifierTests`.
- Done when: every fixture's text matches, and a 9 s silence makes one outage of the right kind.

**7. Allowance notices and the published total for Chappaai.** Branch `feat/malp-allowance-49`.
- Touches: `src/Malp.Core` (new `AllowanceNotifier`: 80% and 100% once a period, daily amount once a day (sgc-labs/Chappaai#102), reset when the limit changes; new `AllowanceTotalFile`), `src/MALP.App` (S2 wiring).
- sgc-labs/Chappaai#80 decided that when both apps are installed MALP owns the allowance and Chappa'ai reads MALP's published total. **Decided here:** it is a small file, `%APPDATA%\MALP\allowance-total.json` (period start, bytes counted, limit, written each minute through temp and swap), not a pipe. Why: Chappa'ai reads it at its own pace and MALP need not be running. With keeping off it is not written and is deleted with the kept files. Why: the switch promises nothing about use is written.
- Depends on: 3, 4, S2, S8, 0.4. Tests: new `AllowanceNotifierTests` (0.1 fixtures of `Get-AllowanceStatus` and `Get-AllowancePace`), `AllowanceTotalFileTests` (format, atomic write, absent when keeping is off).
- Done when: the notices fire exactly as `Update-AllowanceNotify` does on the same history, and the file's format is written down in `docs/MALP-history.md`. Chappa'ai reading it is 0.4.

**8. Export, headless CSV, back up and delete.** Branch `feat/malp-export-107`.
- Touches: `src/Malp.Core` (new `MinuteCsv` for the by-minute file of `Export-HistoryCsv`), calling the library's `QualityExport.DailyCsv` with `MalpDailyHeader`, `OutagesCsv` and `ProviderSummary` (`QualityExport` stays in `sgc-shared`, section 4), `src/MALP.App` (`--export-csv <path>` writes and exits without a window or the single-instance lock), `docs/MALP-history.md` (files, fields, units, restore).
- Depends on: 3. Tests: new `MinuteCsvTests`, `ExportCommandTests`; existing `QualityExportTests`.
- Done when: `MALP.exe --export-csv` writes both files with only invariant-format numbers, and the doc's every field is checked by a test (verify-every-claim rule).

**9. Check connection runner.** Branch `feat/malp-check-connection-117`.
- Touches: `src/Malp.Core` (new `CheckRunner`: 20 probes to the router, 20 to the first hop, the chosen address if set, optional DNS lookup only of the system's own resolver; builds `CheckInput` for `ConnectionCheck.Judge`).
- #1: a link with no gateway address is not judged "no way out" when the first hop or DNS answers. **Decided here:** until #139's recordings exist, such a link gets the verdict "not measured" with its reason, never "no way to the internet". Why: a wrong verdict is worse than none.
- #117's burst trial (4 probes per 3 s): run as a measurement on the test PC; adopted only if loss reads steadier. The figure in #80's open point 3 (about 2.7 packets a second) is the one to quote.
- Depends on: 5. Tests: new `CheckRunnerTests` (fakes, the #1 cases), existing `ConnectionCheckTests`.
- Done when: every `ProblemPlace` is reachable from a fake network, and no third-party address is contacted unless the person set one.

**10. Link details (#6).** Branch `feat/malp-link-108`.
- Touches: `src/MALP.App` (calls `WindowsLinkReader.Read` for the picked adapter each probe cycle while the tooltip detail is on; `BandWatch.Next` for the optional notice, off by default).
- Depends on: 5, S2. Tests: existing `LinkTests`; new `LinkWiringTests` (a fake `ILinkReader`: WLAN service stopped returns a `LinkInfo` without error; nothing of the BSSID reaches a log or report).
- Done when: real-hardware checks on Wi-Fi 5, 6 and 6E and Ethernet are recorded in #6, and nothing asks for location consent.

**11a. Windows' usage counters: defects and the reader (#10).** Branch `feat/malp-usage-fill-104`. Merges without the comparison. The code is the spike's, brought into MALP's repository by 0.2.
- Touches: `src/Malp.Core/UsageFill.cs` (already there from 0.2, which took it from the spike), `src/MALP.App` (the WinRT reader only there), `tests/Malp.Core.Tests/UsageFillTests.cs`.
- First the five defects the spike found: whole-hour starts only; the picked adapter's profile only (match `NetworkAdapterId`), not every profile; fill only after every query succeeded, re-read the last two hours; the record in its own file (`usage-fill.json`), not in `history.json`; prune at 400 days, fill on the save thread.
- **Decided here:** the WinRT call is carried by C#/WinRT embedded mode limited to `Windows.Networking.Connectivity`; the full SDK projection (about 25 MB) only if that fails, measured first. Why: WPF cannot be trimmed, and the size is paid by every install. It is decided here in 11a, not in 11b, because 11a builds the reader and piece 12 (connection profiles) reuses the same plumbing and depends only on 11a.
- Done when (11a): the five defects have tests, `UsageFill` builds as `Malp.Core`, the carrier is chosen with the installed size measured, and nothing calls it yet.

**11b. Windows' usage counters: comparison and switch on.** Branch `feat/malp-usage-fill-on-104`, after days of MALP's own history exist.
- The accuracy comparison against MALP's own days; the fill is switched on only if they agree within a stated margin.
- **Decided here:** gaps are filled back to the start of the current allowance period, never earlier than that or than 59 days. Why: it makes the first month's allowance right, which is what the fill is for, without counting months the person never asked to measure. The README sentence "time it was not running is not counted" changes in the same commit.
- Depends on: 11a for 11b; 11a depends on 3, 4. Tests: `UsageFillTests` (15, plus the defect cases), new `UsageFillFileTests`.
- Done when (11b): an hour is never counted twice across passes, and the History tooltip says how many hours came from Windows.

**12. Per-network allowance (#9).** Branch `feat/malp-network-allowance-105`.
- Touches: `src/MALP.App` (connection-profile name and gateway for `NetworkIdentity`, the same WinRT plumbing as 11), `src/Malp.Core` (`NetworkUsage` persisted to `networks.json`, fed by the sampler, `UsageCorrection` with a `NetworkKey`).
- Profile names and gateways never go into a status report, the CSV or a log.
- Depends on: 4, 7, 11a. Tests: existing `NetworkUsageTests`; new `NetworkUsageFileTests`, `NetworkIdentityReaderTests` (fake profiles).
- Done when: an allowance set for one network counts only that network's days, and keeping off writes no `networks.json`.

**13. Tray model and mark.** Branch `feat/malp-tray-80`.
- Touches: `src/MALP.App` (new `MalpTrayModel`: tooltip "MALP – Online, connection good" kept within 127 characters by MALP's own constant `MalpTrayModel.MostTooltipCharacters` (Windows' own limit for the C# apps; the 63 in `Chappaai.ps1` is a .NET Framework limit that does not apply). Puddle Jumper's `TrayModel.MostTooltipCharacters` is in `PuddleJumper.Core`, which MALP may not reference (`DependencyRuleTests`) and does not receive; `MalpTrayModelTests` pins the number and cuts with an ellipsis as Puddle Jumper's does; level green, amber (poor quality or 80%), red (offline or 100%), ring while measuring; tooltip also carries the error line and the unreadable-settings line from 1; menu per round 2: status line, History… (bold), Check connection…, Keep on top, Settings…, About MALP, Hide to tray or Show window, Quit MALP; the MALP pixel maps embedded into a `TrayMarkSet`).
- The level maps onto `SummaryLevel` for `TrayIconPainter`. A 32 px tray map without tile does not exist in `assets/logo-malp/src`; until sgc-labs/Chappaai#268, 32 px uses the vector rule of `assets/logo-malp/tray-spec.md`.
- Depends on: 1, 6, 7, S1. Tests: new `MalpTrayModelTests`, `MalpTrayMarkTests` (every map parses; the bottom-right corner is clear for the badge).
- Done when: the tray icon shows the right shape and colour for each state on light and dark taskbars and in high contrast, before any window exists.

**14. Packaging and updates.** Branch `feat/malp-package-40`.
- Touches: MALP's packaging files only (Velopack pack id `MALP`, per user, the family splash, `--shortcuts StartMenuRoot`), `src/MALP.App` (update check per sgc-labs/Chappaai#61, quit signal for uninstall, the uninstall question "Keep my settings and history", kept by default).
- Done here, before the windows, so every later branch is tried as an installed copy. The uninstall dialog's look is redone in L8.
- Depends on: 1, S9. Tests: the template's packaging tests run for MALP; new `MalpUninstallTests` (keep and remove both leave nothing of Chappa'ai's).
- Done when: install, update (delta) and uninstall work as a standard user on Windows 11 and in the Windows 10 VM.

### 5.3 Layout-dependent (after the sgc-labs/Chappaai#162 choice)

The layout is P-B (sgc-labs/Chappaai#162, chosen 4 Dec 2026). Each piece follows it and `docs/design/puddle-jumper-design.md`. All of them touch `src/MALP.App` and `tests/MALP.App.Tests` only, unless a shared piece (S1 to S9) is still missing.

**L1. The main window.** Branch `feat/malp-window-162`.
- Shows the figures, the mirrored graph (S7), Today, Quality and Allowance (This month when no allowance is set), and the states Starting, Online, allowance amber and Offline; never blank; every value in its automation name; state changes through `LiveRegion`.
- Depends on: 4 to 7, S7. Tests: new `MalpWindowTests` (each state; the longest texts of round 2's text-fitting table; light, dark, high contrast; Text size 100% to 225%).
- Done when: every state of the chosen mock-up is reproduced and a screen reader hears the values.

**L2. Placement and layer.** Branch `feat/malp-placement-44`.
- Behind windows by default, Keep on top, Hide over full screen (only while on top), Move to a corner, drag, double-click opens History, touch long-press opens the menu, fade in and out, hidden start, saved position, save on session end.
- Double-click opens History when L6a exists; until then it is wired to a no-op placeholder that the Done when below does not count. Depends on: L1, S3, S4, S6. Tests: new `MalpPlacementTests`.
- Done when: a move across monitors at different scaling lands on the pixel, and a full-screen app on the same monitor hides it. Double-click is tested again in L6a.

**L3. Hover card.** Branch `feat/malp-hover-card-162`.
- Round 2's rows (connection, today, allowance), 280 wide, at most 9 rows, never covering the window; #117's richer tooltip lives here.
- Depends on: L1. Tests: new `MalpHoverCardTests`.
- Done when: it fits one screen at 225% Text size.

**L4. Menu, tray wiring and hotkey.** Branch `feat/malp-menu-80`.
- Piece 13's model on the window's context menu and the tray; Ctrl+Alt+Shift+M (S5) with the "shortcut taken" line when it cannot be registered; Esc closes; access keys.
- Depends on: L1, 13, S5; the items History…, Check connection…, Settings… and About MALP open their windows once L6a, L7, L5 and L8 exist, and until then show nothing (the pieces are wired in those branches). Tests: new `MalpMenuTests`.
- Done when: the items that exist work from the keyboard alone; L5 to L8 each add their menu item's keyboard test.

**L5. Settings window.** Branch `feat/malp-settings-window-80`.
- Also: Start with Windows row (`StartWithWindows` with MALP's value name; `--tray`), and Copy status report: a MALP status text with personal names masked (port of `Get-StatusReport`, `Hide-PersonalText`; profile names never in it, piece 12), in About's or Settings' support area as the layout puts it.
- Pages: Allowance (provider figure #11, Applies to #9, daily amount sgc-labs/Chappaai#102); Connection quality (measure, the target only when it matters sgc-labs/Chappaai#119 sgc-labs/Chappaai#158, adapter sgc-labs/Chappaai#116, the flash sgc-labs/Chappaai#42); Window; Units (the choices and the one-line note of sgc-labs/Chappaai#348, as Chappa'ai has them); Appearance (Theme only); Notifications; History and privacy (sgc-labs/Chappaai#163 with MALP's own note; Export, Back up, Delete behind a careful dialog); Updates.
- Depends on: L1, 2, 7, 8, 12, 14, L9. Tests: new `MalpSettingsWindowTests` (focus returns after each change; each row's wording matches the code it controls).
- Done when: every key in `MalpSettings` has a row or is documented as file-only.

**L6a. History window.** Branch `feat/malp-history-106-120`.
- Four tiles, the 24 h mirrored chart, internet latency with loss marks, 30-day bars, `CalendarView` (#4) whose `DaySelected` opens that day's hours, `MonthChartView` (#8), Copy as text, Export.
- Also wires the double-click (L2) and the History menu item (L4). Depends on: L1, 3, 8. Tests: new `MalpHistoryWindowTests`, chart-control tests beside S7.
- Done when: every figure in a chart is also in Copy as text.

**L6b. Statistics sheet, Live/Pause and plan-speed scale.** Branch `feat/malp-statistics-117-138`.
- The Statistics sheet (#5, #2: `Statistics.Of`, `BusyHours`, `Drops`, `Latency` over `HistoryStore.ProbeHours`), Live/Pause on the charts, "Scale to the plan speed".
- Depends on: L6a. Tests: new `MalpStatisticsTests`.
- Done when: no percentile shows without at least 10 readings above it (`Statistics.ReadingsAbove`, so P50 needs 20 readings, P95 about 200 and P99 about 1,000), and the sheet's figures are in Copy as text.

**L7. Check connection window.** Branch `feat/malp-check-window-117`.
- "This PC's connection", Sent / Lost / Slowest / Jitter per leg, the verdict and its Next step, Copy for your provider, Check again, Close.
- Depends on: 9, 10, L1. Tests: new `CheckWindowTests`.
- Done when: every `CheckVerdict` text fits the word budget of the design language.

**L8. First-run welcome, About and the confirm dialogs.** Branch `feat/malp-welcome-about-123`.
- The three-step welcome (one such moment per session, none over a full-screen app); About with the moving mark (#3), the GPL notice, Licence, Source code, What's new and Uninstall… on the left; "Uninstall MALP?".
- Depends on: L1, 14. Tests: new `MalpWelcomeTests`, `MalpAboutTests` (the mark stops when hidden, covered, locked or with reduced motion).
- Done when: the welcome's allowance and quality answers land in `MalpSettings`.

**L9. Speed alert flash (sgc-labs/Chappaai#42).** Branch `feat/malp-speed-alert-42`.
- Ten seconds at or above the level, two pulses over 2.4 s, at most once a minute, steady with animations off, the system colour in high contrast, choices in the displayed unit.
- Depends on: L1. Tests: new `SpeedAlertTests` (0.1 fixtures of `Get-AlertChoices`).
- Done when: it matches the script's timing on recorded rates.

**L10. Snapping beside Chappa'ai and Puddle Jumper.** Branch `feat/malp-snap-162`.
- sgc-labs/Chappaai#80 specified docking over a per-user pipe (12 px); round 2 specified edge snapping to the family's windows within 8 px, Ctrl to place freely.
- **Decided here:** round 2's snapping is built first, with no pipe; the docked pair (moving as one) follows only if testing shows snapping alone is not enough. Why: snapping needs no cross-app channel to secure, and round 2 is the newer design.
- Depends on: L2, S6. Tests: new `SnapTests`.
- Done when: placed together, the windows line up to the pixel at mixed scaling.

### 5.4 Release

**R1. Footprint and the survive-list.** Branch `test/malp-footprint-117`.
- A run on the installed release build feeding `Footprint.Measure`; the README sentence from `Footprint.ReadmeText`, saying which CPU figure it quotes; sleep, resume, monitors, DPI, Explorer restart and Remote Desktop as manual steps in MALP's release checklist. R1 creates that checklist, `.github/RELEASE_CHECKLIST.md` in MALP's repository, because the split gives the file to Chappa'ai only (`tools\Split-Repos.ps1` line 124, and `Edit-Workflow` keeps the lines naming it only for Chappa'ai); it is modelled on Chappa'ai's, whose step 7 names `Footprint.Measure`.
- Touches: `.github/RELEASE_CHECKLIST.md` (new, MALP's), the README's footprint sentence. Depends on: everything above. Tests: `QualityBarTests` (exists) plus the run.
- Done when: the README's figures come from the last release build and `Footprint.IsWorseThan` the previous release is false.

**R2. Parity, then retirement.** No branch of its own: the check in section 7.3, then the meter leaves the PowerShell version (sgc-labs/Chappaai#80).

## 6. Issues mapped to pieces

| Issue | State today | Pieces |
|---|---|---|
| sgc-labs/Chappaai#80 split the meter into MALP | decided in its comments; nothing built | 0.2 to 0.5, 1 to 14 (11a, 11b), L1 to L10 (L6a, L6b) |
| #11 provider correction | model and script done (`UsageCorrection`, `Test-Chappaai.ps1`); branch `feat/allowance-network-and-correction-105-103` merged | 2 (copied with the settings), 7, L5 |
| #10 fill from Windows' counters | spike done; `UsageFill` only on unmerged `worktree-wf_8fac094c-acd-3`, five defects listed | 11a, 11b |
| #9 per-network allowance | model done (`NetworkUsage`, `NetworkIdentity`, `NetworkAllowance`); same merged branch as #11 | 12, L5 |
| #8 12-month chart | `MonthChart`, `MonthChartView` done; branch `feat/history-12month-calendar-106-120` merged | 0.2 (moves), L6a |
| #7 quality in CSV and Copy as text | `QualityExport` done | 8, L6a |
| #6 Wi-Fi in the tooltip | `Link`, `WindowsLinkReader`, `BandWatch` done; not on real hardware | 10 |
| #5 NetSpeedTray designs | `ConnectionCheck`, `Statistics` done (`QualityBar` stays in the library) | 9 (Check connection, burst trial), 8 (headless export, history doc, back up, delete), L3 (richer tooltip), L4 (double-click, bold History, long-press), L6b (Statistics, Live/Pause, plan-speed scale), L7, R1 |
| #4 calendar | `CalendarMonth`, `CalendarView` done; merged | 3 (outage retention), L6a |
| #2 hourly readings for 90 days | done in `HistoryStore` and the script; branch `feat/malp-107-138` merged; open until `Statistics` reads it | 3 (imported), L6b (the sheet reads it) |
| #1 gateway on tunnels and mobile broadband | open; nothing recorded | 9 (the "not measured" rule), section 9 |
| sgc-labs/Chappaai#42, sgc-labs/Chappaai#49, sgc-labs/Chappaai#55, sgc-labs/Chappaai#101, sgc-labs/Chappaai#102, sgc-labs/Chappaai#116, sgc-labs/Chappaai#119, sgc-labs/Chappaai#145, sgc-labs/Chappaai#158, sgc-labs/Chappaai#161, sgc-labs/Chappaai#163, sgc-labs/Chappaai#348 | done in the script | ported by 2 to 9, L5, L9 |
| #3 MALP About | drafts only | L8 |
| sgc-labs/Chappaai#162 layouts | P-B chosen 4 Dec 2026 | L1 to L10 build it |
| #13, #12 | after v1.0 (sgc-labs/Chappaai#61) | not in this plan |

## 7. Tests

### 7.1 What the PowerShell suite covers that must be ported

From `tests/Test-Chappaai.ps1` (counts are `Assert` call sites in each section, read by grep; loops make the run-time counts higher):

| Section | Asserts | Ported to |
|---|---|---|
| Adapters (issue sgc-labs/Chappaai#116) | 4 | `MeterSamplerTests` |
| Formatting | 16 | `FormatsTests` (exists, 12) plus 0.1 fixtures |
| History | 17 | `HistoryStoreTests` (exists), `HistoryImportTests` |
| History window | 14 | `MalpHistoryWindowTests`, `MalpStatisticsTests` |
| Monthly data allowance (issue sgc-labs/Chappaai#49) | 60 | `AllowanceTests`, `UsageCorrectionTests` (exist), `AllowanceNotifierTests`, `MalpSettingsTests` |
| Responsiveness (issue sgc-labs/Chappaai#55) | 33 | `ProberTests`, `QualityViewTests`, `OutageStoreTests` |
| Responsiveness: the router past the home network (issues sgc-labs/Chappaai#55, sgc-labs/Chappaai#121) | 36 | `HopSearchTests` |
| Internet latency in the History window (issue sgc-labs/Chappaai#55) | 15 | `MalpHistoryWindowTests` |
| Outage notifications (issue sgc-labs/Chappaai#55) | 7 | `OutageNotifierTests` |
| Export history to CSV (issue sgc-labs/Chappaai#53) | 5 | `MinuteCsvTests`, `QualityExportTests` (exists) |
| Privacy switch (issue sgc-labs/Chappaai#163) | 25 | `PrivacySwitchTests` (exists), new MALP cases |
| Error log | 8 | `ErrorLogTests` (exists) |
| Speed alert: a quiet flash (issue sgc-labs/Chappaai#42) | 10 | `SpeedAlertTests` |
| A short menu and one Settings window (issue sgc-labs/Chappaai#73) | 25 (meter rows only) | `MalpMenuTests`, `MalpSettingsWindowTests` |
| Tray icon | 18 (state and tooltip rules) | `MalpTrayModelTests` |
| Window placement | 4 (`Get-ClampedPosition`) | `WidgetPlacementTests` (S6), `MalpPlacementTests` |
| Native helpers | 1 of 9 (`ChappaaiDesk.IsLocked`; the TCP counters are the relay's) | `DesktopStateTests` (S4) |
| High contrast | 11 (including the speed alert's glow) | `MalpWindowTests`, `SpeedAlertTests`, `LiveGraphTests` (S7) |
| The widget's header and figures (sgc-labs/Chappaai#164) | 5 (speeds up to 10 Gbps fit their column) | `MalpWindowTests` (the longest texts) |
| Global hotkey | 2 | `HotkeyTests` (S5), `MalpMenuTests` |
| Settings: taller or shorter, never wider (issue sgc-labs/Chappaai#90) | 8 (the `SettingsHeight` key, which piece 2 keeps) | `MalpSettingsTests`, `MalpSettingsWindowTests` |
| The About window pauses while it cannot be seen (issue sgc-labs/Chappaai#121) | 13 | `MalpAboutTests` |

Sections about the relay, setup, tor updates, keep-awake and Snowflake are Chappa'ai's or Puddle Jumper's and are not ported here; so are the sections on elevated tools, the installer, the dialogs and the cap spread across the month (sgc-labs/Chappaai#112, which is the relay's byte cap). 'Appearance: themes, tints and graph colours' (7) and 'Background: Solid, Frosted or Clear' (3) are the widget's: only the theme cases port (to `MalpWindowTests`), because tints, Frosted and See-through go (sgc-labs/Chappaai#162).

### 7.2 What already exists in C# and moves with MALP

The test classes in section 4 (153 attributes from `Sgc.Core.Tests`, 18 from `Sgc.Shell.Tests`; `QualityExportTests` stays in the library) and `tests/MALP.App.Tests` (9: `AssetOwnershipTests` 4, `BuildOutputTests` 1, `BuiltProjectsTests` 1, `ProgramManifestTests` 3).

### 7.3 The parity check before the PowerShell meter is retired

1. **Fixtures:** every 0.1 fixture passes against the C# piece that ports it, with no fixture left "waiting".
2. **Side by side, 7 days, on the test PC and in the Windows 10 VM:** the widget's meter and MALP's installed copy run together, with the widget's relay panel left as it is, because the test PC is the live relay's PC and switching the panel off would stop the keep-awake request and the down and back notices (`Set-ShowTor $false`, `Update-KeepAwake`). Nothing in MALP reads the relay. On days 1 to 6 only one prober runs (MALP's; the widget's "Measure connection quality" off) so the probe load stays as it is today. On day 7 both probers run together, and that one day carries twice the probe load (still never past three routers, IP literals only); the outages are compared that day only, because no other day has an outage logged by both apps. Latency and loss are not compared on day 7, since each prober loads the other's line. Pass: each day's PC down and up within 1% of each other; on day 7 every outage in one app's log has one in the other's whose start is within 3 s and whose kind is the same; the allowance line and pace text identical over a copy of the same history file.
3. **Import:** MALP's first start over a copy of a real widget folder shows the same 30-day bars, totals and outage list as the widget's History, and the copy is byte-identical afterwards.
4. **Wording:** every sentence MALP shows is checked against its code, as sgc-labs/Chappaai#89 did for the widget.

Only then does the meter leave the PowerShell version (sgc-labs/Chappaai#80). **Not known:** whether the widget is still in use by then; Chappa'ai's .exe may already have replaced it (question 2 below).

## 8. Risks

| Risk | How it is handled |
|---|---|
| Meter settings lost before MALP exists: `SettingsStore` drops undeclared keys at its next save, so a Chappa'ai .exe that does not declare them erases them | 0.3: Chappa'ai's piece 1 keeps undeclared keys; `MeterMigrationTests` starts from a file saved by `SettingsStore` with Chappa'ai's table |
| Two apps writing one file | MALP never writes Chappa'ai's folder (section 2); import is read-only with a byte-compare test |
| Probe load or a third party reached: the sgc-labs/Chappaai#121 incident with transit routers and Cloudflare | `HopSearchTests` hold "never TTL 4", the step-back after 1.1.1.1 answers, IP-only targets; no test sends real packets |
| Wrong verdicts on tunnels and mobile broadband (#1) | 9's "not measured" rule; recordings on a real mobile adapter and a WireGuard tunnel before the verdict claims more |
| Loss hidden by fallbacks | 5 counts loss on the judged probe; fixtures updated where the script differed, with the difference written in sgc-labs/Chappaai#55 |
| Windows' counters disagree with MALP (13.4 TB over 59 days on the test PC) | 11b ships only after the accuracy comparison; filled hours are marked and counted in the tooltip |
| Size of the WinRT projection | 11a measures embedded C#/WinRT first; the release notes give the installed size |
| `WindowsLinkReader` reads native structures by byte offset | 10's real-hardware checks on each Wi-Fi generation; a reading that does not parse gives a `LinkInfo` with no Wi-Fi detail, never an error |
| Damaged history or outage file overwritten | `OutageStoreTests` and `HistoryStoreTests` keep the copy-aside and never-save-over rules |
| A hotkey clash with Chappa'ai | MALP uses Ctrl+Alt+Shift+M (sgc-labs/Chappaai#80), Chappa'ai Ctrl+Alt+Shift+N; a taken key is said in the tooltip |
| The full-screen rule fails over a game | S4 plus L2's tests; the rule applies only with Keep on top, as today |
| Shared code changed for MALP breaks Chappa'ai or Puddle Jumper | every **shared library** piece runs both apps' tests; S8 adds, never renames; `DependencyRuleTests` |
| `ScreenFollower` and the Puddle Jumper shell are internal | S1 and S6 make the needed parts public in `Sgc.Shell` rather than add `InternalsVisibleTo` for MALP |
| Layout not chosen | phase 5.2 does not need it; 5.3 waits for sgc-labs/Chappaai#162 |
| CSV columns are a promise | `MinuteCsvTests` and `QualityExportTests` pin the headers; `docs/MALP-history.md` states them |
| Statistics thin for the first 90 days | a percentile shows only with at least 10 readings above it (`Statistics.ReadingsAbove`), so P50 needs 20 readings and P99 about 1,000; the sheet says how many days it has |
| Daylight saving and half-hour zones | unit tests in 11a and L6a with `TimeZoneInfo` passed in; Windows' own buckets on those days are not observed (stated) |
| The look changes at v1.0 (sgc-labs/Chappaai#268) | windows take their colours and marks from the shared tokens and `TrayMarkSet`, so the suite replaces assets, not code |

## 9. What needs the live network or hardware (never in automated tests)

MALP never needs the running Tor relay. These need the real network or hardware instead:

| What | Tested instead by | Real check (by hand, never in CI) |
|---|---|---|
| ICMP echo, TTL-limited probes, TCP connect timing | `IPinger`, `ITcpTimer` fakes; recorded sequences from the script's behaviour | the test PC and the Windows 10 VM behind its own router; no probe past three routers |
| Gateway and hop discovery, CGNAT, second routers | `IGatewaySource` fake networks | the VM on a Hyper-V internal switch behind a VM router, and the test PC's real line |
| Adapter counters, wrap, sleep | `INicSource` fake with recorded counter sequences | the side-by-side run (7.3) |
| Windows' usage counters (#10) and connection profiles (#9) | fake profile readers; captured bucket lists | the accuracy comparison on the test PC |
| Wi-Fi signal and band (#6) | `ILinkReader` fake; synthetic buffers at the declared offsets in `LinkTests` (they check the parser against its own constants, not real `wlanapi` output; piece 10's hardware check records real bytes) | Wi-Fi 5, 6, 6E adapters and Ethernet |
| Mobile broadband and tunnels (#1) | fakes built from the recordings | one mobile adapter and one WireGuard tunnel, recorded once |
| Notifications, tray, hotkey, full screen, lock, session end | seams in S1 to S5 | the installed copy on the test PC; Explorer restart, Remote Desktop, sleep (R1) |
| Install, update, uninstall | the packaging tests | standard account on Windows 11 and the Windows 10 VM |

No automated test sends a real packet, reads the real counters as a pass condition, or touches anything of Chappa'ai's on the PC.

## 10. Questions only the owner can decide

1. **The relay's traffic in MALP's allowance.** The widget can leave tor's own bytes out of the allowance (`AllowanceCountsBridge`), which needs the relay's byte counts. sgc-labs/Chappaai#80 lets Chappa'ai read MALP's total but sends nothing from Chappa'ai to MALP. Recommendation: MALP counts everything the adapter carries (what the provider counts too), the choice goes, and a migrated correction made with the relay left out is dropped with one line saying so. The alternative is a second small file published by Chappa'ai.
2. **The meter between the Chappa'ai .exe and MALP.** Chappa'ai's .exe ships before MALP and has no meter, so anyone moving from the widget to the Chappa'ai .exe loses the meter until MALP ships. Recommendation: accept the gap (v0.9.0 is internal; no public release has the meter), and keep the widget's files untouched so MALP imports them later. The alternative is holding the Chappa'ai .exe's release for MALP. **Answered 4 Dec 2026: accepted.** The Chappa'ai .exe ships first; the release order can change if there is a good reason.

3. **Chappa'ai's allowance.** sgc-labs/Chappaai#80 has Chappa'ai read MALP's published total, but the Chappa'ai plan builds no reader (0.4). Recommendation: add the reader to the Chappa'ai plan, small and last. The alternative is that Chappa'ai shows no allowance and the decision in sgc-labs/Chappaai#80 is dropped.

Everything else in this plan is the programmer's call and is marked where it was made. The layout itself is #162's decision, not this plan's.
