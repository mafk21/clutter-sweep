using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>Files piling up in the Downloads folder.</summary>
public sealed class DownloadsFactory : IClutterFactory
{
    public string Id => "downloads";
    public string DisplayName => "Downloads buildup";

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = FileWalker.EnumerateFilesSafe(options.DownloadsPath, recursive: true, cancellationToken)
            .Take(options.MaxItemsPerFactory)
            .Where(path => !IsDesktopShortcut(path))
            .Select(path => FileWalker.ToItem(path, ClutterCategory.DownloadBuildup, Id))
            .ToList();
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    internal static bool IsDesktopShortcut(string path)
    {
        var ext = Path.GetExtension(path);
        return ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".url", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>Files sitting directly on the desktop.</summary>
public sealed class DesktopFactory : IClutterFactory
{
    public string Id => "desktop";
    public string DisplayName => "Desktop clutter";

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = FileWalker.EnumerateFilesSafe(options.DesktopPath, recursive: false, cancellationToken)
            .Take(options.MaxItemsPerFactory)
            .Where(path => !DownloadsFactory.IsDesktopShortcut(path))
            .Select(path => FileWalker.ToItem(path, ClutterCategory.DesktopClutter, Id))
            .ToList();
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }
}
