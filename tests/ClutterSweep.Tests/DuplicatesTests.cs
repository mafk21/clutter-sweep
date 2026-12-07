using ClutterSweep.Core;
using ClutterSweep.Core.Factories;
using ClutterSweep.Core.Models;
using SkiaSharp;
using Xunit;

namespace ClutterSweep.Tests;

public class DuplicatesTests
{
    private static ScanOptions OptionsFor(TempTree tree) => new()
    {
        ScanRoots = new[] { tree.Root },
        DownloadsPath = tree.Dir("Downloads"),
        DesktopPath = tree.Dir("Desktop"),
        DuplicateMinFileBytes = 4,
    };

    [Fact]
    public async Task Exact_duplicates_are_flagged_except_the_best_copy()
    {
        using var tree = new TempTree();
        var bytes = Enumerable.Range(0, 5000).Select(i => (byte)(i % 251)).ToArray();
        var curated = Path.Combine(tree.Dir("Documents", "keep"), "report.bin");
        var shed = Path.Combine(tree.Dir("Downloads"), "report.bin");
        await File.WriteAllBytesAsync(curated, bytes);
        await File.WriteAllBytesAsync(shed, bytes);

        var items = await new DuplicatesFactory().ScanAsync(OptionsFor(tree));

        Assert.Single(items);
        Assert.Equal(shed, items[0].Path); // the Downloads copy is flagged, the curated copy is kept
        Assert.Equal(ClutterCategory.DuplicateFile, items[0].Category);
        Assert.Contains(items[0].Reasons, r => r.Contains(curated));
    }

    [Fact]
    public async Task Different_content_same_size_is_not_a_duplicate()
    {
        using var tree = new TempTree();
        await File.WriteAllBytesAsync(Path.Combine(tree.Root, "a.bin"), Enumerable.Repeat((byte)1, 5000).ToArray());
        await File.WriteAllBytesAsync(Path.Combine(tree.Root, "b.bin"), Enumerable.Repeat((byte)2, 5000).ToArray());

        Assert.Empty(await new DuplicatesFactory().ScanAsync(OptionsFor(tree)));
    }

    [Fact]
    public async Task Unique_files_are_not_flagged()
    {
        using var tree = new TempTree();
        tree.File("only.txt", sizeBytes: 9000);

        Assert.Empty(await new DuplicatesFactory().ScanAsync(OptionsFor(tree)));
    }
}

public class SimilarPicsTests
{
    private static async Task MakePic(string path, byte baseShade, int size = 64)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new SKBitmap(size, size);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var shade = (byte)(baseShade + (x > y ? 30 : 0));
                bitmap.SetPixel(x, y, new SKColor(shade, shade, shade));
            }
        }
        await using var stream = File.Create(path);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        data.SaveTo(stream);
    }

    [Fact]
    public async Task Nearly_identical_pics_group_together_with_one_keeper()
    {
        using var tree = new TempTree();
        var big = Path.Combine(tree.Dir("pics"), "shot-big.png");
        var small = Path.Combine(tree.Dir("pics"), "shot-small.png");
        await MakePic(big, 100, size: 128);
        await MakePic(small, 101, size: 64); // one shade off, half the resolution

        var options = new ScanOptions { ScanRoots = new[] { tree.Root } };
        var items = await new SimilarPicsFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.Equal(small, items[0].Path); // higher resolution copy survives
        Assert.Equal(ClutterCategory.SimilarPic, items[0].Category);
    }

    [Fact]
    public async Task Clearly_different_pics_are_not_flagged()
    {
        using var tree = new TempTree();
        await MakePic(Path.Combine(tree.Root, "a.png"), 20);
        // a genuinely different pattern
        var other = Path.Combine(tree.Root, "b.png");
        using (var bitmap = new SKBitmap(64, 64))
        {
            for (var y = 0; y < 64; y++)
            {
                for (var x = 0; x < 64; x++)
                {
                    var shade = (byte)((x * y) % 256);
                    bitmap.SetPixel(x, y, new SKColor(shade, shade, shade));
                }
            }
            await using var stream = File.Create(other);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            data.SaveTo(stream);
        }

        var options = new ScanOptions { ScanRoots = new[] { tree.Root } };
        Assert.Empty(await new SimilarPicsFactory().ScanAsync(options));
    }

    [Fact]
    public void Hamming_distance_counts_bits()
    {
        Assert.Equal(0, SimilarPicsFactory.Hamming(0, 0));
        Assert.Equal(1, SimilarPicsFactory.Hamming(0b1000, 0));
        Assert.Equal(64, SimilarPicsFactory.Hamming(ulong.MaxValue, 0));
    }
}

public class ScreenshotsTests
{
    [Theory]
    [InlineData("/x/Downloads/Screenshot 2026-01-01.png", true)]
    [InlineData("/x/Pics/screen recording 2026.mp4", true)]
    [InlineData("/x/Pictures/Screenshots/any-name.png", true)]
    [InlineData("/x/Documents/report.pdf", false)]
    [InlineData("/x/Pictures/holiday.png", false)]
    public void Screenshot_detection_matches_names_and_folders(string path, bool expected)
    {
        Assert.Equal(expected, ScreenshotsFactory.LooksLikeScreenshot(path));
    }

    [Fact]
    public async Task Screenshot_factory_collects_the_pile()
    {
        using var tree = new TempTree();
        tree.File("Downloads/Screenshot 2026-11-30 144521.png");
        tree.File("Downloads/normal-photo.png");

        var options = new ScanOptions { ScanRoots = new[] { tree.Root } };
        var items = await new ScreenshotsFactory().ScanAsync(options);

        Assert.Single(items);
        Assert.Equal(ClutterCategory.ScreenshotPile, items[0].Category);
    }
}
