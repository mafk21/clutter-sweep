using TrashPanda.Core.Models;

namespace TrashPanda.Core.Factories;

/// <summary>
/// Per-OS clutter sources: app caches and logs, thumbnail caches, the Trash, and the junk files
/// the OS shells drop everywhere (.DS_Store, Thumbs.db). Each folder source is listed one level deep,
/// so every app's cache is one row you can accept or skip. Windows-only sources stay Windows-only.
/// </summary>
public sealed class SystemJunkFactory : IClutterFactory
{
    public string Id => "system-junk";
    public string DisplayName => "Caches, logs and Trash";

    private static readonly HashSet<string> ShellJunkNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".DS_Store", "Thumbs.db", "ehthumbs.db",
    };

    public sealed record JunkRoot(string Path, ClutterCategory Category);

    private readonly Func<IReadOnlyList<JunkRoot>> _roots;

    public SystemJunkFactory() : this(DefaultRoots)
    {
    }

    /// <summary>Test seam: inject the folders instead of reading this machine's.</summary>
    public SystemJunkFactory(Func<IReadOnlyList<JunkRoot>> roots)
    {
        _roots = roots;
    }

    public static IReadOnlyList<JunkRoot> DefaultRoots()
    {
        var home = KnownFolders.UserProfile();
        var roots = new List<JunkRoot>();
        if (OperatingSystem.IsMacOS())
        {
            roots.Add(new(Path.Combine(home, "Library", "Caches"), ClutterCategory.CacheOrLog));
            roots.Add(new(Path.Combine(home, "Library", "Logs"), ClutterCategory.CacheOrLog));
            roots.Add(new(Path.Combine(home, ".Trash"), ClutterCategory.TrashContents));
        }
        else if (OperatingSystem.IsLinux())
        {
            var xdgCache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            var cache = !string.IsNullOrWhiteSpace(xdgCache) && Path.IsPathRooted(xdgCache) ? xdgCache : Path.Combine(home, ".cache");
            var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var data = !string.IsNullOrWhiteSpace(xdgData) && Path.IsPathRooted(xdgData) ? xdgData : Path.Combine(home, ".local", "share");
            roots.Add(new(cache, ClutterCategory.CacheOrLog));
            roots.Add(new(Path.Combine(data, "Trash", "files"), ClutterCategory.TrashContents));
        }
        else if (OperatingSystem.IsWindows())
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
            {
                roots.Add(new(Path.Combine(local, "Temp"), ClutterCategory.CacheOrLog));
                roots.Add(new(Path.Combine(local, "Microsoft", "Windows", "Explorer"), ClutterCategory.CacheOrLog));
            }
        }
        return roots;
    }

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = new List<ClutterItem>();
        foreach (var root in _roots())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(root.Path))
            {
                continue;
            }
            IEnumerable<string> children;
            try
            {
                children = Directory.EnumerateFileSystemEntries(root.Path).ToList();
            }
            catch (Exception)
            {
                continue;
            }
            foreach (var child in children)
            {
                if (items.Count >= options.MaxItemsPerFactory)
                {
                    break;
                }
                var item = ToItem(child, root.Category, cancellationToken);
                if (item is not null)
                {
                    items.Add(item);
                }
            }
        }

        // Shell junk files wherever the user keeps things.
        foreach (var scanRoot in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in FileWalker.EnumerateFilesSafe(scanRoot, recursive: true, cancellationToken, includeShellJunkNames: true))
            {
                if (ShellJunkNames.Contains(Path.GetFileName(file)) && items.Count < options.MaxItemsPerFactory)
                {
                    items.Add(FileWalker.ToItem(file, ClutterCategory.CacheOrLog, Id));
                }
            }
        }
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    private ClutterItem? ToItem(string path, ClutterCategory category, CancellationToken ct)
    {
        try
        {
            var attrs = File.GetAttributes(path);
            if (attrs.HasFlag(FileAttributes.ReparsePoint))
            {
                return null; // never follow or touch links
            }
            if (!attrs.HasFlag(FileAttributes.Directory))
            {
                var file = FileWalker.ToItem(path, category, Id);
                return file;
            }
            long size = 0;
            foreach (var f in FileWalker.EnumerateFilesSafe(path, recursive: true, ct))
            {
                try { size += new FileInfo(f).Length; } catch (Exception) { }
            }
            var info = new DirectoryInfo(path);
            return new ClutterItem
            {
                Path = path,
                Category = category,
                SourceId = Id,
                IsDirectory = true,
                SizeBytes = size,
                LastModified = info.LastWriteTimeUtc,
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
