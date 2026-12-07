using TrashPanda.Core;
using TrashPanda.Core.Batch;
using TrashPanda.Core.KnownJunk;
using TrashPanda.Core.Localization;
using TrashPanda.Core.Models;
using TrashPanda.Core.Scoring;
using Xunit;

namespace TrashPanda.Tests;

public class CloudFoldersTests
{
    private static string? NoEnv(string _) => null;

    [Fact]
    public void Detects_home_folders_for_each_provider()
    {
        using var tree = new TempTree();
        tree.Dir("OneDrive");
        tree.Dir("OneDrive - Contoso");
        tree.Dir("Dropbox");
        tree.Dir("iCloudDrive");
        tree.Dir("Google Drive");
        tree.Dir("Documents"); // ordinary folder, must not be flagged

        var roots = CloudFolders.Detect(tree.Root, NoEnv, null);

        var byName = roots.ToDictionary(r => Path.GetFileName(r.Path), r => r.Provider);
        Assert.Equal("OneDrive", byName["OneDrive"]);
        Assert.Equal("OneDrive", byName["OneDrive - Contoso"]);
        Assert.Equal("Dropbox", byName["Dropbox"]);
        Assert.Equal("iCloud Drive", byName["iCloudDrive"]);
        Assert.Equal("Google Drive", byName["Google Drive"]);
        Assert.DoesNotContain("Documents", byName.Keys);
    }

    [Fact]
    public void Detects_macos_cloud_storage_and_icloud()
    {
        using var tree = new TempTree();
        tree.Dir("Library", "CloudStorage", "OneDrive-Personal");
        tree.Dir("Library", "CloudStorage", "Dropbox");
        tree.Dir("Library", "CloudStorage", "GoogleDrive-me@example.com");
        tree.Dir("Library", "Mobile Documents");

        var providers = CloudFolders.Detect(tree.Root, NoEnv, null).Select(r => r.Provider).OrderBy(p => p, StringComparer.Ordinal).ToList();

        Assert.Equal(new[] { "Dropbox", "Google Drive", "OneDrive", "iCloud Drive" }, providers);
    }

    [Fact]
    public void Onedrive_environment_variable_and_dropbox_info_file_are_honoured()
    {
        using var tree = new TempTree();
        var oneDrive = tree.Dir("elsewhere", "Work OneDrive");
        var dropbox = tree.Dir("D", "MyBox");
        Directory.CreateDirectory(Path.Combine(tree.Root, ".dropbox"));
        File.WriteAllText(Path.Combine(tree.Root, ".dropbox", "info.json"), "{\"personal\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(dropbox) + "}}");

        var roots = CloudFolders.Detect(tree.Root, n => n == "OneDriveCommercial" ? oneDrive : null, null);

        Assert.Contains(roots, r => r.Provider == "OneDrive" && r.Path == oneDrive);
        Assert.Contains(roots, r => r.Provider == "Dropbox" && r.Path == dropbox);
    }

    [Fact]
    public void Broken_dropbox_file_and_missing_folders_are_ignored()
    {
        using var tree = new TempTree();
        Directory.CreateDirectory(Path.Combine(tree.Root, ".dropbox"));
        File.WriteAllText(Path.Combine(tree.Root, ".dropbox", "info.json"), "not json {{{");

        var roots = CloudFolders.Detect(tree.Root, n => "/definitely/not/here", null);

        Assert.Empty(roots);
    }

    [Fact]
    public void ProviderFor_matches_the_folder_and_what_is_inside_but_not_look_alikes()
    {
        var root = Path.Combine(Path.GetTempPath(), "cloudtest", "OneDrive");
        var roots = new[] { new CloudRoot("OneDrive", root) };

        Assert.Equal("OneDrive", CloudFolders.ProviderFor(root, roots));
        Assert.Equal("OneDrive", CloudFolders.ProviderFor(Path.Combine(root, "Docs", "a.pdf"), roots));
        Assert.Null(CloudFolders.ProviderFor(root + "-old", roots));
        Assert.Null(CloudFolders.ProviderFor(Path.Combine(Path.GetTempPath(), "cloudtest", "Other"), roots));
        Assert.Null(CloudFolders.ProviderFor(root, Array.Empty<CloudRoot>()));
    }

    [Fact]
    public void Cloud_items_are_capped_at_caution_and_never_preselected_even_when_otherwise_junk()
    {
        var item = new ClutterItem
        {
            Path = "/x/OneDrive/old.tmp", Category = ClutterCategory.CacheOrLog, SourceId = "t",
            LastModified = DateTimeOffset.UtcNow.AddDays(-2000), CloudProvider = "OneDrive",
        };
        var plain = new ClutterItem
        {
            Path = "/x/plain/old.tmp", Category = ClutterCategory.CacheOrLog, SourceId = "t",
            LastModified = DateTimeOffset.UtcNow.AddDays(-2000),
        };

        SafeToDeleteScorer.Score(item);
        SafeToDeleteScorer.Score(plain);

        Assert.True(plain.RecommendedForSelection);
        Assert.False(item.RecommendedForSelection);
        Assert.Equal(SafetyBand.Caution, item.Band);
        Assert.Contains(item.Reasons, r => r.StartsWith("Synced cloud folder (OneDrive)"));
    }

    [Fact]
    public async Task Aggregator_flags_cloud_rows_and_leaves_the_rest_alone()
    {
        using var tree = new TempTree();
        tree.File("OneDrive/Docs/a.tmp", 100, ageDays: 900);
        tree.File("Plain/b.tmp", 100, ageDays: 900);
        var inCloud = new ClutterItem { Path = Path.Combine(tree.Root, "OneDrive", "Docs", "a.tmp"), Category = ClutterCategory.CacheOrLog, SourceId = "f", SizeBytes = 100, LastModified = DateTimeOffset.UtcNow.AddDays(-900) };
        var outside = new ClutterItem { Path = Path.Combine(tree.Root, "Plain", "b.tmp"), Category = ClutterCategory.CacheOrLog, SourceId = "f", SizeBytes = 100, LastModified = DateTimeOffset.UtcNow.AddDays(-900) };
        var aggregator = new ClutterAggregator(
            new IClutterFactory[] { new FixedFactory(inCloud, outside) },
            () => new[] { new CloudRoot("OneDrive", Path.Combine(tree.Root, "OneDrive")) });

        var items = await aggregator.ScanAsync(new ScanOptions());

        Assert.Equal("OneDrive", items.Single(i => i.Path == inCloud.Path).CloudProvider);
        Assert.Null(items.Single(i => i.Path == outside.Path).CloudProvider);
        Assert.False(items.Single(i => i.Path == inCloud.Path).RecommendedForSelection);
        Assert.True(items.Single(i => i.Path == outside.Path).RecommendedForSelection);
        Assert.Equal(0, ReclaimableSummary.Compute(items.Where(i => i.CloudProvider is not null)).SafeCount);
    }

    [Fact]
    public void Confirm_summary_counts_cloud_items_and_explanations_warn_in_both_languages()
    {
        var cloud = new ClutterItem { Path = "/x/OneDrive/a", Category = ClutterCategory.OldFile, SourceId = "t", Band = SafetyBand.Caution, CloudProvider = "Dropbox" };
        var plain = new ClutterItem { Path = "/x/b", Category = ClutterCategory.OldFile, SourceId = "t", Band = SafetyBand.Safe };

        Assert.Equal(1, ConfirmationSummaryBuilder.Build(new[] { cloud, plain }).CloudItemCount);
        Assert.Contains("Dropbox", ItemExplainer.For(cloud, "en").IfDeleted);
        Assert.Contains("Dropbox", ItemExplainer.For(cloud, "ar").IfDeleted);
        Assert.DoesNotContain("syncs", ItemExplainer.For(plain, "en").IfDeleted);
        Assert.NotEqual(
            "Synced cloud folder (Dropbox): deleting here may remove it from your other devices too",
            ReasonLocalizer.Translate("Synced cloud folder (Dropbox): deleting here may remove it from your other devices too", "ar"));
    }

    [Fact]
    public void Disk_map_clean_of_a_cloud_item_keeps_its_cloud_flag_for_the_popup()
    {
        var item = new ClutterItem { Path = "/x/OneDrive/a", Category = ClutterCategory.OldFile, SourceId = "t", Band = SafetyBand.Caution, CloudProvider = "OneDrive" };
        var summary = ConfirmationSummaryBuilder.Build(new[] { item });
        Assert.Equal(1, summary.CloudItemCount);
        Assert.True(summary.ContainsCautionOrRisky);
    }

    private sealed class FixedFactory : IClutterFactory
    {
        private readonly ClutterItem[] _items;
        public FixedFactory(params ClutterItem[] items) => _items = items;
        public string Id => "fixed";
        public string DisplayName => "fixed";
        public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ClutterItem>>(_items);
    }
}
