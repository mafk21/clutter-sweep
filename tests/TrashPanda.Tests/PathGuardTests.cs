using TrashPanda.Core.Batch;
using Xunit;

namespace TrashPanda.Tests;

public class PathGuardTests
{
    [Fact]
    public void Refuses_profile_root_and_filesystem_root_on_every_os()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.NotNull(PathGuard.RefusalReason(home));
        Assert.NotNull(PathGuard.RefusalReason(Path.GetPathRoot(home)!));
    }

    [Fact]
    public void Refuses_the_staging_folder_and_allows_a_normal_download()
    {
        using var tree = new TempTree();
        var staging = tree.Dir("staging");
        var file = tree.File("Downloads/junk.tmp", sizeBytes: 10);
        Assert.NotNull(PathGuard.RefusalReason(staging, staging));
        Assert.NotNull(PathGuard.RefusalReason(Path.Combine(staging, "x"), staging));
        Assert.Null(PathGuard.RefusalReason(file, staging));
    }

    [Fact]
    public void Refuses_system_folders_on_unix()
    {
        if (OperatingSystem.IsWindows()) return;
        foreach (var p in OperatingSystem.IsMacOS() ? new[] { "/etc", "/etc/hosts", "/usr/bin", "/Users", "/" } : new[] { "/etc", "/etc/hosts", "/usr/bin", "/var/log", "/home", "/" })
        {
            Assert.NotNull(PathGuard.RefusalReason(p));
        }
    }
}
