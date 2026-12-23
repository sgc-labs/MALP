<!-- SPDX-License-Identifier: GPL-3.0-or-later
     Copyright (C) 2026 SGC Labs contributors -->

# Packaging MALP

MALP is released as one file, `MALPSetup-<version>.exe`: a per-machine MSI built with WiX, inside the family's setup window (`Sgc.Setup` in `lib/sgc-shared`). Nothing is signed.

## Make it

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\New-Release.ps1
```

It publishes the app into `dist\MALP\publish`, then `tools\MalpPack` builds the setup program, takes it apart again and checks what is inside. Only one that passes is left in `dist\MALP\releases`. Nothing is installed.

- Setup programs from an earlier run are removed from `dist\MALP\releases` first. Anything else there stops the script before it builds.
- `-Version 0.1.1` makes a test build of another version than the one in `Directory.Build.props`.
- `-Final` makes the one to publish, and only when the pre-release gate passes and everything is committed. `-Final` cannot be given with `-Version`, because the gate reads the version in `Directory.Build.props`.

`dotnet run -c Release --project tools\MalpPack -- inspect` checks a finished release folder again.

## What it installs

| What | Where |
|---|---|
| The program, .NET's files beside it, and the licences | `C:\Program Files\MALP` |
| A Start menu shortcut | for every account |
| A desktop shortcut, only if the person ticks it under Options. An update or a repair keeps it | for every account |
| A value for each shortcut | `HKLM\Software\SGC Labs\MALP` |

No service, no helper, no firewall rule, and nothing that starts with Windows. MalpPack refuses an MSI that has any of these.

An open copy of MALP is closed before an install, update, repair or removal changes its files.

## Why it is so

- **The program is straight in the install folder.** Puddle Jumper has a `current` folder because its administrator helper checks the path above it. MALP has no helper.
- **A removal leaves the person's settings** (`AppData\Roaming\MALP`) and says so. The shared setup window deletes only the file of window places, and Windows Installer runs as the system, which must not delete inside a folder a person can change.
- **The pack tool is MALP's own copy** of Puddle Jumper's idea. The two differ in most of what they check.

## The installer test

`docs/audit/lifecycle.json` says what the test in the virtual machines looks for (`lib/sgc-shared/docs/installer-lifecycle.md`).

- `previous` is added with the second release: there is nothing to update from yet. No file in that release may have a lower version than here, or the update takes it away (sgc-labs/MALP#63).
- `app.windowsFile` is left out. The test closes an app's main window to have it save its place, and MALP's meter is not one to Windows: it has no button on the taskbar.
- `AppData\Roaming\MALP` is not in `owns`, because a removal leaves it.

So the test does not see these, and they are tried by hand in the same machines:

- A removal by the person deletes `AppData\Local\SGC Labs\MALP`, once the meter has been moved and closed.
- The desktop shortcut, ticked under Options: it is made, a repair keeps it, and a removal takes it.
- MALP in a second account's session closes for an update. The test's second copy runs where there is no taskbar, so it may show only MALP's message that it could not start.
