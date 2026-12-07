using ClutterSweep.Core;
using ClutterSweep.Core.Factories;
using ClutterSweep.Core.Models;
using Xunit;

namespace ClutterSweep.Tests;

public class FactoryTests
{
    [Fact]
    public async Task Downloads_factory_finds_files_and_skips_shortcuts_and_system_files()
    {
        using var tree = new TempTree();
        tree.File("Downloads/setup.exe");
        tree.File("Downloads/notes.txt");
        tree.File("Downloads/shortcut.lnk");
        tree.File("Downloads/desktop.ini");
        tree.File("Downloads/sub/more.bin");

        var options = new ScanOptions { DownloadsPath = tree.Dir("Downloads") };
        var items = await new DownloadsFactory().ScanAsync(options);

        var names = items.Select(i => Path.GetFileName(i.Path)).ToList();
        Assert.Contains("setup.exe", names);
        Assert.Contains("notes.txt", names);
        Assert.Contains("more.bin", names);
        Assert.DoesNotContain("shortcut.lnk", names);
        Assert.DoesNotContain("desktop.ini", names);
        Assert.All(items, i => Assert.Equal(ClutterCategory.DownloadBuildup, i.Category));
    }

    [Fact]
    public async Task Desktop_factory_is_not_recursive()
    {
        using var tree = new TempTree();
        tree.File("Desktop/loose.txt");
        tree.File("Desktop/folder/nested.txt");

        var options = new ScanOptions { DesktopPath = tree.Dir("Desktop") };
        var items = await new DesktopFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.EndsWith("loose.txt", items[0].Path);
    }

    [Fact]
    public async Task Big_files_factory_respects_threshold()
    {
        using var tree = new TempTree();
        tree.File("root/small.bin", sizeBytes: 100);
        tree.File("root/big.bin", sizeBytes: 2 * 1024 * 1024);

        var options = new ScanOptions
        {
            ScanRoots = new[] { tree.Dir("root") },
            BigFileThresholdBytes = 1024 * 1024,
        };
        var items = await new BigFilesFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.EndsWith("big.bin", items[0].Path);
    }

    [Fact]
    public async Task Old_files_factory_respects_age_cutoff()
    {
        using var tree = new TempTree();
        tree.File("root/fresh.txt", ageDays: 5);
        tree.File("root/ancient.txt", ageDays: 800);

        var options = new ScanOptions
        {
            ScanRoots = new[] { tree.Dir("root") },
            OldFileAgeDays = 365,
        };
        var items = await new OldFilesFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.EndsWith("ancient.txt", items[0].Path);
    }

    [Fact]
    public async Task Empty_folders_factory_yields_top_empty_tree_only()
    {
        using var tree = new TempTree();
        tree.Dir("root/empty/inner/deeper");
        tree.Dir("root/hasfiles");
        tree.File("root/hasfiles/one.txt");

        var options = new ScanOptions { ScanRoots = new[] { tree.Dir("root") } };
        var items = await new EmptyFoldersFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.EndsWith("empty", items[0].Path);
        Assert.True(items[0].IsDirectory);
    }

    [Fact]
    public async Task Empty_folders_factory_never_calls_a_locked_tree_empty()
    {
        using var tree = new TempTree();
        var dir = tree.Dir("root/occupied");
        tree.File("root/occupied/hidden-payload.txt");

        var options = new ScanOptions { ScanRoots = new[] { tree.Dir("root") } };
        var items = await new EmptyFoldersFactory().ScanAsync(options);

        Assert.DoesNotContain(items, i => i.Path == dir);
    }

    [Fact]
    public async Task Empty_folders_factory_never_calls_a_repo_empty()
    {
        using var tree = new TempTree();
        var repo = tree.Dir("root/old-project");
        tree.File("root/old-project/.git/HEAD"); // hidden metadata dir must veto "empty"

        var options = new ScanOptions { ScanRoots = new[] { tree.Dir("root") } };
        var items = await new EmptyFoldersFactory().ScanAsync(options);

        Assert.DoesNotContain(items, i => i.Path == repo);
    }

    [Fact]
    public async Task Factories_survive_missing_directories()
    {
        var missing = Path.Combine(Path.GetTempPath(), "cluttersweep-no-such-dir-" + Guid.NewGuid().ToString("N"));
        var options = new ScanOptions
        {
            DownloadsPath = missing,
            DesktopPath = missing,
            ScanRoots = new[] { missing },
        };

        Assert.Empty(await new DownloadsFactory().ScanAsync(options));
        Assert.Empty(await new DesktopFactory().ScanAsync(options));
        Assert.Empty(await new BigFilesFactory().ScanAsync(options));
        Assert.Empty(await new OldFilesFactory().ScanAsync(options));
        Assert.Empty(await new EmptyFoldersFactory().ScanAsync(options));
    }
}
