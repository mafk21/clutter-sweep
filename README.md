<p align="center"><img src="assets/trashpanda-512.png" alt="TrashPanda logo: a raccoon peeking over a bin" width="160"></p>

# TrashPanda

**BCU, but for files.** A free, open-source bulk cleaner for files, folders and pics, built in the spirit of [Bulk Crap Uninstaller](https://www.bcuninstaller.com/): one master list, honest scores, select a pile, one button, done safely.

## The idea

BCU proved the formula for apps: detect from every source, show one master list with confidence ratings, batch the work, clean up after itself. TrashPanda points the same anatomy at clutter:

- **Detection from every source.** Pluggable factories find downloads buildup, desktop clutter, duplicate files, huge files, ancient files, screenshots, similar pics, empty folders, and folders left behind by apps you uninstalled years ago.
- **Safe-to-delete score.** Every item gets a transparent 0-100 score with plain-language reasons, from Very Safe to Risky. Nothing risky is ever pre-selected.
- **A popup every time.** No silent deletions, ever. Every batch asks: what exactly, how much space it frees, staging or permanent.
- **Staging by default.** Items move to a staging folder with an undo log first. Permanent delete is one checkbox away, always the user's choice per batch.
- **Free and open source, Apache 2.0.** Forever.

## Status

All five planned phases are built: the core engine (detection factories for downloads, desktop, huge files, ancient files, empty folders, duplicates, similar pics, screenshots, uninstall leftovers), the master-list aggregator with safe-to-delete scoring, the batch flow with the every-time confirmation popup, the staging folder with undo, the Avalonia desktop app (Windows, macOS and Linux) with filters, treemap view and English/Arabic UI, per-OS sources (caches, logs, Trash, .DS_Store, Thumbs.db), and the CLI (`scan`, `clean`, `staging list|undo|empty`).

## Roadmap

1. **Core engine** - factories, master list, scoring (done)
2. **Batch + popup + staging/undo** - the desktop app shell, per-batch confirmation, staging folder with undo log (done)
3. **Duplicates + similar pics** - hash-based exact dupes, near-duplicate images (done)
4. **Leftover hunter** - folders from long-uninstalled apps (done)
5. **Treemap, CLI, translations** - drive treemap view, Arabic + English (done)

Next up: first GitHub release with per-OS builds.

## Build

Requires .NET 8 SDK.

```
dotnet build
dotnet test
dotnet run --project src/TrashPanda.Console -- scan
```

CLI: `trashpanda scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N] [--source ID] [--band verysafe|safe|caution|risky]`

## Tech notes

- .NET 8, C# 12. Desktop app is Avalonia 11 (one codebase for Windows, macOS, Linux); engine and CLI are cross-platform. Registry-based uninstall leftovers are Windows-only.
- Image decode for similar-pic hashing uses [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT).
- The UI is English + Arabic out of the box; adding a language is one dictionary in `src/TrashPanda.Core/Localization/Localizer.cs`.

## License

Apache License 2.0. See [LICENSE](LICENSE).
