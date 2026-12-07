using TrashPanda.Core.Models;
using SkiaSharp;

namespace TrashPanda.Core.Factories;

/// <summary>
/// Near-duplicate pictures: 9x9 grayscale dHash (horizontal + vertical) per image, pairs within the Hamming
/// threshold are unioned into groups, and every group keeps its highest-resolution copy
/// while the rest are flagged. Catches burst shots, re-saves and resized copies that
/// exact hashing misses.
/// </summary>
public sealed class SimilarPicsFactory : IClutterFactory
{
    public string Id => "similar-pics";
    public string DisplayName => "Similar pics";

    /// <summary>Gradient direction alone cannot tell a dark plain image from a bright one, so overall brightness must also match.</summary>
    private const int MaxMeanDifference = 12;

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff",
    };

    public async Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var hashed = new List<(string Path, ulong Hash, ulong VHash, int Mean, long Pixels)>();
        foreach (var root in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in FileWalker.EnumerateFilesSafe(root, recursive: true, cancellationToken))
            {
                if (hashed.Count >= options.MaxPicturesPerScan)
                {
                    break;
                }
                if (!ImageExtensions.Contains(Path.GetExtension(file)))
                {
                    continue;
                }
                var result = await TryHash(file, cancellationToken).ConfigureAwait(false);
                if (result is { } r)
                {
                    hashed.Add((file, r.Hash, r.VHash, r.Mean, r.Pixels));
                }
            }
        }

        // Union-find over similarity pairs, so a burst of 8 near-identical shots forms ONE group
        // with ONE keeper, instead of pairwise flagging that could mark every copy.
        var parent = Enumerable.Range(0, hashed.Count).ToArray();
        int Find(int x) => parent[x] == x ? x : parent[x] = Find(parent[x]);

        for (var i = 0; i < hashed.Count; i++)
        {
            for (var j = i + 1; j < hashed.Count; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Math.Abs(hashed[i].Mean - hashed[j].Mean) <= MaxMeanDifference
                    && Hamming(hashed[i].Hash, hashed[j].Hash) + Hamming(hashed[i].VHash, hashed[j].VHash) <= options.SimilarPicMaxHammingDistance * 2)
                {
                    parent[Find(i)] = Find(j);
                }
            }
        }

        var groups = hashed
            .Select((h, index) => (h, group: Find(index)))
            .GroupBy(x => x.group)
            .Where(g => g.Count() > 1);

        var items = new List<ClutterItem>();
        foreach (var group in groups)
        {
            // Highest resolution survives; ties go to the shorter path (tidier home), then the oldest.
            var keeper = group
                .OrderBy(x => -x.h.Pixels)
                .ThenBy(x => x.h.Path.Length)
                .ThenBy(x => SafeLastWrite(x.h.Path))
                .First().h.Path;

            foreach (var member in group)
            {
                if (member.h.Path.Equals(keeper, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var item = FileWalker.ToItem(member.h.Path, ClutterCategory.SimilarPic, Id);
                item.Reasons.Add($"Looks nearly identical to {keeper}");
                items.Add(item);
                if (items.Count >= options.MaxItemsPerFactory)
                {
                    return items;
                }
            }
        }
        return items;
    }

    internal static int Hamming(ulong a, ulong b)
    {
        var x = a ^ b;
        var count = 0;
        while (x != 0)
        {
            x &= x - 1;
            count++;
        }
        return count;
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

    /// <summary>dHash: shrink to 9x8, each bit says "this pixel is brighter than its right neighbor".</summary>
    internal static async Task<(ulong Hash, ulong VHash, int Mean, long Pixels)?> TryHash(string file, CancellationToken ct)
    {
        try
        {
            using var bitmap = await Task.Run(() => SKBitmap.Decode(file), ct).ConfigureAwait(false);
            if (bitmap is null)
            {
                return null;
            }
            var pixels = (long)bitmap.Width * bitmap.Height;
            using var small = bitmap.Resize(new SKImageInfo(9, 9, SKColorType.Rgba8888), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            if (small is null)
            {
                return null;
            }

            static int Luminance(SKColor c) => (c.Red * 299 + c.Green * 587 + c.Blue * 114) / 1000;

            // Horizontal AND vertical gradients. A horizontal-only hash is blank for any plain vertical
            // gradient, which made unrelated flat images look identical.
            ulong hash = 0;
            ulong vhash = 0;
            var total = 0;
            for (var y = 0; y < 8; y++)
            {
                for (var x = 0; x < 8; x++)
                {
                    hash <<= 1;
                    vhash <<= 1;
                    var here = Luminance(small.GetPixel(x, y));
                    total += here;
                    if (here > Luminance(small.GetPixel(x + 1, y)))
                    {
                        hash |= 1;
                    }
                    if (here > Luminance(small.GetPixel(x, y + 1)))
                    {
                        vhash |= 1;
                    }
                }
            }
            return (hash, vhash, total / 64, pixels);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return null; // corrupt or unsupported image: skip it, never sink the scan
        }
    }
}
