namespace TrashPanda.Core.Models;

/// <summary>What kind of clutter an item is. One item can be flagged by several sources; <see cref="ClutterItem.AlsoFlaggedAs"/> carries the rest.</summary>
public enum ClutterCategory
{
    DownloadBuildup,
    DesktopClutter,
    BigFile,
    OldFile,
    EmptyFolder,
    DuplicateFile,
    SimilarPic,
    ScreenshotPile,
    UninstallLeftover,
    CacheOrLog,
    TrashContents,
    /// <summary>Rebuildable project folders: node_modules, build output, package caches.</summary>
    DevArtifact,
}

/// <summary>Safety band derived from the safe-to-delete score. Mirrors BCU's leftover confidence idea.</summary>
public enum SafetyBand
{
    /// <summary>Score 80-100. Junk by almost any definition (temp files, empty folders, partial downloads).</summary>
    VerySafe,
    /// <summary>Score 60-79. Very likely fine to remove (old installers, long-untouched downloads).</summary>
    Safe,
    /// <summary>Score 40-59. Needs a human glance.</summary>
    Caution,
    /// <summary>Score 0-39. Personal or recently used content. Never auto-selected.</summary>
    Risky,
}

/// <summary>One row of the master list: a file or folder plus its score and the human-readable reasons behind it.</summary>
public sealed record ClutterItem
{
    public required string Path { get; init; }
    public required ClutterCategory Category { get; init; }
    /// <summary>Id of the factory that found this item.</summary>
    public required string SourceId { get; init; }
    public bool IsDirectory { get; init; }
    public long SizeBytes { get; init; }
    public DateTimeOffset? LastModified { get; init; }
    public DateTimeOffset? LastAccessed { get; init; }

    /// <summary>Id of the known-junk catalog entry this path matches, or null for unrecognised items.</summary>
    public string? KnownJunkId { get; set; }

    /// <summary>Name of the cloud service that syncs this path (OneDrive, Dropbox...), or null. Set by the scan before scoring.</summary>
    public string? CloudProvider { get; set; }

    /// <summary>For project artifacts: when the owning project folder last changed. A recent date keeps the row out of pre-selection.</summary>
    public DateTimeOffset? ProjectLastActive { get; set; }

    /// <summary>Other categories other factories flagged the same path with.</summary>
    public List<ClutterCategory> AlsoFlaggedAs { get; } = new();

    /// <summary>Safe-to-delete score, 0 (never touch) to 100 (pure junk). Set by the scorer.</summary>
    public int Score { get; set; }
    public SafetyBand Band { get; set; } = SafetyBand.Caution;

    /// <summary>Plain-language reasons that produced the score, shown in the UI popup.</summary>
    public List<string> Reasons { get; } = new();

    /// <summary>True only when the band is VerySafe or Safe. Risky and Caution items are never pre-selected.</summary>
    public bool RecommendedForSelection { get; set; }
}
