namespace TrashPanda.Core.Batch;

/// <summary>
/// Hard refusal list. A cleaner must never touch these, no matter what the scan produced
/// or what got selected. Checked per item, before every single operation.
/// </summary>
public static class PathGuard
{
    /// <summary>Returns a refusal reason, or null when the path is fair game.</summary>
    public static string? RefusalReason(string path, string? stagingRoot = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "Empty path";
        }

        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception)
        {
            return "Path cannot be parsed";
        }

        var trimmed = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        // Drive roots (C:\, /, \\server\share)
        var root = Path.GetPathRoot(full);
        if (root is not null && trimmed.Equals(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            return "Refusing to touch a drive root";
        }

        if (OperatingSystem.IsWindows())
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (IsAtOrUnder(trimmed, windows)) return "System folder (Windows)";
            if (IsAtOrUnder(trimmed, programFiles)) return "Program Files is app territory, not clutter";
            if (!string.IsNullOrEmpty(programFilesX86) && IsAtOrUnder(trimmed, programFilesX86)) return "Program Files is app territory, not clutter";
            if (trimmed.Equals(profile.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)) return "Refusing to touch the profile root itself";
        }
        else
        {
            if (IsAtOrUnder(trimmed, "/etc") || IsAtOrUnder(trimmed, "/usr") || IsAtOrUnder(trimmed, "/bin")
                || IsAtOrUnder(trimmed, "/sbin") || IsAtOrUnder(trimmed, "/var") || IsAtOrUnder(trimmed, "/boot")
                || IsAtOrUnder(trimmed, "/proc") || IsAtOrUnder(trimmed, "/sys"))
            {
                return "System folder";
            }
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(home) && trimmed.Equals(home.TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal))
            {
                return "Refusing to touch the profile root itself";
            }
            if (trimmed.Equals("/home", StringComparison.Ordinal) || trimmed.Equals("/Users", StringComparison.Ordinal))
            {
                return "Refusing to touch the folder that holds user profiles";
            }
        }

        if (stagingRoot is not null)
        {
            string stagingFull;
            try
            {
                stagingFull = Path.GetFullPath(stagingRoot);
            }
            catch (Exception)
            {
                return "Staging root cannot be parsed";
            }
            if (IsAtOrUnder(trimmed, stagingFull.TrimEnd(Path.DirectorySeparatorChar)))
            {
                return "Cannot clean the staging folder itself";
            }
        }

        return null;
    }

    private static bool IsAtOrUnder(string path, string directory)
    {
        if (string.IsNullOrEmpty(directory))
        {
            return false;
        }
        var dir = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return path.Equals(dir, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
