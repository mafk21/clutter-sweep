using ClutterSweep.Core;
using ClutterSweep.Core.Factories;
using ClutterSweep.Core.Models;
using Xunit;

namespace ClutterSweep.Tests;

public class LeftoversTests
{
    [Fact]
    public async Task Folder_with_no_matching_installed_app_is_flagged()
    {
        using var tree = new TempTree();
        var orphan = tree.Dir("appdata", "DeadApp");
        tree.Dir("appdata", "LiveApp");
        var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "LiveApp Pro" };

        var factory = new LeftoversFactory(
            installedAppsProvider: () => installed,
            leftoverRootsProvider: () => new[] { tree.Dir("appdata") });

        var items = await factory.ScanAsync(new ScanOptions());

        Assert.Single(items);
        Assert.Equal(orphan, items[0].Path);
        Assert.Equal(ClutterCategory.UninstallLeftover, items[0].Category);
        Assert.True(items[0].IsDirectory);
    }

    [Fact]
    public async Task Empty_installed_app_list_flags_nothing()
    {
        using var tree = new TempTree();
        tree.Dir("appdata", "SomeFolder");

        var factory = new LeftoversFactory(
            installedAppsProvider: () => new HashSet<string>(),
            leftoverRootsProvider: () => new[] { tree.Dir("appdata") });

        Assert.Empty(await factory.ScanAsync(new ScanOptions()));
    }

    [Fact]
    public async Task Well_known_system_folders_are_never_flagged()
    {
        using var tree = new TempTree();
        tree.Dir("appdata", "Microsoft");
        tree.Dir("appdata", "Packages");

        var factory = new LeftoversFactory(
            installedAppsProvider: () => new HashSet<string> { "Some App" },
            leftoverRootsProvider: () => new[] { tree.Dir("appdata") });

        Assert.Empty(await factory.ScanAsync(new ScanOptions()));
    }

    [Theory]
    [InlineData("Mozilla", new[] { "Mozilla Firefox" }, true)]
    [InlineData("Mozilla Firefox", new[] { "Firefox" }, true)]
    [InlineData("Signal", new[] { "Signal" }, true)]
    [InlineData("DeadApp", new[] { "LiveApp Pro" }, false)]
    [InlineData("Spotify", new[] { "Spotify AB" }, true)]
    [InlineData("...", new[] { "Anything" }, true)] // unmatchable means unknown, unknown means keep
    public void Name_matching_is_token_based_and_conservative(string folder, string[] apps, bool expectedMatch)
    {
        Assert.Equal(expectedMatch, LeftoversFactory.MatchesAnyInstalledApp(
            folder, new HashSet<string>(apps, StringComparer.OrdinalIgnoreCase)));
    }

    [Fact]
    public void On_non_windows_the_registry_provider_returns_empty()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // Linux-only assertion
        }
        Assert.Empty(InstalledApps.FromRegistry());
    }
}
