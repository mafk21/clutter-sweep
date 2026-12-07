using System.Reflection;
using TrashPanda.Core;
using TrashPanda.Core.KnownJunk;
using TrashPanda.Core.Localization;
using TrashPanda.Core.Models;
using TrashPanda.Core.Scoring;
using Xunit;

namespace TrashPanda.Tests;

public class ArabicCoverageTests
{
    private static Dictionary<string, string> Table(string name) =>
        (Dictionary<string, string>)typeof(Localizer).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    [Fact]
    public void Every_english_ui_key_has_an_arabic_twin()
    {
        var en = Table("En");
        var ar = Table("Ar");
        var missing = en.Keys.Where(k => !ar.ContainsKey(k)).ToList();
        Assert.True(missing.Count == 0, "Missing Arabic: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_reason_the_scorer_can_give_has_an_arabic_translation()
    {
        var reasons = new HashSet<string>();
        var options = new ScanOptions();
        foreach (var category in Enum.GetValues<ClutterCategory>())
        {
            foreach (var name in new[] { "a.txt", "a.tmp", "a.pdf", "setup.exe" })
            {
                foreach (var age in new[] { 1, 200, 2000 })
                {
                    foreach (var known in new string?[] { null, "node-modules" })
                    {
                        var item = new ClutterItem
                        {
                            Path = "/x/" + name, Category = category, SourceId = "t",
                            LastModified = DateTimeOffset.UtcNow.AddDays(-age), KnownJunkId = known,
                            ProjectLastActive = known is null ? null : DateTimeOffset.UtcNow.AddDays(-1),
                        };
                        SafeToDeleteScorer.Score(item, options);
                        foreach (var r in item.Reasons)
                        {
                            reasons.Add(r);
                        }
                    }
                }
            }
        }
        reasons.Add("Also flagged as: " + ClutterCategory.BigFile);
        reasons.Add("Exact duplicate of /x/y");
        reasons.Add("Looks nearly identical to /x/y");
        reasons.Add("No installed app matches this folder; likely left behind by an uninstall");
        reasons.Add("Picked by you from the disk map, not rated by the scan");

        Assert.True(reasons.Count > 15);
        foreach (var reason in reasons)
        {
            var arabic = ReasonLocalizer.Translate(reason, "ar");
            Assert.NotEqual(reason, arabic);
            Assert.Equal(reason, ReasonLocalizer.Translate(reason, "en"));
        }
    }

    [Fact]
    public void Band_and_source_names_translate()
    {
        Localizer.SetLanguage("ar");
        try
        {
            Assert.Equal("آمن جداً", Localizer.Band("VerySafe"));
            Assert.Equal("مخلفات معروفة", Localizer.Source("known-junk"));
            Assert.Equal("something-new", Localizer.Source("something-new"));
        }
        finally
        {
            Localizer.SetLanguage("en");
        }
    }
}
