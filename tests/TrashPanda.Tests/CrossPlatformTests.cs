using SkiaSharp;
using TrashPanda.Core;
using TrashPanda.Core.Batch;
using TrashPanda.Core.Factories;
using TrashPanda.Core.Models;
using TrashPanda.Core.Scoring;
using Xunit;

namespace TrashPanda.Tests;

public class SystemJunkTests
{
    [Fact]
    public async Task Cache_and_trash_children_become_rows_with_sizes_and_right_category()
    {
        using var tree = new TempTree();
        tree.File("cache/appA/blob.bin", sizeBytes: 5000);
        tree.File("cache/appA/more.bin", sizeBytes: 2000);
        tree.File("cache/loose.log", sizeBytes: 100);
        tree.File("trash/old-thing.txt", sizeBytes: 50);

        var factory = new SystemJunkFactory(() => new[]
        {
            new SystemJunkFactory.JunkRoot(Path.Combine(tree.Root, "cache"), ClutterCategory.CacheOrLog),
            new SystemJunkFactory.JunkRoot(Path.Combine(tree.Root, "trash"), ClutterCategory.TrashContents),
            new SystemJunkFactory.JunkRoot(Path.Combine(tree.Root, "does-not-exist"), ClutterCategory.CacheOrLog),
        });
        var items = await factory.ScanAsync(new ScanOptions { ScanRoots = Array.Empty<string>() });

        var appA = Assert.Single(items, i => i.Path.EndsWith("appA"));
        Assert.True(appA.IsDirectory);
        Assert.Equal(7000, appA.SizeBytes);
        Assert.Equal(ClutterCategory.TrashContents, items.Single(i => i.Path.EndsWith("old-thing.txt")).Category);
        Assert.Equal(3, items.Count);
    }

    [Fact]
    public async Task Shell_junk_files_are_found_in_scan_roots_and_real_files_are_not()
    {
        using var tree = new TempTree();
        tree.File("Pictures/.DS_Store");
        tree.File("Docs/Thumbs.db");
        tree.File("Docs/thesis.docx");
        var items = await new SystemJunkFactory(() => Array.Empty<SystemJunkFactory.JunkRoot>())
            .ScanAsync(new ScanOptions { ScanRoots = new[] { tree.Root } });
        Assert.Equal(2, items.Count);
        Assert.DoesNotContain(items, i => i.Path.EndsWith("thesis.docx"));
    }

    [Fact]
    public async Task Symlinks_inside_a_cache_are_never_listed()
    {
        if (OperatingSystem.IsWindows()) return;
        using var tree = new TempTree();
        var outside = tree.File("outside/precious.bin");
        tree.Dir("cache");
        File.CreateSymbolicLink(Path.Combine(tree.Root, "cache", "link"), outside);
        var items = await new SystemJunkFactory(() => new[] { new SystemJunkFactory.JunkRoot(Path.Combine(tree.Root, "cache"), ClutterCategory.CacheOrLog) })
            .ScanAsync(new ScanOptions { ScanRoots = Array.Empty<string>() });
        Assert.Empty(items);
    }

    [Fact]
    public void Default_roots_are_per_os_and_never_empty_on_a_desktop_os()
    {
        var roots = SystemJunkFactory.DefaultRoots();
        Assert.NotEmpty(roots);
        if (OperatingSystem.IsMacOS()) Assert.Contains(roots, r => r.Path.EndsWith(Path.Combine("Library", "Caches")));
        if (OperatingSystem.IsLinux()) Assert.Contains(roots, r => r.Category == ClutterCategory.TrashContents);
        if (OperatingSystem.IsWindows()) Assert.Contains(roots, r => r.Path.EndsWith("Temp"));
    }

    [Fact]
    public void Cache_and_trash_score_as_safe_to_clean()
    {
        var item = new ClutterItem { Path = "/x/cache", Category = ClutterCategory.CacheOrLog, SourceId = "t", LastModified = DateTimeOffset.UtcNow - TimeSpan.FromDays(100) };
        SafeToDeleteScorer.Score(item);
        Assert.True(item.Score >= 60, $"score {item.Score}");
    }
}

public class ScorerRecencyTests
{
    [Fact]
    public void Old_modified_time_wins_over_a_recent_access_time()
    {
        var item = new ClutterItem
        {
            Path = "/x/old.dat", Category = ClutterCategory.OldFile, SourceId = "t",
            LastModified = DateTimeOffset.UtcNow - TimeSpan.FromDays(2000),
            LastAccessed = DateTimeOffset.UtcNow,
        };
        SafeToDeleteScorer.Score(item);
        Assert.DoesNotContain("Used in the last 30 days", item.Reasons);
        Assert.Contains("Untouched for a very long time", item.Reasons);
    }
}

public class PlainGradientTests
{
    private static async Task Gradient(string path, int from, int to)
    {
        using var bitmap = new SKBitmap(200, 120);
        for (var y = 0; y < 120; y++)
            for (var x = 0; x < 200; x++)
            {
                var v = (byte)(from + (to - from) * y / 119);
                bitmap.SetPixel(x, y, new SKColor(v, v, v));
            }
        await using var s = File.Create(path);
        using var img = SKImage.FromBitmap(bitmap);
        img.Encode(SKEncodedImageFormat.Png, 100).SaveTo(s);
    }

    [Fact]
    public async Task Two_different_plain_vertical_gradients_are_not_called_similar()
    {
        using var tree = new TempTree();
        await Gradient(Path.Combine(tree.Dir("p"), "a.png"), 255, 128);
        await Gradient(Path.Combine(tree.Dir("p"), "b.png"), 128, 0);
        Assert.Empty(await new SimilarPicsFactory().ScanAsync(new ScanOptions { ScanRoots = new[] { tree.Root } }));
    }
}

public class PathGuardPerOsTests
{
    [Fact]
    public void Staging_root_is_inside_the_users_profile_on_every_os()
    {
        var root = StagingManager.DefaultRoot();
        Assert.StartsWith(KnownFolders.UserProfile(), root);
        Assert.EndsWith(Path.Combine("TrashPanda", "Staging"), root);
        if (OperatingSystem.IsMacOS()) Assert.Contains("Application Support", root);
    }

    [Fact]
    public void Macos_protected_paths_are_refused_and_temp_is_allowed()
    {
        if (!OperatingSystem.IsMacOS()) return;
        foreach (var p in new[] { "/System/Library", "/Applications", "/Library/Preferences", "/usr/bin", "/Users", "/Volumes", "/private/etc/hosts" })
            Assert.NotNull(PathGuard.RefusalReason(p));
        Assert.NotNull(PathGuard.RefusalReason(Path.Combine(KnownFolders.UserProfile(), "Library")));
        Assert.Null(PathGuard.RefusalReason(Path.Combine(Path.GetTempPath(), "x.txt")));
    }

    [Fact]
    public void Linux_protected_paths_are_refused()
    {
        if (!OperatingSystem.IsLinux()) return;
        foreach (var p in new[] { "/lib", "/opt/x", "/boot/vmlinuz", "/dev/null", "/run/user", "/root", "/home", "/proc/1" })
            Assert.NotNull(PathGuard.RefusalReason(p));
        Assert.NotNull(PathGuard.RefusalReason(Path.Combine(KnownFolders.UserProfile(), ".ssh", "id_ed25519")));
    }

    [Fact]
    public void Windows_protected_paths_are_refused()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.NotNull(PathGuard.RefusalReason(Environment.GetFolderPath(Environment.SpecialFolder.Windows)));
        Assert.NotNull(PathGuard.RefusalReason(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)));
        Assert.NotNull(PathGuard.RefusalReason(@"C:\"));
    }
}
