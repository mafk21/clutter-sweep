using TrashPanda.Core.Models;

namespace TrashPanda.Core.Scoring;

/// <summary>
/// Deterministic, rule-based safe-to-delete scoring. Every point added or removed is recorded
/// as a plain-language reason, because the confirmation popup must be able to explain itself.
/// This is our version of BCU's junk confidence rating: transparent, no AI, no guessing.
/// </summary>
public static class SafeToDeleteScorer
{
    public const int VerySafeThreshold = 80;
    public const int SafeThreshold = 60;
    public const int CautionThreshold = 40;

    private static readonly HashSet<string> TempJunkExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".tmp", ".temp", ".log", ".cache", ".chk", ".dmp", ".part", ".crdownload", ".download", ".partial", ".old", ".bak",
    };

    private static readonly HashSet<string> InstallerExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".msix", ".dmg", ".pkg", ".deb", ".rpm", ".apk",
    };

    private static readonly HashSet<string> PersonalContentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".pdf", ".odt",
        ".jpg", ".jpeg", ".png", ".heic", ".gif", ".raw", ".psd", ".ai",
        ".mp4", ".mov", ".avi", ".mkv", ".mp3", ".wav", ".flac",
    };

    public static void Score(ClutterItem item, ScanOptions? options = null)
    {
        var score = 50; // neutral start: evidence moves it both ways
        var reasons = item.Reasons;
        reasons.Clear();

        void Add(int points, string reason)
        {
            score += points;
            reasons.Add(reason);
        }

        switch (item.Category)
        {
            case ClutterCategory.EmptyFolder:
                Add(+45, "Empty folder, holds no files");
                break;
            case ClutterCategory.DownloadBuildup:
                Add(+20, "Sits in the Downloads folder");
                break;
            case ClutterCategory.OldFile:
                Add(+10, "Has not been modified in a long time");
                break;
            case ClutterCategory.DesktopClutter:
                Add(+5, "Sits on the Desktop");
                break;
            case ClutterCategory.BigFile:
                Add(+5, "Only large, size alone is not junk");
                break;
            case ClutterCategory.DuplicateFile:
                Add(+30, "Another exact copy of this file exists");
                break;
            case ClutterCategory.SimilarPic:
                Add(+20, "A near-identical picture exists");
                break;
            case ClutterCategory.ScreenshotPile:
                Add(+10, "Screenshot or screen recording");
                break;
            case ClutterCategory.CacheOrLog:
                Add(+30, "App cache, log or system thumbnail file, apps rebuild it on their own");
                break;
            case ClutterCategory.TrashContents:
                Add(+35, "Already in the Trash, you deleted it once");
                break;
            case ClutterCategory.DevArtifact:
                Add(+15, "Rebuildable project folder");
                break;
            case ClutterCategory.UninstallLeftover:
                Add(+20, "Folder left behind by an uninstalled app");
                break;
        }

        var extension = Path.GetExtension(item.Path);
        if (TempJunkExtensions.Contains(extension))
        {
            Add(+20, "Temporary or partial-download file type");
        }
        if (InstallerExtensions.Contains(extension) && item.Category == ClutterCategory.DownloadBuildup)
        {
            Add(+10, "Installer in Downloads, can be re-downloaded if ever needed");
        }
        if (PersonalContentExtensions.Contains(extension))
        {
            Add(-15, "Personal content type, review before deleting");
        }

        var ageThreshold = options?.OldFileAgeDays ?? 365;
        // Modified time only. Last-access time is unreliable: Linux (relatime) and macOS update it on any read,
        // including our own scan, and Windows often has it switched off, so it would call old files "recently used".
        var reference = item.LastModified;
        if (reference is { } lastUsed)
        {
            var ageDays = (DateTimeOffset.UtcNow - lastUsed).TotalDays;
            if (ageDays < 30)
            {
                Add(-25, "Used in the last 30 days");
            }
            else if (ageDays > ageThreshold * 2)
            {
                Add(+10, "Untouched for a very long time");
            }
        }

        var known = KnownJunk.KnownJunkCatalog.Find(item.KnownJunkId);
        if (known is not null)
        {
            Add(known.ScoreBonus, "Recognised: " + known.TitleEn + ", rebuilt or re-downloaded by the tool itself");
        }
        score = Math.Clamp(score, 0, 100);
        if (known is not null && item.ProjectLastActive is { } active && (DateTimeOffset.UtcNow - active).TotalDays < 14)
        {
            // An active project's folders are never pre-selected, whatever else says.
            reasons.Add("Project changed in the last 14 days, close it out first");
            score = Math.Min(score, CautionThreshold + 15);
        }

        if (item.CloudProvider is { } provider)
        {
            // Deleting inside a synced folder usually deletes it on every device. Flag it, cap it at Caution, never pre-select.
            reasons.Add($"Synced cloud folder ({provider}): deleting here may remove it from your other devices too");
            score = Math.Min(score, CautionThreshold + 15);
        }

        item.Score = Math.Clamp(score, 0, 100);
        item.Band = item.Score switch
        {
            >= VerySafeThreshold => SafetyBand.VerySafe,
            >= SafeThreshold => SafetyBand.Safe,
            >= CautionThreshold => SafetyBand.Caution,
            _ => SafetyBand.Risky,
        };
        item.RecommendedForSelection = item.Band is SafetyBand.VerySafe or SafetyBand.Safe;
    }
}
