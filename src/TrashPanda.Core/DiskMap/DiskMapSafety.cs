using TrashPanda.Core.Models;

namespace TrashPanda.Core.DiskMap;

/// <summary>
/// Ties the disk map to the safety scores. A map node that is exactly a scanned clutter row shows that row's band.
/// Everything else is unrated, and anything the user picks from the map without a rating is treated as Risky:
/// never pre-selected, and the confirmation popup lists it as needing a look.
/// </summary>
public static class DiskMapSafety
{
    public static ClutterItem? Match(DiskNode node, IReadOnlyDictionary<string, ClutterItem> byPath) =>
        node.IsSynthetic ? null : byPath.TryGetValue(node.Path, out var item) ? item : null;

    public static IReadOnlyDictionary<string, ClutterItem> Index(IEnumerable<ClutterItem> items)
    {
        var map = new Dictionary<string, ClutterItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            map[item.Path] = item;
        }
        return map;
    }

    /// <summary>The row to hand to the clean flow for this node: the scanned row when there is one, else an unrated Risky row.</summary>
    public static ClutterItem ToCleanItem(DiskNode node, IReadOnlyDictionary<string, ClutterItem> byPath)
    {
        var matched = Match(node, byPath);
        if (matched is not null)
        {
            return matched;
        }
        var item = new ClutterItem
        {
            Path = node.Path,
            Category = ClutterCategory.BigFile,
            SourceId = "disk-map",
            IsDirectory = node.IsDirectory,
            SizeBytes = node.SizeBytes,
            LastModified = node.LastModified,
            Score = 0,
            Band = SafetyBand.Risky,
            RecommendedForSelection = false,
        };
        item.Reasons.Add("Picked by you from the disk map, not rated by the scan");
        return item;
    }
}
