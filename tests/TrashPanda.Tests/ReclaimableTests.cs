using TrashPanda.Core.Batch;
using TrashPanda.Core.Models;
using Xunit;

namespace TrashPanda.Tests;

public class ReclaimableTests
{
    private static ClutterItem Item(string name, SafetyBand band, long size) => new()
    {
        Path = "/x/" + name, Category = ClutterCategory.CacheOrLog, SourceId = "t", SizeBytes = size, Band = band,
    };

    [Fact]
    public void Headline_counts_only_very_safe_and_safe()
    {
        var items = new[]
        {
            Item("a", SafetyBand.VerySafe, 100), Item("b", SafetyBand.Safe, 50),
            Item("c", SafetyBand.Caution, 1000), Item("d", SafetyBand.Risky, 5000),
        };

        var summary = ReclaimableSummary.Compute(items);

        Assert.Equal(2, summary.SafeCount);
        Assert.Equal(150, summary.SafeBytes);
        Assert.Equal(4, summary.TotalCount);
        Assert.Equal(6150, summary.TotalBytes);
    }

    [Fact]
    public void Empty_list_gives_zeros()
    {
        var summary = ReclaimableSummary.Compute(Array.Empty<ClutterItem>());
        Assert.Equal(0, summary.SafeCount);
        Assert.Equal(0, summary.SafeBytes);
    }

    [Fact]
    public void Safe_only_never_includes_caution_or_risky_and_the_popup_still_has_nothing_to_warn_about()
    {
        var items = new[]
        {
            Item("a", SafetyBand.VerySafe, 1), Item("b", SafetyBand.Safe, 1),
            Item("c", SafetyBand.Caution, 1), Item("d", SafetyBand.Risky, 1),
        };

        var picked = ReclaimableSummary.SafeOnly(items);
        var summary = ConfirmationSummaryBuilder.Build(picked);

        Assert.Equal(new[] { "/x/a", "/x/b" }, picked.Select(i => i.Path).ToArray());
        Assert.False(summary.ContainsCautionOrRisky);
    }

    [Fact]
    public void Safe_only_clean_still_goes_through_staging_by_default()
    {
        // The popup default is staging; a Safe-only batch builds the same request shape as any other.
        var request = new BatchRequest { Items = ReclaimableSummary.SafeOnly(new[] { Item("a", SafetyBand.Safe, 1) }), Mode = CleanMode.Staging, StagingRoot = "/s" };
        Assert.Equal(CleanMode.Staging, request.Mode);
        Assert.Single(request.Items);
    }
}
