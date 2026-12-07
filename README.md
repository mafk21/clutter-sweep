# ClutterSweep (codename)

> Working codename. The final name and logo are being picked separately; rename before first release.

**BCU, but for files.** A free, open-source bulk cleaner for files, folders and pics, built in the spirit of [Bulk Crap Uninstaller](https://www.bcuninstaller.com/): one master list, honest scores, select a pile, one button, done safely.

## The idea

BCU proved the formula for apps: detect from every source, show one master list with confidence ratings, batch the work, clean up after itself. ClutterSweep points the same anatomy at clutter:

- **Detection from every source.** Pluggable factories find downloads buildup, desktop clutter, duplicate files, huge files, ancient files, screenshots, similar pics, empty folders, and folders left behind by apps you uninstalled years ago.
- **Safe-to-delete score.** Every item gets a transparent 0-100 score with plain-language reasons, from Very Safe to Risky. Nothing risky is ever pre-selected.
- **A popup every time.** No silent deletions, ever. Every batch asks: what exactly, how much space it frees, staging or permanent.
- **Staging by default.** Items move to a staging folder with an undo log first. Permanent delete is one checkbox away, always the user's choice per batch.
- **Free and open source, Apache 2.0.** Forever.

## Status

Phase 1: core engine. Detection factories (downloads, desktop, big files, old files, empty folders), the master-list aggregator, and the safe-to-delete scorer, plus a CLI harness. The desktop app (WPF) lands with phase 2 (batch flow, confirmation popup, staging + undo).

## Roadmap

1. **Core engine** - factories, master list, scoring (this branch of work)
2. **Batch + popup + staging/undo** - the WPF app shell, per-batch confirmation, staging folder with undo log
3. **Duplicates + similar pics** - hash-based exact dupes, near-duplicate images
4. **Leftover hunter** - folders from long-uninstalled apps
5. **Treemap, CLI polish, translations** - drive treemap view, Arabic + English, contributor translation files

## Build

Requires .NET 8 SDK.

```
dotnet build
dotnet test
dotnet run --project src/ClutterSweep.Console -- scan
```

CLI: `cluttersweep scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N]`

## License

Apache License 2.0. See [LICENSE](LICENSE).
