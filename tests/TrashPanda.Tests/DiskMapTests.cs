using TrashPanda.Core.Batch;
using TrashPanda.Core.DiskMap;
using TrashPanda.Core.Models;
using TrashPanda.Core.Treemap;
using Xunit;

namespace TrashPanda.Tests;

public class DiskMapTests
{
    [Fact]
    public void Scanner_totals_sizes_and_sorts_biggest_first()
    {
        using var tree = new TempTree();
        tree.File("a/big.bin", 1000);
        tree.File("a/small.bin", 10);
        tree.File("b/mid.bin", 300);
        tree.File("top.txt", 5);

        var root = DiskScanner.Scan(tree.Root);

        Assert.Equal(1315, root.SizeBytes);
        Assert.Equal(4, root.FileCount);
        Assert.Equal(new[] { "a", "b", "top.txt" }, root.Children.Select(c => c.Name).ToArray());
        Assert.Equal(1010, root.Children[0].SizeBytes);
        Assert.Same(root, root.Children[0].Parent);
    }

    [Fact]
    public void Scanner_keeps_only_the_biggest_files_and_buckets_the_rest_without_losing_size()
    {
        using var tree = new TempTree();
        for (var i = 1; i <= 10; i++)
        {
            tree.File($"d/f{i}.bin", i * 10);
        }

        var root = DiskScanner.Scan(tree.Root, filesKeptPerFolder: 3);

        var d = root.Children.Single();
        Assert.Equal(550, d.SizeBytes);
        Assert.Equal(4, d.Children.Count);
        var bucket = d.Children.Single(c => c.IsSynthetic);
        Assert.Equal(7, bucket.FileCount);
        Assert.Equal(280, bucket.SizeBytes);
        Assert.Equal(550, d.Children.Sum(c => c.SizeBytes));
    }

    [Fact]
    public void Scanner_never_follows_symlinked_folders()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        using var tree = new TempTree();
        tree.File("real/x.bin", 100);
        tree.File("other/y.bin", 5000);
        Directory.CreateSymbolicLink(Path.Combine(tree.Root, "real", "link"), Path.Combine(tree.Root, "other"));

        var root = DiskScanner.Scan(Path.Combine(tree.Root, "real"));

        Assert.Equal(100, root.SizeBytes);
        Assert.DoesNotContain(root.Children, c => c.Name == "link");
    }

    [Fact]
    public void Scanner_counts_sizes_past_the_node_cap_so_totals_stay_true()
    {
        using var tree = new TempTree();
        tree.File("a/b/c/deep.bin", 700);
        tree.File("a/x.bin", 30);

        var root = DiskScanner.Scan(tree.Root, maxNodes: 2);

        Assert.Equal(730, root.SizeBytes);
    }

    [Fact]
    public void Scanner_can_be_cancelled()
    {
        using var tree = new TempTree();
        tree.File("a/x.bin", 1);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => DiskScanner.Scan(tree.Root, null, cts.Token));
    }

    [Fact]
    public void Detach_removes_a_node_and_shrinks_every_ancestor()
    {
        using var tree = new TempTree();
        tree.File("a/b/big.bin", 900);
        tree.File("a/keep.bin", 100);
        var root = DiskScanner.Scan(tree.Root);
        var a = root.Children.Single();
        var b = a.Children.Single(c => c.Name == "b");

        b.Detach();

        Assert.Equal(100, a.SizeBytes);
        Assert.Equal(100, root.SizeBytes);
        Assert.Equal(1, root.FileCount);
        Assert.DoesNotContain(a.Children, c => c.Name == "b");
    }

    [Fact]
    public void Largest_files_lists_files_from_all_levels_biggest_first()
    {
        using var tree = new TempTree();
        tree.File("a/deep/huge.bin", 500);
        tree.File("a/mid.bin", 200);
        tree.File("small.bin", 5);
        var root = DiskScanner.Scan(tree.Root);

        var top = root.LargestFiles(2);

        Assert.Equal(new[] { "huge.bin", "mid.bin" }, top.Select(n => n.Name).ToArray());
    }

    [Fact]
    public void Squarify_fills_the_rectangle_proportionally_without_overlap_or_overflow()
    {
        var sizes = new long[] { 600, 300, 200, 100, 50, 25, 10 };
        var cells = TreemapLayout.Squarify(sizes, 0, 0, 800, 500);

        Assert.Equal(sizes.Length, cells.Count);
        var area = cells.Sum(c => c.Width * c.Height);
        Assert.Equal(800 * 500, area, 3);
        foreach (var c in cells)
        {
            Assert.InRange(c.X, -0.001, 800.001);
            Assert.InRange(c.Y, -0.001, 500.001);
            Assert.True(c.X + c.Width <= 800.001 && c.Y + c.Height <= 500.001);
            Assert.Equal(sizes[c.Index] / (double)sizes.Sum() * 800 * 500, c.Width * c.Height, 3);
        }
        for (var i = 0; i < cells.Count; i++)
        {
            for (var j = i + 1; j < cells.Count; j++)
            {
                var a = cells[i];
                var b = cells[j];
                var overlapX = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                var overlapY = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
                Assert.False(overlapX > 0.01 && overlapY > 0.01, $"cells {i} and {j} overlap");
            }
        }
    }

    [Fact]
    public void Squarify_handles_empty_and_zero_sizes()
    {
        Assert.Empty(TreemapLayout.Squarify(Array.Empty<long>(), 0, 0, 100, 100));
        Assert.Empty(TreemapLayout.Squarify(new long[] { 0, 0 }, 0, 0, 100, 100));
        Assert.Single(TreemapLayout.Squarify(new long[] { 5, 0 }, 0, 0, 100, 100));
    }

    [Fact]
    public void Unrated_map_picks_become_risky_and_raise_the_popup_warning_while_rated_ones_keep_their_band()
    {
        using var tree = new TempTree();
        tree.File("proj/node_modules/a.js", 100);
        tree.File("photos/me.jpg", 100);
        var root = DiskScanner.Scan(tree.Root);
        var rated = new ClutterItem
        {
            Path = Path.Combine(tree.Root, "proj", "node_modules"), Category = ClutterCategory.DevArtifact, SourceId = "known-junk",
            IsDirectory = true, SizeBytes = 100, Band = SafetyBand.VerySafe, Score = 90, RecommendedForSelection = true,
        };
        var index = DiskMapSafety.Index(new[] { rated });
        var photos = root.Children.Single(c => c.Name == "photos");
        var proj = root.Children.Single(c => c.Name == "proj").Children.Single();

        var unratedItem = DiskMapSafety.ToCleanItem(photos, index);
        var ratedItem = DiskMapSafety.ToCleanItem(proj, index);

        Assert.Equal(SafetyBand.Risky, unratedItem.Band);
        Assert.False(unratedItem.RecommendedForSelection);
        Assert.Same(rated, ratedItem);
        Assert.True(ConfirmationSummaryBuilder.Build(new[] { unratedItem }).ContainsCautionOrRisky);
        Assert.False(ConfirmationSummaryBuilder.Build(new[] { ratedItem }).ContainsCautionOrRisky);
    }

    [Fact]
    public void Synthetic_buckets_are_never_matched_or_cleaned()
    {
        using var tree = new TempTree();
        for (var i = 0; i < 5; i++)
        {
            tree.File($"d/f{i}.bin", 10 + i);
        }
        var root = DiskScanner.Scan(tree.Root, filesKeptPerFolder: 2);
        var bucket = root.Children.Single().Children.Single(c => c.IsSynthetic);
        var index = DiskMapSafety.Index(new[] { new ClutterItem { Path = bucket.Path, Category = ClutterCategory.BigFile, SourceId = "x" } });

        Assert.Null(DiskMapSafety.Match(bucket, index));
    }
}
