# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 SGC Labs contributors
<#
.SYNOPSIS
Builds MALP's setup program: publishes the app into an emptied folder, then packs and checks it (docs/packaging-malp.md).

.DESCRIPTION
1. Looks at dist\MALP\releases before anything is built: setup programs an earlier run left there are removed, anything else
   stops the script (a release is packed into a folder with nothing older in it, so nothing older is published by mistake).
2. Empties dist\MALP\publish and publishes src\MALP.App into it with the release layout (-p:ReleasePublish=true), with the
   version of this release (-p:MalpVersion=, from -Version or Directory.Build.props).
3. Runs tools\MalpPack: it builds the MSI, the setup window and the setup program, puts only the setup program in
   dist\MALP\releases, then reads it back and checks it without installing anything.

Without -Final it makes a test build: the same file, to try in the test VMs, never to publish. With -Final it first asks
the pre-release gate (AGENTS.md section 7) whether a final package may be built, and stops if it does not pass. It also stops when anything
in the repository is not committed, before the build and after it, because the gate answers for a commit.
-Final cannot be given with -Version: the gate reads the version in Directory.Build.props, so a final package is always built as that
version and never as one the gate has not looked at. -Version is for test builds, and must be three plain numbers an MSI can carry (0.9.0).
Nothing is signed, tagged or published here. Windows PowerShell 5.1 and PowerShell 7.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File tools\New-Release.ps1
#>
param(
    # a final package for release: refused unless the gate passes for this commit
    [switch]$Final,
    # the version of a test build when it is not the one in Directory.Build.props: given to the publish and to MalpPack alike; never with -Final
    [string]$Version = ''
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
Set-Location -LiteralPath $root

function Find-Dotnet {
    $user = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $user) { return $user }
    $found = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($found) { return $found.Source }
    throw 'The .NET SDK was not found.'
}
function Invoke-Native([string]$What, [string]$Exe, [string[]]$Arguments) {
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$What failed (exit code $LASTEXITCODE)." }
}

# The gate answers for a commit, so a final package is built from that commit and nothing else.
function Assert-Committed([string]$When) {
    $changed = @(& git -C $root status --porcelain --untracked-files=all --ignore-submodules=none)
    if ($LASTEXITCODE -ne 0) { throw "No final package${When}: git could not say what has changed." }
    if ($changed.Count -gt 0) { throw "No final package${When}: the repository holds changes that are not committed ($($changed[0].Trim()))." }
    $commit = [string](& git -C $root rev-parse HEAD)
    if ($LASTEXITCODE -ne 0 -or -not $commit) { throw "No final package${When}: git could not name the commit." }
    return $commit
}

# Both checks come first: nothing is read, removed or built for a call that is refused.
if ($Final -and $Version) {
    throw '-Final cannot be given with -Version: the pre-release gate checks the version in Directory.Build.props, so a final package is built as that version. Set the version there, or leave -Final out for a test build.'
}
if ($Version) {
    # the same rule as MalpPack (PackPlan.VersionProblem): three plain numbers, at most 255, 255 and 65535, as an MSI's version is. \z, because $ would let a trailing line break through.
    $parts = [regex]::Match($Version, '^(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\z')
    if (-not $parts.Success -or [int]$parts.Groups[1].Value -gt 255 -or [int]$parts.Groups[2].Value -gt 255 -or [int]$parts.Groups[3].Value -gt 65535) {
        throw "The version '$Version' is not three plain numbers such as 0.9.0 (at most 255, 255 and 65535, as an MSI can carry)."
    }
}

if ($Final) {
    $commit = Assert-Committed ''
    $gate = Join-Path $root 'lib\sgc-shared\tools\Test-ReleaseGate.ps1'
    $shell = (Get-Process -Id $PID).Path
    & $shell -NoProfile -ExecutionPolicy Bypass -File $gate -Repo $root -Stage Build
    if ($LASTEXITCODE -ne 0) { throw 'The pre-release gate does not pass: no final package is built.' }
}

$dist = Join-Path $root 'dist\MALP'
$publish = Join-Path $dist 'publish'
$releases = Join-Path $dist 'releases'

# MalpPack refuses an output folder with anything in it, which it would say only after the whole publish: look first.
# Only setup programs named as this script's runs name them (MALPSetup-<three numbers>.exe) are removed; anything else, a renamed copy included, is somebody's, so it stops.
if (Test-Path -LiteralPath $releases) {
    $held = @(Get-ChildItem -LiteralPath $releases -Force)
    $other = @($held | Where-Object { $_.PSIsContainer -or $_.Name -notmatch '^MALPSetup-(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.exe\z' })
    if ($other.Count -gt 0) {
        throw "The releases folder holds more than earlier setup programs ($($other[0].Name)): $releases. Move it away, then run this again."
    }
    $held | Remove-Item -Force
}

$dotnet = Find-Dotnet

# the version of this release: the app, the setup window and the MSI must all carry it, and MalpPack refuses a publish built as another
$versionArgs = @()
if ($Version) { $versionArgs = @("-p:MalpVersion=$Version") }

if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }

Write-Host 'Publishing MALP.'
Invoke-Native 'The publish' $dotnet (@('publish', (Join-Path $root 'src\MALP.App\MALP.App.csproj'), '-c', 'Release', '-p:ReleasePublish=true', '-p:RestoreLockedMode=true') + $versionArgs + @(
    '-p:UseArtifactsOutput=true', "-p:ArtifactsPath=$(Join-Path $dist 'artifacts')", '-o', $publish))

$pack = @('run', '-c', 'Release', '--project', (Join-Path $root 'tools\MalpPack\MalpPack.csproj'), '--', 'pack', '--publish', $publish)
if ($Version) { $pack += @('--version', $Version) }
Write-Host 'Packing MALP.'
Invoke-Native 'The pack' $dotnet $pack
if ($Final) {
    try { if ((Assert-Committed ' after the build') -ne $commit) { throw 'No final package: another commit was checked out during the build.' } }
    catch { Get-ChildItem -LiteralPath $releases -Filter 'MALPSetup-*.exe' | Remove-Item -Force; throw }
}
Write-Host $(if ($Final) { 'This is the one file to publish.' } else { 'This is a test build: try it in the test VMs, do not publish it.' })
