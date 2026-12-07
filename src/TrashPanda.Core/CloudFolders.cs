using System.Text.Json;

namespace TrashPanda.Core;

/// <summary>A folder a cloud service keeps in sync with other devices.</summary>
public sealed record CloudRoot(string Provider, string Path);

/// <summary>
/// Finds synced cloud folders (OneDrive, iCloud Drive, Dropbox, Google Drive and a few others). Deleting a file inside one
/// usually deletes it on your other devices and online too, so these rows are flagged and never pre-selected.
/// Detection only reads folder names, environment variables and Dropbox's own settings file. It never touches the folders.
/// </summary>
public static class CloudFolders
{
    public static IReadOnlyList<CloudRoot> Detect() =>
        Detect(KnownFolders.UserProfile(), Environment.GetEnvironmentVariable, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static IReadOnlyList<CloudRoot> Detect(string home, Func<string, string?> getEnv, string? localAppData)
    {
        var roots = new List<CloudRoot>();
        void Add(string provider, string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || !Directory.Exists(path))
            {
                return;
            }
            var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (full.Length == 0 || !roots.Any(r => r.Path.Equals(full, StringComparison.OrdinalIgnoreCase)))
            {
                roots.Add(new CloudRoot(provider, full));
            }
        }

        // OneDrive sets these on Windows.
        foreach (var name in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
        {
            Add("OneDrive", getEnv(name));
        }

        // Plain folders in the home directory.
        foreach (var dir in SafeDirs(home))
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase)) Add("OneDrive", dir);
            else if (name.StartsWith("Dropbox", StringComparison.OrdinalIgnoreCase)) Add("Dropbox", dir);
            else if (name.Equals("iCloudDrive", StringComparison.OrdinalIgnoreCase) || name.Equals("iCloud Drive", StringComparison.OrdinalIgnoreCase)) Add("iCloud Drive", dir);
            else if (name.StartsWith("Google Drive", StringComparison.OrdinalIgnoreCase)) Add("Google Drive", dir);
            else if (name.Equals("Box", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Box Sync", StringComparison.OrdinalIgnoreCase)) Add("Box", dir);
            else if (name.StartsWith("pCloud", StringComparison.OrdinalIgnoreCase)) Add("pCloud", dir);
            else if (name.Equals("MEGA", StringComparison.OrdinalIgnoreCase)) Add("MEGA", dir);
        }

        // macOS puts modern providers under Library/CloudStorage and iCloud under Mobile Documents.
        foreach (var dir in SafeDirs(Path.Combine(home, "Library", "CloudStorage")))
        {
            var name = Path.GetFileName(dir);
            if (name.StartsWith("OneDrive", StringComparison.OrdinalIgnoreCase)) Add("OneDrive", dir);
            else if (name.StartsWith("Dropbox", StringComparison.OrdinalIgnoreCase)) Add("Dropbox", dir);
            else if (name.StartsWith("GoogleDrive", StringComparison.OrdinalIgnoreCase)) Add("Google Drive", dir);
            else if (name.StartsWith("Box", StringComparison.OrdinalIgnoreCase)) Add("Box", dir);
            else if (name.StartsWith("pCloud", StringComparison.OrdinalIgnoreCase)) Add("pCloud", dir);
        }
        Add("iCloud Drive", Path.Combine(home, "Library", "Mobile Documents"));

        // Dropbox records its real folder in info.json, even when it is not in the home directory.
        var infoFiles = new List<string> { Path.Combine(home, ".dropbox", "info.json") };
        if (!string.IsNullOrEmpty(localAppData))
        {
            infoFiles.Add(Path.Combine(localAppData, "Dropbox", "info.json"));
        }
        foreach (var info in infoFiles)
        {
            foreach (var path in ReadDropboxPaths(info))
            {
                Add("Dropbox", path);
            }
        }
        return roots;
    }

    /// <summary>The provider that syncs this path, or null. A path counts when it is the folder or anything inside it.</summary>
    public static string? ProviderFor(string path, IReadOnlyList<CloudRoot> roots)
    {
        if (roots.Count == 0 || string.IsNullOrEmpty(path))
        {
            return null;
        }
        string full;
        try { full = Path.GetFullPath(path); } catch (Exception) { return null; }
        foreach (var root in roots)
        {
            if (full.Equals(root.Path, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(root.Path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                return root.Provider;
            }
        }
        return null;
    }

    private static IEnumerable<string> SafeDirs(string path)
    {
        try
        {
            return Directory.Exists(path) ? Directory.EnumerateDirectories(path).ToList() : Enumerable.Empty<string>();
        }
        catch (Exception)
        {
            return Enumerable.Empty<string>();
        }
    }

    private static IEnumerable<string> ReadDropboxPaths(string infoFile)
    {
        var found = new List<string>();
        try
        {
            if (!File.Exists(infoFile))
            {
                return found;
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(infoFile));
            foreach (var account in doc.RootElement.EnumerateObject())
            {
                if (account.Value.ValueKind == JsonValueKind.Object
                    && account.Value.TryGetProperty("path", out var p)
                    && p.ValueKind == JsonValueKind.String
                    && p.GetString() is { } value)
                {
                    found.Add(value);
                }
            }
        }
        catch (Exception)
        {
            // an unreadable settings file just means no extra root
        }
        return found;
    }
}
