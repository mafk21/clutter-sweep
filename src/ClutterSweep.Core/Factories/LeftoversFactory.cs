using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>
/// Leftover hunter: folders under AppData/ProgramData whose app is no longer installed.
/// BCU's leftover engine, pointed at old uninstalls. Matching is conservative by design:
/// anything we cannot prove is orphaned is simply not flagged.
/// </summary>
public sealed class LeftoversFactory : IClutterFactory
{
    /// <summary>Well-known folder owners that are never leftovers, no matter what the registry says.</summary>
    private static readonly HashSet<string> NeverLeftover = new(StringComparer.OrdinalIgnoreCase)
    {
        "microsoft", "windows", "common files", "google", "mozilla", "apple", "intel", "nvidia", "amd",
        "temp", "tmp", "cache", "packages", "fonts", "drivers", "driverstore",
    };

    private readonly Func<IReadOnlySet<string>> _installedAppsProvider;
    private readonly Func<IReadOnlyList<string>> _leftoverRootsProvider;

    public string Id => "leftovers";
    public string DisplayName => "Uninstall leftovers";

    public LeftoversFactory(
        Func<IReadOnlySet<string>>? installedAppsProvider = null,
        Func<IReadOnlyList<string>>? leftoverRootsProvider = null)
    {
        _installedAppsProvider = installedAppsProvider ?? InstalledApps.FromRegistry;
        _leftoverRootsProvider = leftoverRootsProvider ?? DefaultLeftoverRoots;
    }

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var installed = _installedAppsProvider();
        if (installed.Count == 0)
        {
            // No installed-app list (non-Windows, or registry unreadable): we cannot prove
            // anything is orphaned, so we flag nothing. Never guess with a deleter.
            return Task.FromResult<IReadOnlyList<ClutterItem>>(Array.Empty<ClutterItem>());
        }

        var items = new List<ClutterItem>();
        foreach (var root in _leftoverRootsProvider())
        {
            string[] children;
            try
            {
                if (!Directory.Exists(root))
                {
                    continue;
                }
                children = Directory.GetDirectories(root);
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var folder in children)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (items.Count >= options.MaxItemsPerFactory)
                {
                    break;
                }
                if (FileWalker.IsHiddenOrSystem(folder))
                {
                    continue;
                }
                var name = Path.GetFileName(folder);
                if (NeverLeftover.Contains(name))
                {
                    continue;
                }
                if (MatchesAnyInstalledApp(name, installed))
                {
                    continue;
                }

                var item = new ClutterItem
                {
                    Path = folder,
                    Category = ClutterCategory.UninstallLeftover,
                    SourceId = Id,
                    IsDirectory = true,
                    SizeBytes = 0,
                    LastModified = SafeLastWrite(folder),
                };
                item.Reasons.Add("No installed app matches this folder; likely left behind by an uninstall");
                items.Add(item);
            }
        }
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    /// <summary>Token overlap either way counts as a match ("Mozilla" folder vs "Mozilla Firefox" app).</summary>
    internal static bool MatchesAnyInstalledApp(string folderName, IReadOnlySet<string> installedApps)
    {
        var folderTokens = Tokenize(folderName);
        if (folderTokens.Count == 0)
        {
            return true; // unmatchable means unknown, unknown means keep
        }
        foreach (var app in installedApps)
        {
            var appTokens = Tokenize(app);
            if (appTokens.Count == 0)
            {
                continue;
            }
            if (folderTokens.IsSubsetOf(appTokens) || appTokens.IsSubsetOf(folderTokens))
            {
                return true;
            }
        }
        return false;
    }

    private static HashSet<string> Tokenize(string name)
    {
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = new System.Text.StringBuilder();
        foreach (var ch in name)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(char.ToLowerInvariant(ch));
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }
        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }
        // Drop tokens too generic to mean anything.
        tokens.Remove("app");
        tokens.Remove("the");
        tokens.Remove("inc");
        tokens.Remove("ltd");
        tokens.Remove("llc");
        return tokens;
    }

    private static IReadOnlyList<string> DefaultLeftoverRoots()
    {
        if (!OperatingSystem.IsWindows())
        {
            return Array.Empty<string>();
        }
        var roots = new List<string>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (!string.IsNullOrEmpty(local)) roots.Add(local);
        if (!string.IsNullOrEmpty(roaming)) roots.Add(roaming);
        if (!string.IsNullOrEmpty(programData)) roots.Add(programData);
        return roots;
    }

    private static DateTimeOffset? SafeLastWrite(string path)
    {
        try
        {
            return Directory.GetLastWriteTimeUtc(path);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

/// <summary>Reads installed app display names from the Windows registry uninstall keys. Empty anywhere else.</summary>
internal static class InstalledApps
{
    public static IReadOnlySet<string> FromRegistry()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!OperatingSystem.IsWindows())
        {
            return names;
        }

        try
        {
            ReadUninstallKey(names, Microsoft.Win32.Registry.LocalMachine,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            ReadUninstallKey(names, Microsoft.Win32.Registry.LocalMachine,
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall");
            ReadUninstallKey(names, Microsoft.Win32.Registry.CurrentUser,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
        }
        catch (Exception)
        {
            // Registry trouble means an incomplete app list, and an incomplete list means
            // false leftovers. Return empty instead: flag nothing when unsure.
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
        return names;
    }

    private static void ReadUninstallKey(HashSet<string> names, Microsoft.Win32.RegistryKey hive, string path)
    {
        using var key = hive.OpenSubKey(path);
        if (key is null)
        {
            return;
        }
        foreach (var subName in key.GetSubKeyNames())
        {
            try
            {
                using var sub = key.OpenSubKey(subName);
                if (sub?.GetValue("DisplayName") is string displayName && !string.IsNullOrWhiteSpace(displayName))
                {
                    names.Add(displayName);
                }
            }
            catch (Exception)
            {
                // one bad subkey is not a reason to distrust the rest
            }
        }
    }
}
