using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>
/// Folders (including whole trees) that hold no files at all.
/// Yields only the top-most folder of an empty tree, so deleting one entry removes the whole husk.
/// </summary>
public sealed class EmptyFoldersFactory : IClutterFactory
{
    public string Id => "empty-folders";
    public string DisplayName => "Empty folders";

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = new List<ClutterItem>();
        foreach (var root in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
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

            foreach (var child in children)
            {
                if (items.Count >= options.MaxItemsPerFactory)
                {
                    break;
                }
                if (FileWalker.IsHiddenOrSystem(child))
                {
                    continue;
                }
                if (TreeHasNoFiles(child, cancellationToken))
                {
                    items.Add(new ClutterItem
                    {
                        Path = child,
                        Category = ClutterCategory.EmptyFolder,
                        SourceId = Id,
                        IsDirectory = true,
                        SizeBytes = 0,
                        LastModified = SafeLastWrite(child),
                    });
                }
            }
        }
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    /// <summary>True when the directory tree contains zero files. Locked subtrees count as non-empty: never call something empty if we could not look inside.</summary>
    internal static bool TreeHasNoFiles(string root, CancellationToken ct)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var dir = pending.Pop();
            try
            {
                if (Directory.EnumerateFiles(dir).Any())
                {
                    return false;
                }
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    if (FileWalker.IsHiddenOrSystem(sub))
                    {
                        // We refuse to look inside hidden/system subtrees, so we can never
                        // prove them empty (think .git). Uninspected means not empty.
                        return false;
                    }
                    pending.Push(sub);
                }
            }
            catch (Exception)
            {
                return false; // could not inspect: do not call it empty
            }
        }
        return true;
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
