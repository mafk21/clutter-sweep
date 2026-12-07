namespace TrashPanda.Core.DiskMap;

/// <summary>
/// Walks a folder and builds the size tree behind the disk map. Read-only: it never opens a file, never
/// follows links or junctions, and skips whatever it is not allowed to read. Memory is bounded: each folder
/// keeps its biggest files as nodes and lumps the rest into one "smaller files" bucket.
/// </summary>
public static class DiskScanner
{
    public const int DefaultFilesKeptPerFolder = 40;
    public const int MaxDepthWithNodes = 40;
    public const int DefaultMaxNodes = 300_000;

    public static DiskNode Scan(string root, IProgress<long>? progress = null, CancellationToken cancellationToken = default,
        int filesKeptPerFolder = DefaultFilesKeptPerFolder, int maxNodes = DefaultMaxNodes)
    {
        var full = System.IO.Path.GetFullPath(root);
        var state = new State(progress, cancellationToken, filesKeptPerFolder, maxNodes);
        var name = System.IO.Path.GetFileName(full.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
        var node = new DiskNode { Path = full, Name = string.IsNullOrEmpty(name) ? full : name, IsDirectory = true };
        state.Nodes++;
        Fill(node, state, 0);
        return node;
    }

    private sealed class State
    {
        public State(IProgress<long>? progress, CancellationToken ct, int filesKept, int maxNodes)
        {
            Progress = progress;
            Ct = ct;
            FilesKept = filesKept;
            MaxNodes = maxNodes;
        }
        public IProgress<long>? Progress { get; }
        public CancellationToken Ct { get; }
        public int FilesKept { get; }
        public int MaxNodes { get; }
        public int Nodes { get; set; }
        public long FilesSeen { get; set; }
    }

    private static void Fill(DiskNode dir, State state, int depth)
    {
        state.Ct.ThrowIfCancellationRequested();
        DirectoryInfo info;
        List<FileSystemInfo> entries;
        try
        {
            info = new DirectoryInfo(dir.Path);
            entries = info.EnumerateFileSystemInfos().ToList();
        }
        catch (Exception)
        {
            return; // unreadable or vanished: counts as empty
        }

        var files = new List<(string Name, string Path, long Size, DateTimeOffset? Modified)>();
        foreach (var entry in entries)
        {
            if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                continue; // links and junctions are never followed or counted
            }
            if (entry is DirectoryInfo sub)
            {
                var child = new DiskNode { Path = sub.FullName, Name = sub.Name, IsDirectory = true, Parent = dir, LastModified = SafeTime(sub) };
                dir.Children.Add(child);
                state.Nodes++;
                if (depth >= MaxDepthWithNodes || state.Nodes >= state.MaxNodes)
                {
                    SumOnly(child, state);
                }
                else
                {
                    Fill(child, state, depth + 1);
                }
                dir.SizeBytes += child.SizeBytes;
                dir.FileCount += child.FileCount;
            }
            else if (entry is FileInfo file)
            {
                long size;
                try { size = file.Length; } catch (Exception) { continue; }
                files.Add((file.Name, file.FullName, size, SafeTime(file)));
                dir.SizeBytes += size;
                dir.FileCount++;
                state.FilesSeen++;
                if (state.FilesSeen % 2000 == 0)
                {
                    state.Progress?.Report(state.FilesSeen);
                }
            }
        }

        var ordered = files.OrderByDescending(f => f.Size).ToList();
        foreach (var f in ordered.Take(state.FilesKept))
        {
            dir.Children.Add(new DiskNode { Path = f.Path, Name = f.Name, IsDirectory = false, SizeBytes = f.Size, FileCount = 1, Parent = dir, LastModified = f.Modified });
            state.Nodes++;
        }
        if (ordered.Count > state.FilesKept)
        {
            var rest = ordered.Skip(state.FilesKept).ToList();
            dir.Children.Add(new DiskNode
            {
                Path = dir.Path,
                Name = $"({rest.Count} smaller files)",
                IsDirectory = false,
                IsSynthetic = true,
                SizeBytes = rest.Sum(f => f.Size),
                FileCount = rest.Count,
                Parent = dir,
            });
        }
        dir.Children.Sort((a, b) => b.SizeBytes.CompareTo(a.SizeBytes));
    }

    /// <summary>Past the depth or node cap: still count the size so totals stay true, but keep no child nodes.</summary>
    private static void SumOnly(DiskNode dir, State state)
    {
        var pending = new Stack<string>();
        pending.Push(dir.Path);
        while (pending.Count > 0)
        {
            state.Ct.ThrowIfCancellationRequested();
            var current = pending.Pop();
            try
            {
                foreach (var entry in new DirectoryInfo(current).EnumerateFileSystemInfos())
                {
                    if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        continue;
                    }
                    if (entry is DirectoryInfo sub)
                    {
                        pending.Push(sub.FullName);
                    }
                    else if (entry is FileInfo file)
                    {
                        try { dir.SizeBytes += file.Length; dir.FileCount++; } catch (Exception) { }
                    }
                }
            }
            catch (Exception)
            {
            }
        }
    }

    private static DateTimeOffset? SafeTime(FileSystemInfo info)
    {
        try { return info.LastWriteTimeUtc; } catch (Exception) { return null; }
    }
}
