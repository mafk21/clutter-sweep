using ClutterSweep.Core;
using ClutterSweep.Core.Models;
using Xunit;

namespace ClutterSweep.Tests;

public class AggregatorTests
{
    private sealed class StubFactory(string id, params ClutterItem[] items) : IClutterFactory
    {
        public string Id => id;
        public string DisplayName => id;
        public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    private sealed class ThrowingFactory : IClutterFactory
    {
        public string Id => "broken";
        public string DisplayName => "broken";
        public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken ct = default)
            => throw new InvalidOperationException("boom");
    }

    private static ClutterItem Item(string path, ClutterCategory category, string source) => new()
    {
        Path = path,
        Category = category,
        SourceId = source,
    };

    [Fact]
    public async Task Same_path_from_two_factories_merges_into_one_master_row()
    {
        var aggregator = new ClutterAggregator(new IClutterFactory[]
        {
            new StubFactory("a", Item("/x/file.bin", ClutterCategory.DownloadBuildup, "a")),
            new StubFactory("b", Item("/x/file.bin", ClutterCategory.BigFile, "b")),
        });

        var items = await aggregator.ScanAsync(new ScanOptions());

        Assert.Single(items);
        Assert.Contains(ClutterCategory.BigFile, items[0].AlsoFlaggedAs);
        Assert.Contains(items[0].Reasons, r => r.Contains("Also flagged"));
    }

    [Fact]
    public async Task A_throwing_factory_does_not_sink_the_scan()
    {
        var aggregator = new ClutterAggregator(new IClutterFactory[]
        {
            new ThrowingFactory(),
            new StubFactory("ok", Item("/x/file.bin", ClutterCategory.DownloadBuildup, "ok")),
        });

        var items = await aggregator.ScanAsync(new ScanOptions());
        Assert.Single(items);
    }

    [Fact]
    public async Task Results_come_back_sorted_by_score_descending()
    {
        var aggregator = new ClutterAggregator(new IClutterFactory[]
        {
            new StubFactory("a",
                Item("/x/recent-doc.docx", ClutterCategory.DesktopClutter, "a"),
                Item("/x/empty", ClutterCategory.EmptyFolder, "a")),
        });

        var items = await aggregator.ScanAsync(new ScanOptions());

        Assert.Equal(2, items.Count);
        Assert.True(items[0].Score >= items[1].Score);
        Assert.EndsWith("empty", items[0].Path); // empty folder scores highest
    }
}
