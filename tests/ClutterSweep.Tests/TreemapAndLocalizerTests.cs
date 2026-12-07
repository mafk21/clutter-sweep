using ClutterSweep.Core.Models;
using ClutterSweep.Core.Treemap;
using Xunit;

namespace ClutterSweep.Tests;

public class TreemapTests
{
    private static ClutterItem Item(string name, long size, SafetyBand band = SafetyBand.Safe) => new()
    {
        Path = "/x/" + name,
        Category = ClutterCategory.BigFile,
        SourceId = "test",
        SizeBytes = size,
        Band = band,
    };

    [Fact]
    public void Slices_cover_the_canvas_without_overlap()
    {
        var items = new[] { Item("a", 100), Item("b", 50), Item("c", 25), Item("d", 25) };
        var slices = TreemapBuilder.Build(items, 800, 600);

        Assert.Equal(4, slices.Count);
        var totalArea = slices.Sum(s => s.Width * s.Height);
        Assert.InRange(totalArea, 800.0 * 600 * 0.95, 800.0 * 600 * 1.05);
        Assert.All(slices, s =>
        {
            Assert.True(s.X >= 0 && s.Y >= 0);
            Assert.True(s.X + s.Width <= 800.001);
            Assert.True(s.Y + s.Height <= 600.001);
        });
    }

    [Fact]
    public void Biggest_item_gets_the_biggest_area()
    {
        var items = new[] { Item("huge", 1000), Item("mid", 100), Item("tiny", 10) };
        var slices = TreemapBuilder.Build(items, 900, 600);

        var areas = slices.ToDictionary(s => s.Label, s => s.Width * s.Height);
        Assert.True(areas["huge"] > areas["mid"]);
        Assert.True(areas["mid"] > areas["tiny"]);
    }

    [Fact]
    public void Long_tail_is_lumped_into_everything_else()
    {
        var items = Enumerable.Range(0, 100).Select(i => Item($"f{i}", 100 - i)).ToArray();
        var slices = TreemapBuilder.Build(items, 800, 600, maxSlices: 10);

        Assert.Equal(10, slices.Count);
        Assert.Contains(slices, s => s.Label == TreemapBuilder.OtherLabel);
    }

    [Fact]
    public void Empty_input_and_zero_canvas_are_safe()
    {
        Assert.Empty(TreemapBuilder.Build(Array.Empty<ClutterItem>(), 800, 600));
        Assert.Empty(TreemapBuilder.Build(new[] { Item("a", 10) }, 0, 0));
        Assert.Empty(TreemapBuilder.Build(new[] { Item("zero", 0) }, 800, 600));
    }
}

public class LocalizerTests
{
    [Fact]
    public void Arabic_strings_exist_for_every_english_key()
    {
        ClutterSweep.Core.Localization.Localizer.SetLanguage("en");
        // reflect over the tables via known keys
        var keys = new[]
        {
            "app.title", "scan", "clean", "staging", "treemap", "source", "safety",
            "language", "press.scan", "confirm.title", "confirm.question",
            "staging.option", "permanent.option",
        };
        foreach (var key in keys)
        {
            Assert.NotEqual(key, ClutterSweep.Core.Localization.Localizer.T(key)); // english resolves
        }
        ClutterSweep.Core.Localization.Localizer.SetLanguage("ar");
        foreach (var key in keys)
        {
            Assert.NotEqual(key, ClutterSweep.Core.Localization.Localizer.T(key)); // arabic resolves
        }
        ClutterSweep.Core.Localization.Localizer.SetLanguage("en");
    }

    [Fact]
    public void Unknown_key_falls_back_to_the_key_itself()
    {
        Assert.Equal("no.such.key", ClutterSweep.Core.Localization.Localizer.T("no.such.key"));
    }
}
