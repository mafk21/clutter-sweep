using TrashPanda.Core.Models;

namespace TrashPanda.Core.Batch;

/// <summary>
/// Everything the confirmation popup shows, computed once when the user hits Clean.
/// The popup appears before EVERY batch; there is no "don't ask again" by design.
/// </summary>
public static class ConfirmationSummaryBuilder
{
    public sealed record ConfirmationSummary(
        int ItemCount,
        long TotalBytes,
        IReadOnlyDictionary<SafetyBand, int> ByBand,
        bool ContainsCautionOrRisky,
        IReadOnlyList<string> CautionOrRiskyPaths,
        int CloudItemCount = 0);

    public static ConfirmationSummary Build(IReadOnlyList<ClutterItem> selected)
    {
        var byBand = selected
            .GroupBy(i => i.Band)
            .ToDictionary(g => g.Key, g => g.Count()) as IReadOnlyDictionary<SafetyBand, int>;

        var needsGlance = selected
            .Where(i => i.Band is SafetyBand.Caution or SafetyBand.Risky)
            .Select(i => i.Path)
            .ToArray();

        return new ConfirmationSummary(
            selected.Count,
            selected.Sum(i => i.SizeBytes),
            byBand,
            needsGlance.Length > 0,
            needsGlance,
            selected.Count(i => i.CloudProvider is not null));
    }
}
