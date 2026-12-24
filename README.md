<h1>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/logo-malp/lockup-animated.svg">
    <img src="assets/logo-malp/lockup-light-animated.svg" alt="MALP" width="320">
  </picture>
</h1>

**MALP: Monitor for Activity, Latency and Ping.** An internet speed monitor for Windows.

> Not released yet: there is no download. The live meter works if you build it yourself.

## What it does

- Shows this PC's download and upload, with a graph of the last 40 seconds
- Flashes when the speed stays above a level you set
- Stays on top if you want it to, and steps aside for full-screen apps

It runs no speed tests and sends nothing itself. It counts what already passes your network adapter, copying on your home
network included.
What it keeps on your PC is in [PRIVACY.md](PRIVACY.md).

## What it will do

- Show how good the connection is, and when it was down
- Keep track of a monthly data allowance

If you turn on the connection checks once they are there, MALP will send small ones to your router and your provider's first
router. To find the second, it will regularly send a few towards Cloudflare's 1.1.1.1, which may reach it.

## Build and test

On Windows, with the .NET SDK named in `global.json`:

```powershell
git clone --recurse-submodules https://github.com/sgc-labs/MALP.git
```
```powershell
dotnet build MALP.sln -c Release -warnaserror
```

In a clone you already have, run `git submodule update --init` first.

Package versions are locked: the build on GitHub stops if a restore would take anything `packages.lock.json` does not list.
After changing a package, or the SDK version in `global.json`, here or in the shared library, refresh the lock files and
commit them with the change:

```powershell
dotnet restore MALP.sln --force-evaluate
```
```powershell
dotnet restore installer\MALP.Package.wixproj --force-evaluate
```

`tests\check.ps1` runs the checks. It looks for the SDK in `%LOCALAPPDATA%\Microsoft\dotnet`, where an install for your
account only puts it:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests\check.ps1
```

**In a fork,** git looks for the shared library under your own account. If you have not forked sgc-shared too, point your
clone at ours. This changes no file:

```powershell
git submodule init
```
```powershell
git config submodule.lib/sgc-shared.url https://github.com/sgc-labs/sgc-shared.git
```
```powershell
git submodule update
```

## Taking part

[CONTRIBUTING.md](CONTRIBUTING.md) for changes and problems, [SECURITY.md](SECURITY.md) for a security problem (in private).

## Licence

Free software under [GPL-3.0-or-later](LICENSE), with no warranty. The software it uses is in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). If you pass on a changed version, give it a name and logo of its own.
