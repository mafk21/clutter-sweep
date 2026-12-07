namespace TrashPanda.Core.DiskMap;

/// <summary>One folder or file in the disk map. Directory sizes include everything below them.</summary>
public sealed class DiskNode
{
    public required string Path { get; init; }
    public required string Name { get; init; }
    public bool IsDirectory { get; init; }

    /// <summary>True for the "N smaller files" bucket: it stands for several files and cannot be selected for cleaning.</summary>
    public bool IsSynthetic { get; init; }

    public long SizeBytes { get; set; }
    public long FileCount { get; set; }
    public DiskNode? Parent { get; set; }
    public List<DiskNode> Children { get; } = new();
    public DateTimeOffset? LastModified { get; init; }

    /// <summary>Share of the parent's size, 0 to 1.</summary>
    public double ShareOfParent => Parent is { SizeBytes: > 0 } p ? (double)SizeBytes / p.SizeBytes : 1;

    /// <summary>Removes this node from the tree (after it was cleaned) and takes its size off every ancestor.</summary>
    public void Detach()
    {
        if (Parent is null)
        {
            return;
        }
        var size = SizeBytes;
        var files = FileCount;
        Parent.Children.Remove(this);
        for (var p = Parent; p is not null; p = p.Parent)
        {
            p.SizeBytes = Math.Max(0, p.SizeBytes - size);
            p.FileCount = Math.Max(0, p.FileCount - files);
        }
        Parent = null;
    }

    /// <summary>Largest files anywhere below this node, biggest first. Synthetic buckets are skipped.</summary>
    public IReadOnlyList<DiskNode> LargestFiles(int count)
    {
        var found = new List<DiskNode>();
        var stack = new Stack<DiskNode>();
        stack.Push(this);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var child in node.Children)
            {
                if (child.IsDirectory)
                {
                    stack.Push(child);
                }
                else if (!child.IsSynthetic)
                {
                    found.Add(child);
                }
            }
        }
        return found.OrderByDescending(n => n.SizeBytes).Take(count).ToList();
    }
}
