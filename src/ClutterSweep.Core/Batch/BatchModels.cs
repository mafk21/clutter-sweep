using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Batch;

/// <summary>What happens to a batch. The user picks per batch, every time, in the confirmation popup.</summary>
public enum CleanMode
{
    /// <summary>Default. Items move to the staging folder with an undo log; nothing is truly gone until staging is emptied.</summary>
    Staging,
    /// <summary>Items are deleted for real. Always one explicit checkbox away, never the default.</summary>
    Permanent,
}

/// <summary>Everything the executor needs. Built only after the user confirms the popup.</summary>
public sealed class BatchRequest
{
    public required IReadOnlyList<ClutterItem> Items { get; init; }
    public required CleanMode Mode { get; init; }
    /// <summary>Staging root. Required for <see cref="CleanMode.Staging"/>.</summary>
    public string? StagingRoot { get; init; }
}

public sealed record BatchItemResult
{
    public required ClutterItem Item { get; init; }
    public required bool Succeeded { get; init; }
    /// <summary>Staged path when staged, original path when deleted, null on failure.</summary>
    public string? ResultPath { get; init; }
    public string? Error { get; init; }
}

public sealed class BatchReport
{
    public required CleanMode Mode { get; init; }
    public required Guid BatchId { get; init; }
    public List<BatchItemResult> Results { get; } = new();
    public bool Cancelled { get; set; }

    public int SucceededCount => Results.Count(r => r.Succeeded);
    public int FailedCount => Results.Count(r => !r.Succeeded);
    public long FreedBytes => Results.Where(r => r.Succeeded).Sum(r => r.Item.SizeBytes);
}

public sealed record BatchProgress(int Completed, int Total, string CurrentPath);
