# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
#Requires -Version 7
<#
.SYNOPSIS
Draws MALP's windows, menu and icon again for the independent audit, into docs/audit/screenshots/rendered/ (git-ignored).

.DESCRIPTION
Runs the tests that draw (the trait Draws=Pictures) on the Release build with MALP_DESIGN_OUT set, then every page of the setup window from its
.NET Framework 4.8 build, the one the setup program ships, with the shared library's Sgc.Setup.Net48Run. Then it writes INDEX.md, which says what each
picture is and nothing more. lib/sgc-shared/tools/Invoke-AgyAudit.ps1 -Release runs this first, so a release audit never sees old pictures.
Pictures taken in a virtual machine stay in docs/audit/screenshots/ itself and are not touched. Exit code: 0 done, 1 something failed or drew nothing.
#>
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$out = Join-Path $repo 'docs/audit/screenshots/rendered'
$dotnet = Join-Path $env:LOCALAPPDATA 'Microsoft/dotnet/dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { $dotnet = 'dotnet' }

function Stop-Drawing([string]$Why) { Write-Host $Why; exit 1 }
function Get-Drawn { @(Get-ChildItem -LiteralPath $out -Filter '*.png' -File | Sort-Object Name | ForEach-Object Name) }

if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force }
$null = New-Item -ItemType Directory -Force -Path $out
$env:MALP_DESIGN_OUT = $out
try { & $dotnet test (Join-Path $repo 'tests/MALP.App.Tests') -c Release --filter 'Draws=Pictures' --nologo -v q }
finally { Remove-Item Env:\MALP_DESIGN_OUT }
if ($LASTEXITCODE -ne 0) { Stop-Drawing "The tests that draw failed (exit $LASTEXITCODE)." }
$app = Get-Drawn
if (-not $app.Count) { Stop-Drawing 'The tests drew nothing.' }

$runner = Join-Path $repo 'lib/sgc-shared/tests/Sgc.Setup.Net48Run'
& $dotnet build (Join-Path $runner 'Sgc.Setup.Net48Run.csproj') -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { Stop-Drawing "The setup window's runner did not build (exit $LASTEXITCODE)." }
& $dotnet build (Join-Path $repo 'src/MALP.Setup/MALP.Setup.csproj') -c Release -f net48 --nologo -v q
if ($LASTEXITCODE -ne 0) { Stop-Drawing "The setup window did not build (exit $LASTEXITCODE)." }
& (Join-Path $runner 'bin/Release/net48/Sgc.Setup.Net48Run.exe') --app (Join-Path $repo 'src/MALP.Setup/bin/Release/net48/win-x64/MALP.Setup.exe') 'MALP.Setup.SetupWording' --out $out
if ($LASTEXITCODE -ne 0) { Stop-Drawing "The setup window's run failed (exit $LASTEXITCODE)." }
$setup = @(Get-Drawn | Where-Object { $_ -notin $app })
if (-not $setup.Count) { Stop-Drawing 'The setup window drew nothing.' }

$index = @(
    '# Rendered pictures', '',
    'High contrast is drawn with a stand-in for Windows'' "High contrast black" theme.', '',
    '## The app', '',
    'Drawn from the real windows, menu and icon. Each name says what it is, its state and the look. A name ending in -150 is at 150% scaling, any other at 100%. -225 is 225% text size. An icon-* sheet has the icon at 16, 20, 24 and 32 pixels, each with a copy six times as large.', '',
    ($app | ForEach-Object { "- $_" }), '',
    '## The setup window', '',
    'Drawn from the .NET Framework 4.8 build the setup program ships. A name ending in -150 is at 150% scaling, any other at 100%. -225 is 225% text size, and -open has Learn more open.', '',
    ($setup | ForEach-Object { "- $_" })
)
Set-Content -LiteralPath (Join-Path $out 'INDEX.md') -Value $index -Encoding utf8NoBOM
Write-Host "Drew $($app.Count) pictures of the app and $($setup.Count) of the setup window into $out"
exit 0
