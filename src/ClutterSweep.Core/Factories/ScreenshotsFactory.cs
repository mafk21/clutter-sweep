using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Factories;

/// <summary>
/// The screenshot pile: files that look like screenshots by name or by living in a
/// Screenshots folder. Screen recordings count too.
/// </summary>
public sealed class ScreenshotsFactory : IClutterFactory
{
    public string Id => "screenshots";
    public string DisplayName => "Screenshots";

    private static readonly HashSet<string> PicExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff",
    };

    private static readonly HashSet<string> RecordingExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".webm", ".mkv", ".gif",
    };

    public Task<IReadOnlyList<ClutterItem>> ScanAsync(ScanOptions options, CancellationToken cancellationToken = default)
    {
        var items = new List<ClutterItem>();
        foreach (var root in options.ScanRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var file in FileWalker.EnumerateFilesSafe(root, recursive: true, cancellationToken))
            {
                if (items.Count >= options.MaxItemsPerFactory)
                {
                    break;
                }
                if (!LooksLikeScreenshot(file))
                {
                    continue;
                }
                items.Add(FileWalker.ToItem(file, ClutterCategory.ScreenshotPile, Id));
            }
        }
        return Task.FromResult<IReadOnlyList<ClutterItem>>(items);
    }

    internal static bool LooksLikeScreenshot(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);

        var inScreenshotsFolder = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(part => part.Equals("Screenshots", StringComparison.OrdinalIgnoreCase)
                      || part.Equals("ScreenShots", StringComparison.OrdinalIgnoreCase)
                      || part.Equals("Captures", StringComparison.OrdinalIgnoreCase));

        if (name.StartsWith("screenshot", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("screen shot", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("screen recording", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("capture", StringComparison.OrdinalIgnoreCase))
        {
            return PicExtensions.Contains(ext) || RecordingExtensions.Contains(ext);
        }

        return inScreenshotsFolder && PicExtensions.Contains(ext);
    }
}
