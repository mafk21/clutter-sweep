using System.Security.Cryptography;
using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>
/// Exact duplicates: group by size first (cheap), then SHA-256 the same-size groups.
/// For each duplicate set, one "best copy" is kept and every other copy is flagged.
/// Best copy = the one outside Downloads/Desktop, then shortest path, then oldest.
/// </summary>
public sealed class DuplicatesFactory : IClutterFactory
{
    public string Id => "duplicates";
    public string DisplayName => "Duplicate files";

    public async Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var bySize = new Dictionary<long, List<string>>();
        foreach (var root in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in FileWalker.EnumerateFilesSafe(root, recursive: true, cancellationToken))
            {
                long size;
                try
                {
                    size = new FileInfo(file).Length;
                }
                catch (Exception)
                {
                    continue;
                }
                if (size < options.DuplicateMinFileBytes)
                {
                    continue;
                }
                if (!bySize.TryGetValue(size, out var list))
                {
                    bySize[size] = list = new List<string>();
                }
                list.Add(file);
            }
        }

        var items = new List<ClutterItem>();
        foreach (var (_, sameSize) in bySize.Where(p => p.Value.Count > 1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var byHash = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var file in sameSize)
            {
                var hash = await TryHash(file, cancellationToken).ConfigureAwait(false);
                if (hash is null)
                {
                    continue;
                }
                if (!byHash.TryGetValue(hash, out var list))
                {
                    byHash[hash] = list = new List<string>();
                }
                list.Add(file);
            }

            foreach (var (_, copies) in byHash.Where(p => p.Value.Count > 1))
            {
                var best = PickBestCopy(copies, options);
                foreach (var copy in copies.Where(c => !c.Equals(best, StringComparison.OrdinalIgnoreCase)))
                {
                    var item = FileWalker.ToItem(copy, ClutterCategory.DuplicateFile, Id);
                    item.Reasons.Add($"Exact duplicate of {best}");
                    items.Add(item);
                    if (items.Count >= options.MaxItemsPerFactory)
                    {
                        return items;
                    }
                }
            }
        }
        return items;
    }

    internal static string PickBestCopy(IReadOnlyList<string> copies, ScanOptions options)
    {
        bool IsShed(string path) =>
            path.StartsWith(options.DownloadsPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(options.DesktopPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        return copies
            .OrderBy(c => IsShed(c) ? 1 : 0)          // a copy living in a real folder beats one in the shed
            .ThenBy(c => c.Length)                     // shorter path usually means a tidier home
            .ThenBy(c => SafeLastWrite(c))             // older is likelier the original
            .First();
    }

    private static DateTime SafeLastWrite(string path)
    {
        try
        {
            return File.GetLastWriteTimeUtc(path);
        }
        catch (Exception)
        {
            return DateTime.MaxValue;
        }
    }

    private static async Task<string?> TryHash(string file, CancellationToken ct)
    {
        try
        {
            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var hash = await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false);
            return Convert.ToHexString(hash);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null; // locked or vanished: skip, hashing must never sink the scan
        }
    }
}
