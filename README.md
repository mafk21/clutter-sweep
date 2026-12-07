<p align="center"><img src="assets/trashpanda-512.png" alt="TrashPanda logo: a raccoon peeking over a bin" width="140"></p>

<h1 align="center">TrashPanda</h1>

<p align="center"><b>BCU, but for files.</b> A free, open-source bulk cleaner for files, folders and pictures.<br>One master list, honest scores, select a pile, one button, done safely.</p>

<p align="center">
  <a href="https://github.com/mafk21/trashpanda/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/mafk21/trashpanda/actions/workflows/ci.yml/badge.svg"></a>
  <a href="LICENSE"><img alt="License: Apache 2.0" src="https://img.shields.io/badge/license-Apache%202.0-0F6B6B"></a>
  <img alt="Platforms: Windows, macOS, Linux" src="https://img.shields.io/badge/platforms-Windows%20%C2%B7%20macOS%20%C2%B7%20Linux-1E2B2B">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-0F6B6B">
</p>

<p align="center"><img src="assets/screenshots/main.png" alt="TrashPanda master list: every item with a safe-to-delete score, a safety band and the reasons behind the score" width="900"></p>

## What it does

[Bulk Crap Uninstaller](https://www.bcuninstaller.com/) showed the formula for apps: detect from every source, show one list with confidence ratings, batch the work, clean up after yourself. TrashPanda points the same anatomy at clutter.

- **Finds clutter from every source.** Downloads buildup, desktop clutter, exact duplicates, huge files, ancient files, empty folders, screenshots, similar pictures, app caches and logs, Trash contents, `.DS_Store` and `Thumbs.db`, and folders left behind by uninstalled apps (Windows).
- **Scores every item 0 to 100.** Each score comes with plain-language reasons. Bands: Very Safe, Safe, Caution, Risky. Only Very Safe and Safe items are ticked for you. Caution and Risky are never pre-selected.
- **Asks before every batch.** No silent deletes and no "don't ask again". The popup shows what, how much space it frees, and staging or permanent.
- **Stages by default.** Cleaned items move to a staging folder with an undo log. Restore puts each one back at its exact original path. Permanent delete is a deliberate per-batch choice.
- **Explains itself.** Every item says what it is and what happens if you delete it. A built-in known-junk list (node_modules, build folders, package caches and more) recognises rebuildable folders.
- **Shows what you can get back.** A big reclaimable-space headline and a "Clean Safe items" button. It still goes through staging and the popup every time.
- **Disk map.** Drill into folders, see the biggest ones, and send things to staging from the map.
- **Protects synced folders.** Anything inside OneDrive, iCloud Drive, Dropbox, Google Drive, Box, pCloud or MEGA is flagged, capped at Caution and never pre-selected, because deleting there can remove it from your other devices.
- **One treemap, two languages.** See where the space is. The whole UI is English and Arabic, with right-to-left layout.
- **Free for good.** Apache 2.0.

## Install

Builds are single-file and self-contained, so you do not need .NET installed.

| Platform | Build |
| --- | --- |
| Windows | `win-x64` |
| macOS (Apple silicon) | `osx-arm64` |
| Linux | `linux-x64` |

Get them from the [Releases](https://github.com/mafk21/trashpanda/releases) page once a version is tagged. Until then, open the latest **Release builds** run under [Actions](https://github.com/mafk21/trashpanda/actions/workflows/release.yml) and download the artifact for your platform. Each one holds the desktop app (`TrashPanda`) and the command-line tool (`trashpanda`).

The builds are not code-signed yet:

- **Windows:** SmartScreen shows a warning. Choose More info, then Run anyway.
- **macOS:** Gatekeeper blocks the first launch. Right-click the app and choose Open, or run `xattr -d com.apple.quarantine ./TrashPanda`.
- **Linux:** `chmod +x TrashPanda`, then run it. The window needs a desktop session and `libfontconfig` (already there on most distros).

## How it keeps your files safe

1. **Staging first.** The default for every batch is a move into the staging folder. Nothing is gone until you empty it.
2. **Undo log.** Every staged item is recorded with its original path. Restore brings it back to that exact spot.
3. **Popup every time.** Item count, size, safety bands, and every Caution or Risky path listed for a last look.
4. **PathGuard.** A hard refusal list, checked per item before every operation: drive roots, your home folder itself, the staging folder, system folders (Windows, Program Files, `/System`, `/Library`, `/Applications`, `/usr`, `/etc`, `/boot`, and so on), and `~/.ssh` and `~/.gnupg` on macOS and Linux.
5. **Only what the scan found.** The CLI and the app act on scan results, never on arbitrary paths. Symlinks are never followed.
6. **Tested headless.** `scripts/e2e-sandbox.sh` builds a fake messy home and checks detection, staging, undo to the exact bytes and timestamps, permanent delete only when asked, and that nothing outside the sandbox is touched.

<p align="center">
  <img src="assets/screenshots/confirm.png" alt="Confirmation popup: staging selected by default, Caution items listed" width="440">
  <img src="assets/screenshots/staging.png" alt="Staging window with restore and discard" width="440">
</p>

## Command line

The CLI uses the same engine and the same safety rules as the app.

```
trashpanda scan   [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N]
                  [--source ID] [--band verysafe|safe|caution|risky]

trashpanda clean  (--recommended | --path P...) [--permanent] [--yes] [--staging-root DIR] [scan options]
trashpanda staging list | undo (--all | --path ORIGINAL) | empty --yes  [--staging-root DIR]
```

- `clean` without `--yes` only prints the summary and changes nothing.
- The default is staging. `--permanent` deletes for good and says so in the summary.
- `--recommended` picks only the Very Safe and Safe items.

## Where each source looks

| Source | Windows | macOS | Linux |
| --- | --- | --- | --- |
| Downloads, Desktop, big and old files, empty folders, duplicates, similar pics, screenshots | yes | yes | yes |
| App caches and logs | `%LOCALAPPDATA%\Temp`, Explorer thumbnails | `~/Library/Caches`, `~/Library/Logs` | `$XDG_CACHE_HOME` or `~/.cache` |
| Trash | n/a | `~/.Trash` | `$XDG_DATA_HOME/Trash/files` |
| `.DS_Store`, `Thumbs.db` | yes | yes | yes |
| Uninstall leftovers | yes (registry) | no | no |
| Staging folder | `%LOCALAPPDATA%\TrashPanda\Staging` | `~/Library/Application Support/TrashPanda/Staging` | `$XDG_DATA_HOME/TrashPanda/Staging` |

<p align="center"><img src="assets/screenshots/diskmap.png" alt="Disk map with folder drill-down (sample data)" width="760"></p>

<p align="center"><img src="assets/screenshots/treemap.png" alt="Treemap of reclaimable space, colored by safety band (sample data)" width="560"></p>

<p align="center"><img src="assets/screenshots/main-ar.png" alt="The same master list in Arabic, laid out right to left" width="760"></p>

## Build from source

Requires the .NET 8 SDK.

```
dotnet build
dotnet test
dotnet run --project src/TrashPanda.App                  # desktop app
dotnet run --project src/TrashPanda.Console -- scan      # CLI
bash scripts/e2e-sandbox.sh                              # Linux/macOS end-to-end safety run (needs ImageMagick)
```

Single-file builds, like the release workflow makes them:

```
dotnet publish src/TrashPanda.App -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true
```

Use `win-x64` or `osx-arm64` for the other platforms.

### Layout

```
src/TrashPanda.Core      engine: factories, scoring, batch, staging, PathGuard, treemap, localization
src/TrashPanda.Console   command-line tool
src/TrashPanda.App       Avalonia desktop app
tests/TrashPanda.Tests   xUnit tests (run on Windows, macOS and Linux in CI)
scripts/                 sandbox end-to-end safety run
```

A new clutter source is one class implementing `IClutterFactory`, registered in `ClutterAggregator`. Adding a language is one dictionary in `Localizer.cs`. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Credits

- Design idea from [Bulk Crap Uninstaller](https://github.com/Klocman/Bulk-Crap-Uninstaller), whose junk-confidence approach TrashPanda borrows in spirit. No BCU code is used.
- [Avalonia](https://avaloniaui.net/) (MIT) for the cross-platform UI, [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT) for image decoding in similar-pic detection.

## License

Apache License 2.0. See [LICENSE](LICENSE).
