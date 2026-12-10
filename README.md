<h1>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/logo-malp/lockup-animated.svg">
    <img src="assets/logo-malp/lockup-light-animated.svg" alt="MALP" width="320">
  </picture>
</h1>

**MALP: Monitor for Activity, Latency and Ping.** An internet speed monitor for Windows.

> Status: just started. The app is an empty window so far, and there is no download.

The plan is to show this PC's download and upload, the quality of its connection, outages, and a monthly data allowance, in
plain words. It will run no speed tests. It will count what this PC already sends and receives, and send small checks of its
own to see how well the connection answers.

## Build and test

Needs Windows, and the .NET SDK named in `global.json`. The shared library is a git submodule, so clone with it:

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

Free software under the GNU General Public License, version 3 or later (GPL-3.0-or-later): see [LICENSE](LICENSE). It comes
with no warranty. The software it uses, and under which licences, is in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

The licence covers the code. The name MALP and its logo say who made this app: if you pass on a changed version, give it a
name and logo of its own.
