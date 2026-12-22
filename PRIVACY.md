# Privacy

What MALP keeps and contacts. It is made by SGC Labs. There are no accounts and no analytics.

## What it sends

Nothing. It reads the totals Windows already keeps for each network adapter: how many bytes came in and went out. It cannot see which apps or sites they belong to.

It does not check for new versions. A web page opens, in your browser, only when you press a button for it in About.

## What is kept on your PC

| What | Where |
|---|---|
| Your settings, with Windows' identifier for the network adapter if you chose one | `settings.json` in `AppData\Roaming\MALP` |
| Problems the app met, about 0.5 MB at most. An entry can hold a file path, and your Windows user name can be part of one | `errors.log` and `errors.log.old`, the same folder |
| Where you last left its windows | `windows.json` in `AppData\Local\SGC Labs\MALP` |

Speeds and totals are never written to disk: they are kept in memory and go when MALP closes.

## Removing it

There is no installer yet. Close MALP, then delete its program folder and the two folders above.

## Not checked

A lawyer has not read this page.

Questions are welcome in [an issue](https://github.com/sgc-labs/MALP/issues). For anything that should stay private, see [SECURITY.md](SECURITY.md).
