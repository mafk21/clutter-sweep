using ClutterSweep.Core.Batch;
using ClutterSweep.Core.Models;
using Xunit;

namespace ClutterSweep.Tests;

public class BatchTests
{
    private static ClutterItem Item(string path, bool isDir = false, long size = 10) => new()
    {
        Path = path,
        Category = ClutterCategory.DownloadBuildup,
        SourceId = "test",
        IsDirectory = isDir,
        SizeBytes = size,
    };

    [Fact]
    public async Task Staging_mode_moves_files_and_writes_undo_manifest()
    {
        using var tree = new TempTree();
        var file = tree.File("Downloads/junk.tmp", sizeBytes: 100);
        var staging = tree.Dir("staging");

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(file, size: 100) },
            Mode = CleanMode.Staging,
            StagingRoot = staging,
        });

        Assert.Equal(1, report.SucceededCount);
        Assert.False(File.Exists(file));
        var staged = new StagingManager(staging).ListStaged();
        Assert.Single(staged);
        Assert.Equal(file, staged[0].OriginalPath);
        Assert.True(File.Exists(staged[0].StagedPath));
    }

    [Fact]
    public async Task Staged_item_restores_to_exact_original_location()
    {
        using var tree = new TempTree();
        var file = tree.File("Downloads/keep.me");
        var staging = tree.Dir("staging");
        var manager = new StagingManager(staging);

        await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(file) },
            Mode = CleanMode.Staging,
            StagingRoot = staging,
        });
        var staged = manager.ListStaged().Single();

        Assert.True(manager.Restore(staged.StagedPath, staged.OriginalPath, out var error), error);
        Assert.True(File.Exists(file));
        Assert.Empty(manager.ListStaged());
    }

    [Fact]
    public async Task Restore_refuses_when_original_spot_is_occupied()
    {
        using var tree = new TempTree();
        var file = tree.File("Downloads/a.tmp");
        var staging = tree.Dir("staging");
        var manager = new StagingManager(staging);

        await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(file) },
            Mode = CleanMode.Staging,
            StagingRoot = staging,
        });
        var staged = manager.ListStaged().Single();
        File.WriteAllText(file, "new file same name");

        Assert.False(manager.Restore(staged.StagedPath, staged.OriginalPath, out _));
        Assert.True(File.Exists(staged.StagedPath)); // staged copy untouched
    }

    [Fact]
    public async Task Permanent_mode_deletes_for_real()
    {
        using var tree = new TempTree();
        var file = tree.File("Downloads/gone.tmp");
        var dir = tree.Dir("Downloads/oldfolder");

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(file), Item(dir, isDir: true) },
            Mode = CleanMode.Permanent,
        });

        Assert.Equal(2, report.SucceededCount);
        Assert.False(File.Exists(file));
        Assert.False(Directory.Exists(dir));
    }

    [Fact]
    public async Task Guard_refuses_system_paths_and_staging_itself()
    {
        using var tree = new TempTree();
        var staging = tree.Dir("staging");
        var insideStaging = tree.File("staging/already-staged.tmp");

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[]
            {
                Item(Path.GetPathRoot(Environment.CurrentDirectory)!),
                Item(insideStaging),
                Item(OperatingSystem.IsWindows() ? Environment.GetFolderPath(Environment.SpecialFolder.Windows) : "/etc/hostname"),
            },
            Mode = CleanMode.Permanent,
            StagingRoot = staging,
        });

        Assert.Equal(0, report.SucceededCount);
        Assert.Equal(3, report.FailedCount);
        Assert.True(File.Exists(insideStaging));
        Assert.All(report.Results, r => Assert.NotNull(r.Error));
    }

    [Fact]
    public async Task Missing_files_fail_honestly_without_stopping_the_batch()
    {
        using var tree = new TempTree();
        var real = tree.File("Downloads/real.tmp");
        var ghost = Path.Combine(tree.Root, "Downloads", "ghost.tmp");

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(ghost), Item(real) },
            Mode = CleanMode.Permanent,
        });

        Assert.Equal(1, report.SucceededCount);
        Assert.Equal(1, report.FailedCount);
        Assert.False(File.Exists(real));
    }

    [Fact]
    public async Task Cancellation_stops_between_items_and_marks_the_report()
    {
        using var tree = new TempTree();
        var files = Enumerable.Range(0, 10).Select(i => tree.File($"Downloads/f{i}.tmp")).ToArray();
        using var cts = new CancellationTokenSource();
        // Progress<T> posts callbacks asynchronously; cancel synchronously so the test is deterministic.
        var progress = new SyncProgress(cts);

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = files.Select(f => Item(f)).ToArray(),
            Mode = CleanMode.Permanent,
        }, progress, cts.Token);

        Assert.True(report.Cancelled);
        Assert.True(report.SucceededCount < 10);
        Assert.Contains(files, File.Exists); // unprocessed files survive
    }

    [Fact]
    public async Task Two_items_with_same_name_from_different_folders_do_not_collide_in_staging()
    {
        using var tree = new TempTree();
        var a = tree.File("Downloads/x/same.tmp");
        var b = tree.File("Downloads/y/same.tmp");
        var staging = tree.Dir("staging");

        var report = await new BatchExecutor().ExecuteAsync(new BatchRequest
        {
            Items = new[] { Item(a), Item(b) },
            Mode = CleanMode.Staging,
            StagingRoot = staging,
        });

        Assert.Equal(2, report.SucceededCount);
        var staged = new StagingManager(staging).ListStaged();
        Assert.Equal(2, staged.Count);
        Assert.NotEqual(staged[0].StagedPath, staged[1].StagedPath);
    }

    private sealed class SyncProgress(CancellationTokenSource cts) : IProgress<BatchProgress>
    {
        public void Report(BatchProgress value) => cts.Cancel();
    }

    [Fact]
    public void Confirmation_summary_counts_bands_and_flags_items_needing_a_glance()
    {
        var safe = Item("/x/a.tmp");
        safe.Score = 95; safe.Band = SafetyBand.VerySafe;
        var risky = Item("/x/thesis.docx");
        risky.Score = 20; risky.Band = SafetyBand.Risky;

        var summary = ConfirmationSummaryBuilder.Build(new[] { safe, risky });

        Assert.Equal(2, summary.ItemCount);
        Assert.True(summary.ContainsCautionOrRisky);
        Assert.Contains("/x/thesis.docx", summary.CautionOrRiskyPaths);
        Assert.Equal(1, summary.ByBand[SafetyBand.VerySafe]);
    }
}
