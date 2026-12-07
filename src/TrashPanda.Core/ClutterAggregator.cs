using TrashPanda.Core.Models;
using TrashPanda.Core.Scoring;

namespace TrashPanda.Core;

/// <summary>
/// Runs every registered factory, merges items found by more than one source into a single
/// master-list row (BCU-style), scores them, and returns the list sorted by score.
/// </summary>
public sealed class ClutterAggregator
{
    private readonly IReadOnlyList<IClutterFactory> _factories;
    private readonly Func<IReadOnlyList<CloudRoot>> _cloudRoots;

    public ClutterAggregator(IEnumerable<IClutterFactory> factories) : this(factories, CloudFolders.Detect)
    {
    }

    /// <summary>Test seam: inject the cloud folders instead of detecting this machine's.</summary>
    public ClutterAggregator(IEnumerable<IClutterFactory> factories, Func<IReadOnlyList<CloudRoot>> cloudRoots)
    {
        _factories = factories.ToArray();
        _cloudRoots = cloudRoots;
    }

    public static ClutterAggregator WithDefaultFactories() => new(new IClutterFactory[]
    {
        new Factories.DownloadsFactory(),
        new Factories.DesktopFactory(),
        new Factories.BigFilesFactory(),
        new Factories.OldFilesFactory(),
        new Factories.EmptyFoldersFactory(),
        new Factories.DuplicatesFactory(),
        new Factories.SimilarPicsFactory(),
        new Factories.ScreenshotsFactory(),
        new Factories.LeftoversFactory(),
        new Factories.SystemJunkFactory(),
        new KnownJunk.KnownJunkFactory(),
    });

    public async Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new ScanOptions();

        var results = await Task.WhenAll(
            _factories.Select(factory => SafeScan(factory, options, cancellationToken))).ConfigureAwait(false);

        var byPath = new Dictionary<string, ClutterItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in results.SelectMany(list => list))
        {
            if (byPath.TryGetValue(item.Path, out var existing))
            {
                if (item.KnownJunkId is not null && existing.KnownJunkId is null)
                {
                    existing.KnownJunkId = item.KnownJunkId;
                    existing.ProjectLastActive = item.ProjectLastActive;
                }
                if (!existing.AlsoFlaggedAs.Contains(item.Category) && item.Category != existing.Category)
                {
                    existing.AlsoFlaggedAs.Add(item.Category);
                }
            }
            else
            {
                byPath[item.Path] = item;
            }
        }

        var cloud = _cloudRoots();
        foreach (var item in byPath.Values)
        {
            item.CloudProvider = CloudFolders.ProviderFor(item.Path, cloud);
            SafeToDeleteScorer.Score(item, options);
            foreach (var extra in item.AlsoFlaggedAs)
            {
                item.Reasons.Add($"Also flagged as: {extra}");
            }
        }

        return byPath.Values
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.SizeBytes)
            .ToArray();
    }

    private static async Task<IReadOnlyList<ClutterItem>> SafeScan(IClutterFactory factory, ScanOptions options, CancellationToken ct)
    {
        try
        {
            return await factory.ScanAsync(options, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // One broken source must never sink the scan.
            return Array.Empty<ClutterItem>();
        }
    }
}
