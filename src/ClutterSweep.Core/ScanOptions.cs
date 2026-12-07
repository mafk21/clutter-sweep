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

    /// <summary>Files smaller than this are not worth hashing for duplicate detection.</summary>
    public long DuplicateMinFileBytes { get; init; } = 4096;

    /// <summary>Max Hamming distance between two 64-bit perceptual hashes to count pics as similar.</summary>
    public int SimilarPicMaxHammingDistance { get; init; } = 5;

    /// <summary>Safety valve: perceptual hashing is the expensive scan, cap the pictures it touches.</summary>
    public int MaxPicturesPerScan { get; init; } = 5000;
}
