using System.Text.Json;
using TrashPanda.Core;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Models;

namespace TrashPanda.Cli;

/// <summary>
/// CLI harness for the engine while the WPF app is unbuilt.
/// Usage: trashpanda scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N]
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Any(a => a is "-h" or "--help" or "help"))
        {
            PrintHelp();
            return 0;
        }

        if (args.Length > 0 && args[0] == "clean")
        {
            return await CleanAsync(args);
        }
        if (args.Length > 0 && args[0] == "staging")
        {
            return Staging(args);
        }

        var json = args.Contains("--json");
        var roots = CollectValues(args, "--root").ToList();
        var minScore = CollectInt(args, "--min-score", 0);
        var bigFileMb = CollectInt(args, "--big-file-mb", 500);
        var oldDays = CollectInt(args, "--old-days", 365);
        var sourceFilter = CollectValues(args, "--source").FirstOrDefault();
        var bandFilter = CollectValues(args, "--band").FirstOrDefault();

        var options = new ScanOptions
        {
            ScanRoots = roots.Count > 0 ? roots : KnownFolders.DefaultScanRoots(),
            BigFileThresholdBytes = bigFileMb * 1024L * 1024,
            OldFileAgeDays = oldDays,
        };

        System.Console.Error.WriteLine("Scanning...");
        var items = await ClutterAggregator.WithDefaultFactories().ScanAsync(options);
        if (minScore > 0)
        {
            items = items.Where(i => i.Score >= minScore).ToArray();
        }
        if (sourceFilter is not null)
        {
            items = items.Where(i => i.SourceId.Contains(sourceFilter, StringComparison.OrdinalIgnoreCase)).ToArray();
        }
        if (bandFilter is not null && Enum.TryParse<SafetyBand>(bandFilter, ignoreCase: true, out var band))
        {
            items = items.Where(i => i.Band == band).ToArray();
        }

        if (json)
        {
            var payload = items.Select(i => new
            {
                i.Path,
                Category = i.Category.ToString(),
                i.SizeBytes,
                i.Score,
                Band = i.Band.ToString(),
                i.RecommendedForSelection,
                i.Reasons,
                Known = i.KnownJunkId,
                What = TrashPanda.Core.KnownJunk.ItemExplainer.For(i, "en").What,
                IfDeleted = TrashPanda.Core.KnownJunk.ItemExplainer.For(i, "en").IfDeleted,
            });
            System.Console.WriteLine(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        PrintReport(items);
        return 0;
    }

    private static void PrintReport(IReadOnlyList<ClutterItem> items)
    {
        var groups = items.GroupBy(i => i.Band).OrderBy(g => g.Key);
        System.Console.WriteLine();
        System.Console.WriteLine($"{"BAND",-10} {"ITEMS",6} {"SIZE",12}");
        foreach (var group in groups)
        {
            System.Console.WriteLine($"{group.Key,-10} {group.Count(),6} {FormatBytes(group.Sum(i => i.SizeBytes)),12}");
        }
        var reclaim = TrashPanda.Core.Batch.ReclaimableSummary.Compute(items);
        System.Console.WriteLine($"{"RECLAIMABLE",-10} {reclaim.SafeCount,6} {FormatBytes(reclaim.SafeBytes),12}  (Very Safe + Safe)");
        System.Console.WriteLine($"{"TOTAL",-10} {items.Count,6} {FormatBytes(items.Sum(i => i.SizeBytes)),12}");
        System.Console.WriteLine();

        foreach (var item in items.Take(50))
        {
            System.Console.WriteLine($"[{item.Score,3} {item.Band,-8}] {FormatBytes(item.SizeBytes),10}  {item.Path}");
            if (item.Reasons.Count > 0)
            {
                System.Console.WriteLine($"        why: {string.Join("; ", item.Reasons)}");
            }
            var explain = TrashPanda.Core.KnownJunk.ItemExplainer.For(item, "en");
            if (explain.IfDeleted.Length > 0)
            {
                System.Console.WriteLine($"        if deleted: {explain.IfDeleted}");
            }
        }
        if (items.Count > 50)
        {
            System.Console.WriteLine($"... and {items.Count - 50} more (use --json for the full list)");
        }
    }

    private static async Task<IReadOnlyList<ClutterItem>> ScanFor(string[] args)
    {
        var roots = CollectValues(args, "--root").ToList();
        var options = new ScanOptions
        {
            ScanRoots = roots.Count > 0 ? roots : KnownFolders.DefaultScanRoots(),
            BigFileThresholdBytes = CollectInt(args, "--big-file-mb", 500) * 1024L * 1024,
            OldFileAgeDays = CollectInt(args, "--old-days", 365),
        };
        System.Console.Error.WriteLine("Scanning...");
        return await ClutterAggregator.WithDefaultFactories().ScanAsync(options);
    }

    /// <summary>
    /// trashpanda clean (--recommended | --path P...) [--permanent] [--yes] [--staging-root DIR] [scan options]
    /// Same guard rails as the app: only items the scan found can be picked, the summary is always shown,
    /// nothing changes without --yes, staging is the default, permanent is opt-in, PathGuard runs per item.
    /// </summary>
    private static async Task<int> CleanAsync(string[] args)
    {
        var picked = CollectValues(args, "--path").Select(Path.GetFullPath).ToList();
        var recommended = args.Contains("--recommended");
        if (picked.Count == 0 && !recommended)
        {
            System.Console.Error.WriteLine("Nothing selected. Use --recommended or one or more --path (items must come from the scan).");
            return 2;
        }

        var items = await ScanFor(args);
        var byPath = items.ToDictionary(i => Path.GetFullPath(i.Path), i => i, StringComparer.Ordinal);
        var selected = new List<ClutterItem>();
        foreach (var path in picked)
        {
            if (!byPath.TryGetValue(path, out var found))
            {
                System.Console.Error.WriteLine($"Not in the scan results, refusing: {path}");
                return 2;
            }
            selected.Add(found);
        }
        if (recommended)
        {
            selected.AddRange(items.Where(i => i.RecommendedForSelection && !selected.Contains(i)));
        }

        var mode = args.Contains("--permanent") ? CleanMode.Permanent : CleanMode.Staging;
        var stagingRoot = CollectValues(args, "--staging-root").FirstOrDefault() ?? StagingManager.DefaultRoot();
        var summary = ConfirmationSummaryBuilder.Build(selected);
        System.Console.WriteLine($"{summary.ItemCount} item(s), {FormatBytes(summary.TotalBytes)}, mode: {(mode == CleanMode.Permanent ? "PERMANENT DELETE (cannot be undone)" : "staging (can be undone)")}");
        foreach (var band in summary.ByBand.OrderBy(b => b.Key))
        {
            System.Console.WriteLine($"  {band.Key}: {band.Value}");
        }
        if (summary.ContainsCautionOrRisky)
        {
            System.Console.WriteLine("Includes Caution/Risky items, review these:");
            foreach (var path in summary.CautionOrRiskyPaths)
            {
                System.Console.WriteLine($"  {path}");
            }
        }
        if (selected.Count == 0)
        {
            System.Console.WriteLine("Nothing to clean.");
            return 0;
        }
        if (!args.Contains("--yes"))
        {
            System.Console.WriteLine("Nothing was changed. Re-run with --yes to go ahead.");
            return 3;
        }

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest { Items = selected, Mode = mode, StagingRoot = stagingRoot });
        foreach (var r in report.Results)
        {
            System.Console.WriteLine(r.Succeeded
                ? $"ok      {r.Item.Path}{(mode == CleanMode.Staging ? " -> " + r.ResultPath : string.Empty)}"
                : $"FAILED  {r.Item.Path}: {r.Error}");
        }
        System.Console.WriteLine($"{report.SucceededCount} cleaned, {report.FailedCount} failed, {FormatBytes(report.FreedBytes)} freed.");
        return report.FailedCount > 0 ? 1 : 0;
    }

    /// <summary>trashpanda staging list | undo (--all | --path ORIGINAL) | empty --yes, each with [--staging-root DIR].</summary>
    private static int Staging(string[] args)
    {
        var staging = new StagingManager(CollectValues(args, "--staging-root").FirstOrDefault() ?? StagingManager.DefaultRoot());
        var action = args.Length > 1 ? args[1] : "list";
        var entries = staging.ListStaged();
        switch (action)
        {
            case "list":
                foreach (var e in entries)
                {
                    System.Console.WriteLine($"{e.Timestamp:u}  {FormatBytes(e.SizeBytes),10}  {e.OriginalPath}");
                }
                System.Console.WriteLine($"{entries.Count} staged item(s).");
                return 0;
            case "undo":
            {
                var wanted = CollectValues(args, "--path").Select(Path.GetFullPath).ToHashSet(StringComparer.Ordinal);
                if (!args.Contains("--all") && wanted.Count == 0)
                {
                    System.Console.Error.WriteLine("Use --all or --path ORIGINAL_PATH.");
                    return 2;
                }
                var failed = 0;
                foreach (var e in entries.Where(e => args.Contains("--all") || wanted.Contains(Path.GetFullPath(e.OriginalPath))))
                {
                    if (staging.Restore(e.StagedPath, e.OriginalPath, out var error))
                    {
                        System.Console.WriteLine($"restored {e.OriginalPath}");
                    }
                    else
                    {
                        failed++;
                        System.Console.WriteLine($"FAILED   {e.OriginalPath}: {error}");
                    }
                }
                return failed > 0 ? 1 : 0;
            }
            case "empty":
            {
                if (!args.Contains("--yes"))
                {
                    System.Console.WriteLine($"{entries.Count} staged item(s) would be deleted for good. Nothing was changed. Re-run with --yes to go ahead.");
                    return 3;
                }
                var failed = 0;
                foreach (var e in entries)
                {
                    if (staging.Discard(e.StagedPath, out var error))
                    {
                        System.Console.WriteLine($"deleted  {e.OriginalPath}");
                    }
                    else
                    {
                        failed++;
                        System.Console.WriteLine($"FAILED   {e.OriginalPath}: {error}");
                    }
                }
                return failed > 0 ? 1 : 0;
            }
            default:
                System.Console.Error.WriteLine("staging list | undo (--all | --path P) | empty --yes");
                return 2;
        }
    }

    private static void PrintHelp()
    {
        System.Console.WriteLine("trashpanda scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N] [--source ID] [--band verysafe|safe|caution|risky]");
        System.Console.WriteLine("trashpanda clean (--recommended | --path P...) [--permanent] [--yes] [--staging-root DIR] [scan options]");
        System.Console.WriteLine("  Without --yes nothing changes. Default is staging (undoable); --permanent deletes for good.");
        System.Console.WriteLine("trashpanda staging list | undo (--all | --path ORIGINAL) | empty --yes  [--staging-root DIR]");
        System.Console.WriteLine("Scans downloads, desktop, big files, old files and empty folders,");
        System.Console.WriteLine("scores each item 0-100 for safe-to-delete, prints the master list.");
    }

    private static string FormatBytes(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):F1} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):F1} MB",
        >= 1L << 10 => $"{bytes / (double)(1L << 10):F1} KB",
        _ => $"{bytes} B",
    };

    private static IEnumerable<string> CollectValues(string[] args, string flag)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == flag)
            {
                yield return args[i + 1];
            }
        }
    }

    private static int CollectInt(string[] args, string flag, int fallback)
    {
        var value = CollectValues(args, flag).FirstOrDefault();
        return int.TryParse(value, out var parsed) ? parsed : fallback;
    }
}
