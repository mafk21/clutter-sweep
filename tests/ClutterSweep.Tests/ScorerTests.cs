using ClutterSweep.Core;
using ClutterSweep.Core.Models;
using ClutterSweep.Core.Scoring;
using Xunit;

namespace ClutterSweep.Tests;

public class ScorerTests
{
    private static ClutterItem Item(ClutterCategory category, string path, int ageDays = 400)
    {
        var when = DateTimeOffset.UtcNow - TimeSpan.FromDays(ageDays);
        return new ClutterItem
        {
            Path = path,
            Category = category,
            SourceId = "test",
            LastModified = when,
            LastAccessed = when,
        };
    }

    [Fact]
    public void Empty_folder_scores_very_safe_and_recommended()
    {
        var item = Item(ClutterCategory.EmptyFolder, "/x/empty");
        SafeToDeleteScorer.Score(item);

        Assert.Equal(SafetyBand.VerySafe, item.Band);
        Assert.True(item.RecommendedForSelection);
        Assert.NotEmpty(item.Reasons);
    }

    [Fact]
    public void Temp_junk_in_downloads_scores_very_safe()
    {
        var item = Item(ClutterCategory.DownloadBuildup, "/x/Downloads/halfeaten.crdownload");
        SafeToDeleteScorer.Score(item);

        Assert.Equal(SafetyBand.VerySafe, item.Band);
        Assert.True(item.RecommendedForSelection);
    }

    [Fact]
    public void Installer_in_downloads_scores_safe_or_better()
    {
        var item = Item(ClutterCategory.DownloadBuildup, "/x/Downloads/setup.msi");
        SafeToDeleteScorer.Score(item);

        Assert.True(item.Score >= SafeToDeleteScorer.SafeThreshold);
        Assert.True(item.RecommendedForSelection);
    }

    [Fact]
    public void Recent_personal_document_is_never_recommended()
    {
        var item = Item(ClutterCategory.DesktopClutter, "/x/Desktop/thesis.docx", ageDays: 2);
        SafeToDeleteScorer.Score(item);

        Assert.True(item.Score < SafeToDeleteScorer.SafeThreshold);
        Assert.False(item.RecommendedForSelection);
    }

    [Fact]
    public void Score_is_always_clamped_between_0_and_100()
    {
        var item = Item(ClutterCategory.EmptyFolder, "/x/tmp/junk.tmp");
        SafeToDeleteScorer.Score(item);
        Assert.InRange(item.Score, 0, 100);
    }

    [Fact]
    public void Every_score_carries_plain_language_reasons()
    {
        var item = Item(ClutterCategory.DownloadBuildup, "/x/Downloads/setup.exe");
        SafeToDeleteScorer.Score(item);
        Assert.NotEmpty(item.Reasons);
        Assert.Contains(item.Reasons, r => r.Contains("Downloads"));
    }
}
