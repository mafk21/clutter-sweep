using System.Text.Json;

namespace TrashPanda.Core.Batch;

/// <summary>
/// The staging folder and its undo log. Every staged item is recorded as one JSON line
/// in manifest.jsonl, so "undo" always exists until the user empties staging.
/// </summary>
public sealed class StagingManager
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public string Root { get; }

    public StagingManager(string root)
    {
        Root = root;
    }

    public static string DefaultRoot()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(home, "Library", "Application Support", "TrashPanda", "Staging");
        }
        if (OperatingSystem.IsLinux())
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var data = !string.IsNullOrWhiteSpace(xdg) && Path.IsPathRooted(xdg) ? xdg : Path.Combine(home, ".local", "share");
            return Path.Combine(data, "TrashPanda", "Staging");
        }
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(string.IsNullOrEmpty(local) ? home : local, "TrashPanda", "Staging");
    }

    public sealed record ManifestEntry(
        Guid BatchId,
        DateTimeOffset Timestamp,
        string OriginalPath,
        string StagedPath,
        bool IsDirectory,
        long SizeBytes);

    private string ManifestPath => Path.Combine(Root, "manifest.jsonl");

    /// <summary>Moves one file or folder into staging under the batch's folder, preserving its original drive/path shape. Returns the staged path.</summary>
    public string Stage(Guid batchId, string originalPath, bool isDirectory)
    {
        var stagedPath = AllocateStagedPath(batchId, originalPath);
        Directory.CreateDirectory(Path.GetDirectoryName(stagedPath)!);

        if (isDirectory)
        {
            Directory.Move(originalPath, stagedPath);
        }
        else
        {
            File.Move(originalPath, stagedPath);
        }

        AppendManifest(new ManifestEntry(
            batchId,
            DateTimeOffset.UtcNow,
            originalPath,
            stagedPath,
            isDirectory,
            isDirectory ? 0 : new FileInfo(stagedPath).Length));

        return stagedPath;
    }

    /// <summary>Moves a staged item back to where it came from. Fails (returns false) if the original spot is occupied.</summary>
    public bool Restore(string stagedPath, string originalPath, out string? error)
    {
        error = null;
        try
        {
            if (File.Exists(originalPath) || Directory.Exists(originalPath))
            {
                error = "Original location is occupied again";
                return false;
            }
            var parent = Path.GetDirectoryName(originalPath);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }
            if (Directory.Exists(stagedPath))
            {
                Directory.Move(stagedPath, originalPath);
            }
            else
            {
                File.Move(stagedPath, originalPath);
            }
            RemoveManifestEntry(stagedPath);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Permanently deletes one staged item (the user's "empty staging" action, per item).</summary>
    public bool Discard(string stagedPath, out string? error)
    {
        error = null;
        try
        {
            if (Directory.Exists(stagedPath))
            {
                Directory.Delete(stagedPath, recursive: true);
            }
            else if (File.Exists(stagedPath))
            {
                File.Delete(stagedPath);
            }
            RemoveManifestEntry(stagedPath);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public IReadOnlyList<ManifestEntry> ListStaged()
    {
        if (!File.Exists(ManifestPath))
        {
            return Array.Empty<ManifestEntry>();
        }
        var entries = new List<ManifestEntry>();
        foreach (var line in File.ReadAllLines(ManifestPath))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }
            try
            {
                if (JsonSerializer.Deserialize<ManifestEntry>(line) is { } entry)
                {
                    entries.Add(entry);
                }
            }
            catch (JsonException)
            {
                // one corrupt line must not hide the rest of the undo log
            }
        }
        return entries;
    }

    private string AllocateStagedPath(Guid batchId, string originalPath)
    {
        var full = Path.GetFullPath(originalPath);
        // Turn C:\Users\x\Downloads\a.zip into C/Users/x/Downloads/a.zip (or UNC/rooted equivalents).
        var shape = full
            .Replace(":", string.Empty)
            .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

        var candidate = Path.Combine(Root, batchId.ToString("N"), shape);
        if (!File.Exists(candidate) && !Directory.Exists(candidate))
        {
            return candidate;
        }
        // Same original path staged twice in one batch should not happen, but never overwrite.
        for (var i = 2; ; i++)
        {
            var retry = candidate + ".dup" + i;
            if (!File.Exists(retry) && !Directory.Exists(retry))
            {
                return retry;
            }
        }
    }

    private void AppendManifest(ManifestEntry entry)
    {
        Directory.CreateDirectory(Root);
        File.AppendAllText(ManifestPath, JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine);
    }

    private void RemoveManifestEntry(string stagedPath)
    {
        if (!File.Exists(ManifestPath))
        {
            return;
        }
        var kept = ListStaged().Where(e => !e.StagedPath.Equals(stagedPath, StringComparison.OrdinalIgnoreCase)).ToList();
        File.WriteAllLines(ManifestPath, kept.Select(e => JsonSerializer.Serialize(e, JsonOptions)));
    }
}
