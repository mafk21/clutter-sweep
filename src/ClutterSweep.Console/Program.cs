using System.Text.Json;
using ClutterSweep.Core;
using ClutterSweep.Core.Models;

namespace ClutterSweep.Cli;

/// <summary>
/// CLI harness for the engine while the WPF app is unbuilt.
/// Usage: cluttersweep scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N]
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
        System.Console.WriteLine($"{"TOTAL",-10} {items.Count,6} {FormatBytes(items.Sum(i => i.SizeBytes)),12}");
        System.Console.WriteLine();

        foreach (var item in items.Take(50))
        {
            System.Console.WriteLine($"[{item.Score,3} {item.Band,-8}] {FormatBytes(item.SizeBytes),10}  {item.Path}");
            if (item.Reasons.Count > 0)
            {
                System.Console.WriteLine($"        why: {string.Join("; ", item.Reasons)}");
            }
        }
        if (items.Count > 50)
        {
            System.Console.WriteLine($"... and {items.Count - 50} more (use --json for the full list)");
        }
    }

    private static void PrintHelp()
    {
        System.Console.WriteLine("cluttersweep scan [--json] [--root PATH]... [--min-score N] [--big-file-mb N] [--old-days N] [--source ID] [--band verysafe|safe|caution|risky]");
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
