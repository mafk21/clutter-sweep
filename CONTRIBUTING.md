# Contributing to TrashPanda

Thanks for helping. TrashPanda deletes people's files, so the bar is "safe first, clever second".

## Ground rules

- **Staging stays the default.** Permanent delete is always an explicit, per-batch choice.
- **The popup stays.** No "don't ask again", no silent batches.
- **Caution and Risky are never pre-selected.**
- **PathGuard is not optional.** Do not add a way around it. If a path should be protected, add it.
- **Scores explain themselves.** Every point added or removed needs a plain-language reason.
- **The engine stays cross-platform.** OS-specific code is guarded with `OperatingSystem.IsWindows()` and friends and has a test.

## Setup

Install the .NET 8 SDK, then:

```
git clone https://github.com/mafk21/trashpanda.git
cd trashpanda
dotnet build
dotnet test
```

CI runs build and tests on Windows, macOS and Linux. A pull request needs all three green.

## Adding a clutter source

1. Implement `IClutterFactory` in `src/TrashPanda.Core/Factories`.
2. Register it in `ClutterAggregator.WithDefaultFactories()`.
3. Give its category a score rule and a reason in `SafeToDeleteScorer`.
4. Add tests with `TempTree`. Take folders through a constructor parameter so tests do not touch the real machine.
5. Never follow symlinks and never throw on a locked or missing folder.

## Adding a known-junk entry

Add it to `KnownJunkFactory` with a plain-language "what it is" and "if you delete it" text in English and Arabic. Only list folders the owning tool rebuilds on its own. Never list anything the user created.

## Cloud-synced folders

Items inside a synced cloud folder (see `CloudFolders`) are capped at Caution and never pre-selected. Do not remove or loosen that cap. Detection reads folder names and settings only.

## Adding a language

Add a dictionary in `src/TrashPanda.Core/Localization/Localizer.cs`. English is the fallback for missing keys.

## Pull requests

- Keep them small and focused. Say what changed and what you tested.
- Run `bash scripts/e2e-sandbox.sh` if you touched scanning, staging or PathGuard (Linux or macOS, needs ImageMagick).
- Window changes: attach a screenshot. Keep the look flat and calm: warm paper, ink text, one teal accent, rounded tiles, no gradients or glows.

## Reporting a bug

Use the issue templates. For anything where a file was lost, damaged, or touched when it should not have been, say so in the title. Those get fixed first.

## License

By contributing you agree your work is released under the Apache License 2.0.
