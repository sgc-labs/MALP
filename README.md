<h1>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/logo-malp/lockup-animated.svg">
    <img src="assets/logo-malp/lockup-light-animated.svg" alt="MALP" width="320">
  </picture>
</h1>

**MALP: Monitor for Activity, Latency and Ping.** An internet speed monitor for Windows.

> Just started: the app is an empty window so far, and there is no download.

## What it will do

- Show this PC's download and upload
- Show how good the connection is, and when it was down
- Keep track of a monthly data allowance

It will run no speed tests: it will count what this PC already sends and receives. If you turn on its connection checks,
it will also send small ones to your router and your provider's first router. To find the second, it will regularly send a few towards
Cloudflare's 1.1.1.1, which may reach it.

## Build and test

On Windows, with the .NET SDK named in `global.json`:

```powershell
git clone --recurse-submodules https://github.com/sgc-labs/MALP.git
```
```powershell
dotnet build MALP.sln -c Release -warnaserror
```

In a clone you already have, run `git submodule update --init` first.

## Taking part

[CONTRIBUTING.md](CONTRIBUTING.md) for changes and problems, [SECURITY.md](SECURITY.md) for a security problem (in private).

## Licence

Free software under [GPL-3.0-or-later](LICENSE), with no warranty. The software it uses is in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). If you pass on a changed version, give it a name and logo of its own.
