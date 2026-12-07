namespace ClutterSweep.Core;

/// <summary>Best-effort resolution of the user's well-known folders, cross-platform.</summary>
public static class KnownFolders
{
    public static string UserProfile() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string Downloads()
    {
        var candidate = Path.Combine(UserProfile(), "Downloads");
        return Directory.Exists(candidate) ? candidate : UserProfile();
    }

    public static string Desktop()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        if (!string.IsNullOrWhiteSpace(desktop) && Directory.Exists(desktop))
        {
            return desktop;
        }
        var candidate = Path.Combine(UserProfile(), "Desktop");
        return Directory.Exists(candidate) ? candidate : UserProfile();
    }

    public static string Documents() => ExistingSubfolderOrProfile("Documents");
    public static string Pictures() => ExistingSubfolderOrProfile("Pictures");
    public static string Videos() => ExistingSubfolderOrProfile("Videos");
    public static string Music() => ExistingSubfolderOrProfile("Music");

    /// <summary>Default roots for the roaming factories: the media/document folders a home user actually fills up.</summary>
    public static IReadOnlyList<string> DefaultScanRoots() => new[]
    {
        Downloads(), Desktop(), Documents(), Pictures(), Videos(), Music(),
    }
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

    private static string ExistingSubfolderOrProfile(string name)
    {
        var candidate = Path.Combine(UserProfile(), name);
        return Directory.Exists(candidate) ? candidate : UserProfile();
    }
}
