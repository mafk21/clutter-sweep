using TrashPanda.Core.Models;

namespace TrashPanda.Core.Batch;

/// <summary>
/// The "how much can I safely get back" number. Counts only rows rated Very Safe or Safe, the same rows
/// the list pre-selects. Caution and Risky rows never count toward it.
/// </summary>
public sealed record ReclaimableSummary(int SafeCount, long SafeBytes, int TotalCount, long TotalBytes)
{
    public static ReclaimableSummary Compute(IEnumerable<ClutterItem> items)
    {
        int safeCount = 0, total = 0;
        long safeBytes = 0, totalBytes = 0;
        foreach (var item in items)
        {
            total++;
            totalBytes += item.SizeBytes;
            if (item.Band is SafetyBand.VerySafe or SafetyBand.Safe)
            {
                safeCount++;
                safeBytes += item.SizeBytes;
            }
        }
        return new ReclaimableSummary(safeCount, safeBytes, total, totalBytes);
    }

    /// <summary>The rows a "Safe only" clean selects: Very Safe and Safe, nothing else.</summary>
    public static IReadOnlyList<ClutterItem> SafeOnly(IEnumerable<ClutterItem> items) =>
        items.Where(i => i.Band is SafetyBand.VerySafe or SafetyBand.Safe).ToList();
}
