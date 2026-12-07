using ClutterSweep.Core.Models;

namespace ClutterSweep.Core.Batch;

/// <summary>
/// Runs one confirmed batch: staging moves or permanent deletes, item by item,
/// with per-item results, honest failure reporting, progress and cancellation.
/// Runs at most one operation at a time, BCU-style collision prevention.
/// </summary>
public sealed class BatchExecutor
{
    public async Task<BatchReport> ExecuteAsync(
        BatchRequest request,
        IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var report = new BatchReport { Mode = request.Mode, BatchId = Guid.NewGuid() };
        var staging = request.Mode == CleanMode.Staging
            ? new StagingManager(request.StagingRoot ?? StagingManager.DefaultRoot())
            : null;

        var total = request.Items.Count;
        for (var i = 0; i < total; i++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                report.Cancelled = true;
                break;
            }

            var item = request.Items[i];
            progress?.Report(new BatchProgress(i, total, item.Path));
            report.Results.Add(await ProcessItem(item, request.Mode, staging, report.BatchId, request.StagingRoot).ConfigureAwait(false));
        }

        progress?.Report(new BatchProgress(report.Results.Count, total, string.Empty));
        return report;
    }

    private static Task<BatchItemResult> ProcessItem(ClutterItem item, CleanMode mode, StagingManager? staging, Guid batchId, string? stagingRoot)
    {
        // The guard runs per item, every time, no exceptions. Better a confused refusal than a deleted Windows folder.
        if (PathGuard.RefusalReason(item.Path, stagingRoot) is { } refusal)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = refusal });
        }

        try
        {
            if (mode == CleanMode.Permanent)
            {
                // File.Delete quietly succeeds on missing files; a cleaner must call that "already gone", not success.
                var exists = item.IsDirectory ? Directory.Exists(item.Path) : File.Exists(item.Path);
                if (!exists)
                {
                    return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = "Already gone" });
                }
                if (item.IsDirectory)
                {
                    Directory.Delete(item.Path, recursive: true);
                }
                else
                {
                    File.Delete(item.Path);
                }
                return Task.FromResult(new BatchItemResult { Item = item, Succeeded = true, ResultPath = item.Path });
            }

            var stagedPath = staging!.Stage(batchId, item.Path, item.IsDirectory);
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = true, ResultPath = stagedPath });
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = "Already gone" });
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = "Already gone" });
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = "Access denied" });
        }
        catch (IOException ex)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = $"In use or locked ({ex.GetType().Name})" });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new BatchItemResult { Item = item, Succeeded = false, Error = ex.Message });
        }
    }
}
