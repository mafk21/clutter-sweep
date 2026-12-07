using TrashPanda.Core.Models;

namespace TrashPanda.Core.Factories;

/// <summary>
/// Filesystem walking that never throws on locked, hidden or system folders: it just skips them.
/// A cleaner that crashes on one weird folder is useless, so every walk here is defensive.
/// </summary>
internal static class FileWalker
{
    private static readonly HashSet<string> SystemFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "desktop.ini", "thumbs.db", ".ds_store", "ntuser.dat",
    };

    public static bool IsSkippableFileName(string path) => SystemFileNames.Contains(Path.GetFileName(path));

    public static IEnumerable<string> EnumerateFilesSafe(string root, bool recursive, CancellationToken ct, bool includeShellJunkNames = false)
    {
        if (!Directory.Exists(root))
        {
            yield break;
        }

        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = pending.Pop();

            string[] files;
            try
            {
                files = Directory.GetFiles(dir);
            }
            catch (Exception)
            {
                continue; // locked or vanished mid-scan: skip, keep going
            }

            foreach (var file in files)
            {
                if (!includeShellJunkNames && IsSkippableFileName(file))
                {
                    continue;
                }
                yield return file;
            }

            if (!recursive)
            {
                continue;
            }

            string[] subdirs;
            try
            {
                subdirs = Directory.GetDirectories(dir);
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var sub in subdirs)
            {
                if (IsHiddenOrSystem(sub))
                {
                    continue;
                }
                pending.Push(sub);
            }
        }
    }

    public static bool IsHiddenOrSystem(string directoryPath)
    {
        try
        {
            var attr = File.GetAttributes(directoryPath);
            return attr.HasFlag(FileAttributes.Hidden)
                || attr.HasFlag(FileAttributes.System)
                || attr.HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception)
        {
            return true;
        }
    }

    public static ClutterItem ToItem(string path, ClutterCategory category, string sourceId)
    {
        long size = 0;
        DateTimeOffset? modified = null;
        DateTimeOffset? accessed = null;
        try
        {
            var info = new FileInfo(path);
            size = info.Length;
            modified = info.LastWriteTimeUtc;
            accessed = info.LastAccessTimeUtc;
        }
        catch (Exception)
        {
            // metadata is nice-to-have; the item still counts
        }

        return new ClutterItem
        {
            Path = path,
            Category = category,
            SourceId = sourceId,
            IsDirectory = false,
            SizeBytes = size,
            LastModified = modified,
            LastAccessed = accessed,
        };
    }
}
