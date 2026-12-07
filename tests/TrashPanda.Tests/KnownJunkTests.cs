using TrashPanda.Core;
using TrashPanda.Core.KnownJunk;
using TrashPanda.Core.Models;
using TrashPanda.Core.Scoring;
using Xunit;

namespace TrashPanda.Tests;

public class KnownJunkTests
{
    private static KnownJunkFactory ProjectsOnly(string root) =>
        new(() => Array.Empty<KnownJunkFactory.Location>(), _ => new[] { root });

    private static void AgeDir(string dir, int days)
    {
        Directory.SetLastWriteTimeUtc(dir, DateTime.UtcNow - TimeSpan.FromDays(days));
    }

    [Fact]
    public async Task Finds_node_modules_and_does_not_walk_into_it()
    {
        using var tree = new TempTree();
        tree.File("proj/package.json");
        tree.File("proj/node_modules/a/index.js", 100);
        tree.File("proj/node_modules/a/node_modules/b/index.js", 100);

        var items = await ProjectsOnly(tree.Root).ScanAsync(new ScanOptions());

        var item = Assert.Single(items);
        Assert.Equal("node-modules", item.KnownJunkId);
        Assert.Equal(ClutterCategory.DevArtifact, item.Category);
        Assert.Equal(200, item.SizeBytes);
    }

    [Fact]
    public async Task Build_folders_count_only_when_the_project_file_proves_them()
    {
        using var tree = new TempTree();
        // Look-alikes with no project file next to them: must be left alone.
        tree.File("plain/target/x.bin", 50);
        tree.File("plain/dist/x.bin", 50);
        tree.File("plain/bin/x.bin", 50);
        tree.File("plain/build/x.bin", 50);
        // Real ones.
        tree.File("rust/Cargo.toml");
        tree.File("rust/target/x.bin", 50);
        tree.File("web/package.json");
        tree.File("web/dist/x.js", 50);
        tree.File("app/App.csproj");
        tree.File("app/obj/x.dll", 50);
        tree.File("app/bin/x.dll", 50);

        var items = await ProjectsOnly(tree.Root).ScanAsync(new ScanOptions());

        var names = items.Select(i => Path.GetRelativePath(tree.Root, i.Path).Replace('\\', '/')).OrderBy(s => s).ToList();
        Assert.Equal(new[] { "app/bin", "app/obj", "rust/target", "web/dist" }, names);
    }

    [Fact]
    public async Task Venv_needs_its_pyvenv_cfg()
    {
        using var tree = new TempTree();
        tree.File("a/.venv/pyvenv.cfg", 20);
        tree.File("b/venv/readme.txt", 20);

        var items = await ProjectsOnly(tree.Root).ScanAsync(new ScanOptions());

        var item = Assert.Single(items);
        Assert.Equal("python-venv", item.KnownJunkId);
    }

    [Fact]
    public async Task Active_project_is_never_preselected_but_idle_project_is()
    {
        using var tree = new TempTree();
        tree.File("busy/package.json");
        tree.File("busy/node_modules/a.js", 100);
        tree.File("idle/package.json");
        tree.File("idle/node_modules/a.js", 100);
        var options = new ScanOptions();
        AgeDir(tree.Dir("idle", "node_modules"), 200);
        AgeDir(tree.Dir("idle"), 200);

        var items = await ProjectsOnly(tree.Root).ScanAsync(options);
        foreach (var i in items)
        {
            SafeToDeleteScorer.Score(i, options);
        }

        var busy = items.Single(i => i.Path.Contains("busy"));
        var idle = items.Single(i => i.Path.Contains("idle"));
        Assert.False(busy.RecommendedForSelection);
        Assert.Contains(busy.Reasons, r => r.Contains("14 days"));
        Assert.True(idle.RecommendedForSelection, string.Join("; ", idle.Reasons));
    }

    [Fact]
    public async Task Fixed_locations_with_wildcards_expand_and_empty_ones_are_skipped()
    {
        using var tree = new TempTree();
        tree.File("Chrome/User Data/Default/Cache/Cache_Data/f1", 300);
        tree.File("Chrome/User Data/Profile 1/Cache/Cache_Data/f2", 200);
        tree.Dir("Chrome", "User Data", "Profile 2", "Cache", "Cache_Data"); // empty: nothing to reclaim
        var pattern = Path.Combine(tree.Root, "Chrome", "User Data", "*", "Cache", "Cache_Data");
        var factory = new KnownJunkFactory(
            () => new[] { new KnownJunkFactory.Location(pattern, "browser-cache") },
            _ => Array.Empty<string>());

        var items = await factory.ScanAsync(new ScanOptions());

        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.Equal("browser-cache", i.KnownJunkId));
        Assert.Equal(500, items.Sum(i => i.SizeBytes));
    }

    [Fact]
    public async Task Symlinked_folders_are_never_followed()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        using var tree = new TempTree();
        tree.File("real/package.json");
        tree.File("elsewhere/data.bin", 100);
        Directory.CreateSymbolicLink(Path.Combine(tree.Root, "real", "node_modules"), Path.Combine(tree.Root, "elsewhere"));

        var items = await ProjectsOnly(tree.Root).ScanAsync(new ScanOptions());

        Assert.Empty(items);
    }

    [Fact]
    public async Task Aggregator_keeps_the_known_junk_id_when_another_source_found_the_path_first()
    {
        using var tree = new TempTree();
        tree.File("proj/package.json");
        tree.File("proj/node_modules/a.js", 100);
        var path = Path.Combine(tree.Root, "proj", "node_modules");
        var first = new FixedFactory(new ClutterItem { Path = path, Category = ClutterCategory.CacheOrLog, SourceId = "other", IsDirectory = true, SizeBytes = 100 });
        var aggregator = new ClutterAggregator(new IClutterFactory[] { first, ProjectsOnly(tree.Root) });

        var items = await aggregator.ScanAsync(new ScanOptions { ScanRoots = new[] { tree.Root } });

        var item = Assert.Single(items);
        Assert.Equal("node-modules", item.KnownJunkId);
        Assert.Contains(item.Reasons, r => r.StartsWith("Recognised"));
    }

    [Fact]
    public void Every_catalog_entry_and_category_explains_itself_in_both_languages()
    {
        Assert.NotEmpty(KnownJunkCatalog.All);
        Assert.Equal(KnownJunkCatalog.All.Count, KnownJunkCatalog.All.Select(e => e.Id).Distinct().Count());
        foreach (var e in KnownJunkCatalog.All)
        {
            foreach (var lang in new[] { "en", "ar" })
            {
                Assert.False(string.IsNullOrWhiteSpace(e.Title(lang)), e.Id);
                Assert.False(string.IsNullOrWhiteSpace(e.What(lang)), e.Id);
                Assert.False(string.IsNullOrWhiteSpace(e.IfDeleted(lang)), e.Id);
            }
        }
        foreach (var category in Enum.GetValues<ClutterCategory>())
        {
            var item = new ClutterItem { Path = "/x", Category = category, SourceId = "t" };
            foreach (var lang in new[] { "en", "ar" })
            {
                var text = ItemExplainer.For(item, lang);
                Assert.False(string.IsNullOrWhiteSpace(text.What), category.ToString());
                Assert.False(string.IsNullOrWhiteSpace(text.IfDeleted), category.ToString());
            }
        }
    }

    private sealed class FixedFactory : IClutterFactory
    {
        private readonly ClutterItem _item;
        public FixedFactory(ClutterItem item) => _item = item;
        public string Id => "fixed";
        public string DisplayName => "fixed";
        public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ClutterItem>>(new[] { _item });
    }
}
