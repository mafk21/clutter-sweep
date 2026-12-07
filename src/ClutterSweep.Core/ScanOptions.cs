namespace ClutterSweep.Core;

/// <summary>Tunable inputs for a scan. Defaults aim at a normal user profile.</summary>
public sealed class ScanOptions
{
    public string DownloadsPath { get; init; } = KnownFolders.Downloads();
    public string DesktopPath { get; init; } = KnownFolders.Desktop();

    /// <summary>Roots the whole-drive style factories (big files, old files, empty folders) walk.</summary>
    public IReadOnlyList<string> ScanRoots { get; init; } = KnownFolders.DefaultScanRoots();

    public long BigFileThresholdBytes { get; init; } = 500L * 1024 * 1024; // 500 MB
    public int OldFileAgeDays { get; init; } = 365;
    public int MaxItemsPerFactory { get; init; } = 100_000;
}
