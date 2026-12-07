using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>The top space hogs across the scan roots.</summary>
public sealed class BigFilesFactory : IClutterFactory
{
    public string Id => "big-files";
    public string DisplayName => "Huge files";

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = WalkRoots(options, cancellationToken)
            .Where(item => item.SizeBytes >= options.BigFileThresholdBytes)
            .Select(item => item with { Category = ClutterCategory.BigFile, SourceId = Id })
            .Take(options.MaxItemsPerFactory)
            .ToList();
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    internal static IEnumerable<ClutterItem> WalkRoots(ScanOptions options, CancellationToken ct)
    {
        foreach (var root in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in FileWalker.EnumerateFilesSafe(root, recursive: true, ct))
            {
                yield return FileWalker.ToItem(file, ClutterCategory.BigFile, "walk");
            }
        }
    }
}

/// <summary>Files untouched for longer than the configured age.</summary>
public sealed class OldFilesFactory : IClutterFactory
{
    public string Id => "old-files";
    public string DisplayName => "Ancient files";

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow - TimeSpan.FromDays(options.OldFileAgeDays);
        var items = BigFilesFactory.WalkRoots(options, cancellationToken)
            .Where(item => item.LastModified is { } modified && modified < cutoff)
            .Select(item => item with { Category = ClutterCategory.OldFile, SourceId = Id })
            .Take(options.MaxItemsPerFactory)
            .ToList();
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }
}
