using TrashPanda.Core.Batch;
using TrashPanda.Core.Factories;
using TrashPanda.Core.Models;

namespace TrashPanda.Core.KnownJunk;

/// <summary>
/// Finds the junk named in <see cref="KnownJunkCatalog"/>: tool caches at their fixed per-OS places,
/// browser caches, and rebuildable project folders (node_modules, build output) under your folders.
/// Only exact catalog matches are returned. A folder that merely looks big or old is never reported here.
/// </summary>
public sealed class KnownJunkFactory : IClutterFactory
{
    public string Id => "known-junk";
    public string DisplayName => "Known junk (caches, dev folders)";

    public sealed record Location(string PathPattern, string EntryId);

    private const int MaxWalkDepth = 7;

    private static readonly HashSet<string> NeverEnter = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", "AppData", "Library", ".Trash", "$RECYCLE.BIN", "System Volume Information",
    };

    private readonly Func<IReadOnlyList<Location>> _locations;
    private readonly Func<ScanOptions, IReadOnlyList<string>>? _projectRoots;

    public KnownJunkFactory() : this(DefaultLocations, null)
    {
    }

    /// <summary>Test seam: inject the fixed locations and the project roots to walk.</summary>
    public KnownJunkFactory(Func<IReadOnlyList<Location>> locations, Func<ScanOptions, IReadOnlyList<string>>? projectRoots)
    {
        _locations = locations;
        _projectRoots = projectRoots;
    }

    public static IReadOnlyList<Location> DefaultLocations()
    {
        var home = KnownFolders.UserProfile();
        var list = new List<Location>
        {
            new(Path.Combine(home, ".cargo", "registry", "cache"), "cargo-cache"),
            new(Path.Combine(home, ".gradle", "caches"), "gradle-cache"),
            new(Path.Combine(home, ".m2", "repository"), "maven-repo"),
            new(Path.Combine(home, ".nuget", "packages"), "nuget-packages"),
        };
        if (OperatingSystem.IsWindows())
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
            {
                list.Add(new(Path.Combine(local, "npm-cache"), "npm-cache"));
                list.Add(new(Path.Combine(local, "Yarn", "Cache"), "yarn-cache"));
                list.Add(new(Path.Combine(local, "pnpm", "store"), "pnpm-store"));
                list.Add(new(Path.Combine(local, "pip", "Cache"), "pip-cache"));
                list.Add(new(Path.Combine(local, "go-build"), "go-cache"));
                list.Add(new(Path.Combine(local, "Google", "Chrome", "User Data", "*", "Cache", "Cache_Data"), "browser-cache"));
                list.Add(new(Path.Combine(local, "Google", "Chrome", "User Data", "*", "Code Cache"), "browser-cache"));
                list.Add(new(Path.Combine(local, "Microsoft", "Edge", "User Data", "*", "Cache", "Cache_Data"), "browser-cache"));
                list.Add(new(Path.Combine(local, "Microsoft", "Edge", "User Data", "*", "Code Cache"), "browser-cache"));
                list.Add(new(Path.Combine(local, "Mozilla", "Firefox", "Profiles", "*", "cache2"), "browser-cache"));
                list.Add(new(Path.Combine(local, "CrashDumps"), "windows-crash-dumps"));
                list.Add(new(Path.Combine(local, "D3DSCache"), "windows-shader-cache"));
                list.Add(new(Path.Combine(local, "Microsoft", "Windows", "INetCache"), "windows-inet-cache"));
                list.Add(new(Path.Combine(local, "Microsoft", "Windows", "WER"), "windows-error-reports"));
            }
            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive");
            if (!string.IsNullOrEmpty(systemDrive))
            {
                list.Add(new(systemDrive + Path.DirectorySeparatorChar + "Windows.old", "windows-old"));
            }
        }
        else if (OperatingSystem.IsMacOS())
        {
            var caches = Path.Combine(home, "Library", "Caches");
            list.Add(new(Path.Combine(home, ".npm", "_cacache"), "npm-cache"));
            list.Add(new(Path.Combine(caches, "Yarn"), "yarn-cache"));
            list.Add(new(Path.Combine(home, "Library", "pnpm", "store"), "pnpm-store"));
            list.Add(new(Path.Combine(caches, "pip"), "pip-cache"));
            list.Add(new(Path.Combine(caches, "go-build"), "go-cache"));
            list.Add(new(Path.Combine(caches, "Google", "Chrome"), "browser-cache"));
            list.Add(new(Path.Combine(caches, "com.apple.Safari"), "browser-cache"));
            list.Add(new(Path.Combine(caches, "Firefox", "Profiles", "*", "cache2"), "browser-cache"));
        }
        else
        {
            var xdgCache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
            var cache = !string.IsNullOrWhiteSpace(xdgCache) && Path.IsPathRooted(xdgCache) ? xdgCache : Path.Combine(home, ".cache");
            var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var data = !string.IsNullOrWhiteSpace(xdgData) && Path.IsPathRooted(xdgData) ? xdgData : Path.Combine(home, ".local", "share");
            list.Add(new(Path.Combine(home, ".npm", "_cacache"), "npm-cache"));
            list.Add(new(Path.Combine(cache, "yarn"), "yarn-cache"));
            list.Add(new(Path.Combine(data, "pnpm", "store"), "pnpm-store"));
            list.Add(new(Path.Combine(cache, "pip"), "pip-cache"));
            list.Add(new(Path.Combine(cache, "go-build"), "go-cache"));
            list.Add(new(Path.Combine(cache, "google-chrome"), "browser-cache"));
            list.Add(new(Path.Combine(cache, "chromium"), "browser-cache"));
            list.Add(new(Path.Combine(cache, "mozilla", "firefox", "*", "cache2"), "browser-cache"));
        }
        return list;
    }

    public static IReadOnlyList<string> DefaultProjectRoots(ScanOptions options)
    {
        var home = KnownFolders.UserProfile();
        var roots = new List<string>(options.ScanRoots);
        foreach (var name in new[] { "code", "Code", "projects", "Projects", "dev", "Dev", "src", "repos", "Repos", "source", "workspace", "work", "GitHub", "git" })
        {
            var path = Path.Combine(home, name);
            if (Directory.Exists(path))
            {
                roots.Add(path);
            }
        }
        return roots.Where(r => !string.Equals(r, home, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = new List<ClutterItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var location in _locations())
        {
            foreach (var path in Expand(location.PathPattern))
            {
                cancellationToken.ThrowIfCancellationRequested();
                AddDirectory(items, seen, path, location.EntryId, null, options, cancellationToken);
            }
        }

        var roots = (_projectRoots ?? DefaultProjectRoots)(options);
        foreach (var root in roots)
        {
            WalkProjects(root, 0, items, seen, options, cancellationToken);
        }
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    /// <summary>Expands "*" path segments to the folders that exist. A pattern without "*" is returned as is if present.</summary>
    internal static IEnumerable<string> Expand(string pattern)
    {
        var parts = pattern.Split(Path.DirectorySeparatorChar);
        var current = new List<string> { pattern.StartsWith(Path.DirectorySeparatorChar) ? Path.DirectorySeparatorChar.ToString() : string.Empty };
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length == 0)
            {
                continue;
            }
            var next = new List<string>();
            foreach (var basePath in current)
            {
                if (part == "*")
                {
                    try
                    {
                        foreach (var dir in Directory.EnumerateDirectories(basePath))
                        {
                            next.Add(dir);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    next.Add(basePath.Length == 0 ? part : (basePath.EndsWith(Path.DirectorySeparatorChar) ? basePath + part : basePath + Path.DirectorySeparatorChar + part));
                }
            }
            current = next;
        }
        return current.Where(Directory.Exists);
    }

    private void WalkProjects(string dir, int depth, List<ClutterItem> items, HashSet<string> seen, ScanOptions options, CancellationToken ct)
    {
        if (depth > MaxWalkDepth || items.Count >= options.MaxItemsPerFactory)
        {
            return;
        }
        ct.ThrowIfCancellationRequested();
        string[] children;
        try
        {
            children = Directory.GetDirectories(dir);
        }
        catch (Exception)
        {
            return;
        }
        foreach (var child in children)
        {
            var name = Path.GetFileName(child);
            if (IsLink(child) || NeverEnter.Contains(name))
            {
                continue;
            }
            var entryId = MatchProjectArtifact(dir, name);
            if (entryId is not null)
            {
                AddDirectory(items, seen, child, entryId, dir, options, ct);
                continue; // never walk into a match
            }
            WalkProjects(child, depth + 1, items, seen, options, ct);
        }
    }

    /// <summary>Exact rules: a folder only counts when the project file that proves what it is sits next to it.</summary>
    internal static string? MatchProjectArtifact(string parent, string name)
    {
        bool Has(string file) => File.Exists(Path.Combine(parent, file));
        bool HasIn(string sub, string file) => File.Exists(Path.Combine(parent, sub, file));
        bool HasAny(string pattern)
        {
            try { return Directory.EnumerateFiles(parent, pattern).Any(); } catch (Exception) { return false; }
        }
        switch (name)
        {
            case "node_modules":
                return "node-modules";
            case "__pycache__":
            case ".pytest_cache":
            case ".mypy_cache":
            case ".ruff_cache":
                return "python-cache";
            case "target":
                return Has("Cargo.toml") ? "rust-target" : null;
            case "bin":
            case "obj":
                return HasAny("*.csproj") || HasAny("*.fsproj") || HasAny("*.vbproj") ? "dotnet-build" : null;
            case "dist":
            case "build":
            case ".next":
            case ".nuxt":
            case ".turbo":
            case ".parcel-cache":
                return Has("package.json") ? "js-build" : null;
            case ".venv":
            case "venv":
                return HasIn(name, "pyvenv.cfg") ? "python-venv" : null;
        }
        return null;
    }

    private void AddDirectory(List<ClutterItem> items, HashSet<string> seen, string path, string entryId, string? projectDir, ScanOptions options, CancellationToken ct)
    {
        if (items.Count >= options.MaxItemsPerFactory || !seen.Add(path) || IsLink(path))
        {
            return;
        }
        if (PathGuard.RefusalReason(path) is not null)
        {
            return; // never list what the guard would refuse to touch
        }
        long size = 0;
        foreach (var f in FileWalker.EnumerateFilesSafe(path, recursive: true, ct, includeShellJunkNames: true))
        {
            try { size += new FileInfo(f).Length; } catch (Exception) { }
        }
        if (size == 0)
        {
            return; // nothing to reclaim
        }
        DateTimeOffset? active = null;
        if (projectDir is not null)
        {
            try { active = new DirectoryInfo(projectDir).LastWriteTimeUtc; } catch (Exception) { }
        }
        DateTimeOffset? modified = null;
        try { modified = new DirectoryInfo(path).LastWriteTimeUtc; } catch (Exception) { }
        var entry = KnownJunkCatalog.Find(entryId);
        items.Add(new ClutterItem
        {
            Path = path,
            Category = entry?.IsProjectArtifact == true ? ClutterCategory.DevArtifact : ClutterCategory.CacheOrLog,
            SourceId = Id,
            IsDirectory = true,
            SizeBytes = size,
            LastModified = modified,
            KnownJunkId = entryId,
            ProjectLastActive = active,
        });
    }

    private static bool IsLink(string path)
    {
        try
        {
            return File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception)
        {
            return true;
        }
    }
}
